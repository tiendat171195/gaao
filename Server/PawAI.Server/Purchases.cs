using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using PawAI.Core;
using PawAI.Online;

namespace PawAI.Server
{
    /// <summary>Kết quả hỏi cửa hàng về 1 biên lai.</summary>
    public sealed class ReceiptVerdict
    {
        public string State = PurchaseStates.Unknown;
        public string Reason;
        public string TransactionId;
        public bool Sandbox;
        public string AccountTag;

        public static ReceiptVerdict Unknown(string why) => new ReceiptVerdict { State = PurchaseStates.Unknown, Reason = why };
        public static ReceiptVerdict Invalid(string why) => new ReceiptVerdict { State = PurchaseStates.Invalid, Reason = why };
    }

    /// <summary>
    /// Kiểm biên lai mua bằng tiền thật (GDD G90). Máy chủ không bao giờ tin lời máy người chơi:
    /// <list type="bullet">
    /// <item>Google Play: hỏi thẳng Play Developer API (purchases.productsv2) bằng tài khoản dịch vụ.</item>
    /// <item>App Store: biên lai là JWS do Apple ký. Kiểm chữ ký + chuỗi chứng thư tới Apple Root CA - G3 ngay trên máy chủ, không cần khóa bí mật.</item>
    /// </list>
    /// Chưa cài khóa của cửa hàng nào thì máy chủ nói thẳng là chưa kiểm được, và game không mở nút trả tiền ở cửa hàng đó.
    /// Không có tên cửa hàng "test": đơn giả của bản thử không bao giờ qua được máy chủ.
    /// </summary>
    public sealed class ReceiptVerifier : IDisposable
    {
        private const string Scope = "https://www.googleapis.com/auth/androidpublisher";
        private const string PublisherApi = "https://androidpublisher.googleapis.com/androidpublisher/v3/applications/";

        // 2 dấu Apple đặt trong chứng thư ký biên lai (mã nguồn App Store Server Library của Apple cũng kiểm đúng 2 dấu này)
        private const string AppleLeafOid = "1.2.840.113635.100.6.11.1", AppleIntermediateOid = "1.2.840.113635.100.6.2.1";

        private readonly ServerOptions _opt;
        private readonly ITimeProvider _time;
        private readonly ILogger _log;
        private readonly HttpClient _http;
        private readonly X509Certificate2 _appleRoot;
        private readonly string _googleEmail, _googleKeyId, _googleTokenUri, _googlePem;
        private readonly SemaphoreSlim _tokenGate = new SemaphoreSlim(1, 1);
        private string _token;
        private DateTime _tokenUntil;

        public ReceiptVerifier(ServerOptions opt, ITimeProvider time, ILoggerFactory logs)
        {
            _opt = opt;
            _time = time;
            _log = logs.CreateLogger("PawAI.Purchases");
            _http = opt.StoreHttp != null ? new HttpClient(opt.StoreHttp, false) : new HttpClient();
            _http.Timeout = TimeSpan.FromSeconds(8);   // máy người chơi chờ tối đa 10 giây
            if (!string.IsNullOrWhiteSpace(opt.GoogleKeyFile))
                try
                {
                    JObject key = JObject.Parse(File.ReadAllText(opt.GoogleKeyFile));
                    _googleEmail = (string)key["client_email"];
                    _googleKeyId = (string)key["private_key_id"];
                    _googlePem = (string)key["private_key"];
                    _googleTokenUri = (string)key["token_uri"] ?? "https://oauth2.googleapis.com/token";
                    using (RSA rsa = RSA.Create()) rsa.ImportFromPem(_googlePem);   // khóa hỏng thì biết ngay lúc mở máy chủ
                    Google = !string.IsNullOrEmpty(_googleEmail);
                }
                catch (Exception e)
                {
                    _log.LogError("Không đọc được khóa Google Play ({File}): {Error}", opt.GoogleKeyFile, e.Message);
                }
            if (!string.IsNullOrWhiteSpace(opt.AppleRootCert))
                try
                {
                    _appleRoot = new X509Certificate2(opt.AppleRootCert);
                    Apple = true;
                }
                catch (Exception e)
                {
                    _log.LogError("Không đọc được chứng thư gốc của Apple ({File}): {Error}", opt.AppleRootCert, e.Message);
                }
            _log.LogInformation("Nạp tiền: Google Play {G}, App Store {A}, đơn thử {S}", Google ? "bật" : "tắt", Apple ? "bật" : "tắt", opt.AllowSandbox ? "nhận" : "từ chối");
        }

        public bool Google { get; }
        public bool Apple { get; }

        public List<string> Stores
        {
            get
            {
                var l = new List<string>();
                if (Google) l.Add(PurchaseKeys.Google);
                if (Apple) l.Add(PurchaseKeys.Apple);
                return l;
            }
        }

        public async Task<ReceiptVerdict> CheckAsync(PurchaseRequest r)
        {
            if (StoreProducts.Of(r.ProductId) == null) return ReceiptVerdict.Invalid("product");
            ReceiptVerdict v;
            if (r.Store == PurchaseKeys.Google) v = Google ? await CheckGoogleAsync(r) : ReceiptVerdict.Unknown("not_configured");
            else if (r.Store == PurchaseKeys.Apple) v = Apple ? CheckApple(r) : ReceiptVerdict.Unknown("not_configured");
            else return ReceiptVerdict.Invalid("store");
            if (v.State == PurchaseStates.Valid && v.Sandbox && !_opt.AllowSandbox) return ReceiptVerdict.Invalid("sandbox");
            return v;
        }

        // ------------------------------------------------------------------ Google Play

        private async Task<ReceiptVerdict> CheckGoogleAsync(PurchaseRequest r)
        {
            try
            {
                string url = PublisherApi + Uri.EscapeDataString(_opt.GooglePackage) + "/purchases/productsv2/tokens/" + Uri.EscapeDataString(r.Proof);
                using (var req = new HttpRequestMessage(HttpMethod.Get, url))
                {
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await GoogleTokenAsync());
                    using (HttpResponseMessage res = await _http.SendAsync(req))
                    {
                        string body = await res.Content.ReadAsStringAsync();
                        if (res.StatusCode == HttpStatusCode.BadRequest || res.StatusCode == HttpStatusCode.NotFound || res.StatusCode == HttpStatusCode.Gone)
                            return ReceiptVerdict.Invalid("no_such_purchase");
                        if (!res.IsSuccessStatusCode)
                        {
                            // 401 / 403 = tài khoản dịch vụ chưa được cấp quyền: lỗi cài đặt của mình, không phải của người chơi
                            _log.LogError("Google Play trả {Status}: {Body}", (int)res.StatusCode, body.Length > 300 ? body.Substring(0, 300) : body);
                            return ReceiptVerdict.Unknown("store_error");
                        }
                        return ReadGoogle(JObject.Parse(body), r);
                    }
                }
            }
            catch (Exception e)
            {
                _log.LogWarning("Chưa hỏi được Google Play: {Error}", e.Message);
                return ReceiptVerdict.Unknown("store_unreachable");
            }
        }

        private static ReceiptVerdict ReadGoogle(JObject o, PurchaseRequest r)
        {
            string state = (string)o.SelectToken("purchaseStateContext.purchaseState");
            if (state == "PENDING") return ReceiptVerdict.Unknown("pending");
            if (state != "PURCHASED") return ReceiptVerdict.Invalid("cancelled");
            JToken line = (o["productLineItem"] as JArray)?.FirstOrDefault(x => (string)x["productId"] == r.ProductId);
            if (line == null) return ReceiptVerdict.Invalid("product");
            JToken left = line.SelectToken("productOfferDetails.refundableQuantity");
            if (left != null && (int)left <= 0) return ReceiptVerdict.Invalid("refunded");
            return new ReceiptVerdict
            {
                State = PurchaseStates.Valid, TransactionId = r.Proof, Sandbox = o["testPurchaseContext"] != null, AccountTag = (string)o["obfuscatedExternalAccountId"],
            };
        }

        /// <summary>Vé vào Google (sống ~1 giờ, giữ lại dùng chung): ký 1 JWT bằng khóa của tài khoản dịch vụ rồi đổi lấy vé.</summary>
        private async Task<string> GoogleTokenAsync()
        {
            await _tokenGate.WaitAsync();
            try
            {
                DateTime now = _time.UtcNow;
                if (_token != null && now < _tokenUntil) return _token;
                long iat = NetProto.ToMs(now) / 1000;
                string head = Base64Url(Encoding.UTF8.GetBytes(new JObject { ["alg"] = "RS256", ["typ"] = "JWT", ["kid"] = _googleKeyId }.ToString(Newtonsoft.Json.Formatting.None)));
                string claims = Base64Url(Encoding.UTF8.GetBytes(new JObject
                {
                    ["iss"] = _googleEmail, ["scope"] = Scope, ["aud"] = _googleTokenUri, ["iat"] = iat, ["exp"] = iat + 3600,
                }.ToString(Newtonsoft.Json.Formatting.None)));
                string signature;
                using (RSA rsa = RSA.Create())
                {
                    rsa.ImportFromPem(_googlePem);
                    signature = Base64Url(rsa.SignData(Encoding.ASCII.GetBytes(head + "." + claims), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
                }
                var form = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer", ["assertion"] = head + "." + claims + "." + signature,
                });
                using (HttpResponseMessage res = await _http.PostAsync(_googleTokenUri, form))
                {
                    if (!res.IsSuccessStatusCode) throw new InvalidOperationException("Google không cấp vé cho tài khoản dịch vụ (" + (int)res.StatusCode + ")");
                    JObject o = JObject.Parse(await res.Content.ReadAsStringAsync());
                    _token = (string)o["access_token"];
                    _tokenUntil = now.AddSeconds(Math.Max(60, ((int?)o["expires_in"] ?? 3600) - 300));
                    return _token;
                }
            }
            finally
            {
                _tokenGate.Release();
            }
        }

        // ------------------------------------------------------------------ App Store

        private ReceiptVerdict CheckApple(PurchaseRequest r)
        {
            JObject p;
            try
            {
                p = ReadApple(r.Proof);
            }
            catch (Exception e)
            {
                _log.LogWarning("Biên lai App Store không đạt: {Error}", e.Message);
                return ReceiptVerdict.Invalid("signature");
            }
            if ((string)p["bundleId"] != _opt.AppleBundle) return ReceiptVerdict.Invalid("bundle");
            if ((string)p["productId"] != r.ProductId) return ReceiptVerdict.Invalid("product");
            if (p["revocationDate"] != null) return ReceiptVerdict.Invalid("refunded");
            string id = (string)p["transactionId"], env = (string)p["environment"];
            if (string.IsNullOrEmpty(id)) return ReceiptVerdict.Invalid("transaction");
            return new ReceiptVerdict { State = PurchaseStates.Valid, TransactionId = id, Sandbox = env != "Production", AccountTag = (string)p["appAccountToken"] };
        }

        /// <summary>Kiểm JWS của Apple rồi đọc nội dung. Sai bất cứ chỗ nào thì ném lỗi.</summary>
        private JObject ReadApple(string jws)
        {
            string[] part = (jws ?? "").Split('.');
            if (part.Length != 3) throw new FormatException("không phải JWS");
            JObject head = JObject.Parse(Encoding.UTF8.GetString(FromBase64Url(part[0])));
            if ((string)head["alg"] != "ES256") throw new FormatException("thuật toán lạ");
            var x5c = head["x5c"] as JArray;
            if (x5c == null || x5c.Count != 3) throw new FormatException("thiếu chuỗi chứng thư");
            JObject payload = JObject.Parse(Encoding.UTF8.GetString(FromBase64Url(part[1])));
            using (var leaf = new X509Certificate2(Convert.FromBase64String((string)x5c[0])))
            using (var mid = new X509Certificate2(Convert.FromBase64String((string)x5c[1])))
            using (var chain = new X509Chain())
            {
                if (leaf.Extensions[AppleLeafOid] == null || mid.Extensions[AppleIntermediateOid] == null) throw new CryptographicException("chứng thư không phải loại ký biên lai");
                long? signed = (long?)payload["signedDate"];
                chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;   // chỉ tin đúng chứng thư gốc của Apple
                chain.ChainPolicy.CustomTrustStore.Add(_appleRoot);
                chain.ChainPolicy.ExtraStore.Add(mid);
                chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                chain.ChainPolicy.DisableCertificateDownloads = true;
                // đơn có thể tới sau nhiều ngày (mất mạng): xét hạn chứng thư ở lúc Apple ký
                chain.ChainPolicy.VerificationTime = (signed.HasValue ? NetProto.FromMs(signed.Value) : _time.UtcNow).ToLocalTime();
                if (!chain.Build(leaf)) throw new CryptographicException("chuỗi chứng thư: " + string.Join(", ", chain.ChainStatus.Select(s => s.Status)));
                if (chain.ChainElements.Count != 3 || chain.ChainElements[1].Certificate.Thumbprint != mid.Thumbprint) throw new CryptographicException("chuỗi chứng thư lạ");
                using (ECDsa key = leaf.GetECDsaPublicKey())
                    if (key == null || !key.VerifyData(Encoding.ASCII.GetBytes(part[0] + "." + part[1]), FromBase64Url(part[2]), HashAlgorithmName.SHA256))
                        throw new CryptographicException("chữ ký sai");
            }
            return payload;
        }

        public static string Base64Url(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        private static byte[] FromBase64Url(string s)
        {
            s = s.Replace('-', '+').Replace('_', '/');
            return Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
        }

        public void Dispose()
        {
            _http.Dispose();
            _appleRoot?.Dispose();
            _tokenGate.Dispose();
        }
    }
}
