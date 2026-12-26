using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Online;

namespace PawAI.Server.Tests
{
    /// <summary>Máy chủ kiểm biên lai nạp tiền (GDD G90): Google giả trong RAM, App Store ký bằng chuỗi chứng thư tự làm.</summary>
    public class PurchaseTests
    {
        private const string Bundle = "com.tiedee.pawai", Pack = StoreProducts.Gems50;

        /// <summary>Play Developer API giả: nhớ mọi câu hỏi, trả lời theo purchase token.</summary>
        private sealed class FakeGoogle : HttpMessageHandler
        {
            public readonly Dictionary<string, (int, string)> Orders = new Dictionary<string, (int, string)>();
            public readonly List<string> Asked = new List<string>();
            public int Tokens;
            public JObject Claims;
            public bool TokenDenied;
            public RSA Public;
            public readonly List<string> Voided = new List<string>();

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
            {
                string url = req.RequestUri.ToString();
                if (url == "https://oauth2.googleapis.com/token")
                {
                    if (TokenDenied) return new HttpResponseMessage(HttpStatusCode.Unauthorized) { Content = new StringContent("{}") };
                    Tokens++;
                    string form = Uri.UnescapeDataString(await req.Content.ReadAsStringAsync(ct));
                    string jwt = form.Substring(form.IndexOf("assertion=", StringComparison.Ordinal) + 10);
                    string[] p = jwt.Split('.');
                    Assert.IsTrue(Public.VerifyData(Encoding.ASCII.GetBytes(p[0] + "." + p[1]), Bytes(p[2]), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1), "JWT ký đúng khóa");
                    Claims = JObject.Parse(Encoding.UTF8.GetString(Bytes(p[1])));
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"access_token\":\"ve-1\",\"expires_in\":3599}") };
                }
                Assert.AreEqual("Bearer ve-1", req.Headers.Authorization.ToString());
                if (url.Contains("/purchases/voidedpurchases"))   // mỗi trang 1 đơn, để thử lật trang
                {
                    int page = url.Contains("token=") ? int.Parse(url.Substring(url.IndexOf("token=", StringComparison.Ordinal) + 6)) : 0;
                    var o2 = new JObject();
                    if (page < Voided.Count) o2["voidedPurchases"] = new JArray(new JObject { ["purchaseToken"] = Voided[page] });
                    if (page + 1 < Voided.Count) o2["tokenPagination"] = new JObject { ["nextPageToken"] = (page + 1).ToString() };
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(o2.ToString()) };
                }
                string head = "https://androidpublisher.googleapis.com/androidpublisher/v3/applications/" + Bundle + "/purchases/productsv2/tokens/";
                StringAssert.StartsWith(head, url);
                string token = url.Substring(head.Length);
                Asked.Add(token);
                (int status, string body) = Orders.TryGetValue(token, out var o) ? o : (404, "{}");
                return new HttpResponseMessage((HttpStatusCode)status) { Content = new StringContent(body) };
            }
        }

        private static byte[] Bytes(string s)
        {
            s = s.Replace('-', '+').Replace('_', '/');
            return Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
        }

        private static string Order(string state = "PURCHASED", string product = Pack, bool test = false, int? refundable = 1)
        {
            var o = new JObject
            {
                ["purchaseStateContext"] = new JObject { ["purchaseState"] = state },
                ["productLineItem"] = new JArray(new JObject { ["productId"] = product, ["productOfferDetails"] = new JObject { ["refundableQuantity"] = refundable } }),
            };
            if (test) o["testPurchaseContext"] = new JObject { ["fopType"] = "TEST" };
            return o.ToString();
        }

        private static ServerApi Guest(LiveServer s)
        {
            var api = new ServerApi(s.BaseUrl, new DotNetHttpTransport());
            AuthReply a = Wait<AuthReply>(api, d => api.Guest(new GuestRequest { Proto = NetProto.Version }, d));
            api.Token = a.Token;
            return api;
        }

        private static T Wait<T>(ServerApi api, Action<Action<ApiResult<T>>> call) where T : class
        {
            ApiResult<T> r = null;
            call(x => r = x);
            DateTime until = DateTime.UtcNow.AddSeconds(10);
            while (r == null)
            {
                Assert.Less(DateTime.UtcNow, until, "máy chủ không trả lời");
                api.Update();
                Thread.Sleep(2);
            }
            Assert.IsTrue(r.Ok, r.Error);
            return r.Value;
        }

        private static PurchaseReply Check(ServerApi api, string store, string proof, string product = Pack) =>
            Wait<PurchaseReply>(api, d => api.CheckPurchase(new PurchaseRequest { Store = store, ProductId = product, Proof = proof }, d));

        private static void Expect(PurchaseReply r, string state, string reason = null)
        {
            Assert.AreEqual(state, r.State, r.Reason);
            if (reason != null) Assert.AreEqual(reason, r.Reason);
            Assert.AreEqual(state == PurchaseStates.Valid, r.Key != null, "chỉ đơn thật mới có khóa giao hàng");
        }

        private static LiveServer GoogleServer(FakeGoogle g, out string keyFile, bool sandbox = false)
        {
            RSA rsa = RSA.Create(2048);
            g.Public = rsa;
            string file = keyFile = Path.GetTempFileName();
            File.WriteAllText(file, new JObject
            {
                ["type"] = "service_account", ["client_email"] = "may-chu@thu.iam.gserviceaccount.com", ["private_key_id"] = "k1",
                ["private_key"] = rsa.ExportPkcs8PrivateKeyPem(), ["token_uri"] = "https://oauth2.googleapis.com/token",
            }.ToString());
            return new LiveServer(o =>
            {
                o.GoogleKeyFile = file;
                o.StoreHttp = g;
                o.AllowSandbox = sandbox;
            });
        }

        [Test]
        public void NothingConfigured_NoStoreOffered_AndNothingPasses()
        {
            using (var s = new LiveServer())
            {
                ServerApi api = Guest(s);
                Assert.IsEmpty(Wait<PurchasesReply>(api, api.Purchases).Stores, "chưa cài khóa thì game không được mở nút trả tiền");
                Expect(Check(api, PurchaseKeys.Google, "t"), PurchaseStates.Unknown, "not_configured");
                Expect(Check(api, PurchaseKeys.Apple, "t"), PurchaseStates.Unknown, "not_configured");
                Expect(Check(api, PurchaseKeys.Test, "t"), PurchaseStates.Invalid, "store");
            }
        }

        [Test]
        public void Google_EveryOrderState()
        {
            var g = new FakeGoogle();
            g.Orders["ok"] = (200, Order());
            g.Orders["cho"] = (200, Order("PENDING"));
            g.Orders["huy"] = (200, Order("CANCELLED"));
            g.Orders["khac"] = (200, Order(product: "com.la.mon"));
            g.Orders["hoan"] = (200, Order(refundable: 0));
            g.Orders["thu"] = (200, Order(test: true));
            g.Orders["quyen"] = (403, "{}");
            g.Orders["sap"] = (503, "{}");
            g.Orders["rac"] = (200, "không phải json");
            string file;
            using (LiveServer s = GoogleServer(g, out file))
            {
                ServerApi api = Guest(s);
                CollectionAssert.AreEqual(new[] { PurchaseKeys.Google }, Wait<PurchasesReply>(api, api.Purchases).Stores);
                PurchaseReply ok = Check(api, PurchaseKeys.Google, "ok");
                Expect(ok, PurchaseStates.Valid);
                Assert.AreEqual(PurchaseKeys.Of(PurchaseKeys.Google, "ok"), ok.Key, "máy và máy chủ tính cùng 1 khóa");
                Expect(Check(api, PurchaseKeys.Google, "cho"), PurchaseStates.Unknown, "pending");
                Expect(Check(api, PurchaseKeys.Google, "huy"), PurchaseStates.Invalid, "cancelled");
                Expect(Check(api, PurchaseKeys.Google, "khac"), PurchaseStates.Invalid, "product");
                Expect(Check(api, PurchaseKeys.Google, "hoan"), PurchaseStates.Invalid, "refunded");
                Expect(Check(api, PurchaseKeys.Google, "thu"), PurchaseStates.Invalid, "sandbox");
                Expect(Check(api, PurchaseKeys.Google, "bia-ra"), PurchaseStates.Invalid, "no_such_purchase");
                // lỗi của mình hoặc của Google: không được kết luận là biên lai giả, game giữ đơn và hỏi lại
                Expect(Check(api, PurchaseKeys.Google, "quyen"), PurchaseStates.Unknown);
                Expect(Check(api, PurchaseKeys.Google, "sap"), PurchaseStates.Unknown);
                Expect(Check(api, PurchaseKeys.Google, "rac"), PurchaseStates.Unknown);
                int asked = g.Asked.Count;
                Expect(Check(api, PurchaseKeys.Google, "ok", "com.la.mon"), PurchaseStates.Invalid, "product");
                Expect(Check(api, PurchaseKeys.Test, "ok"), PurchaseStates.Invalid, "store");
                Assert.AreEqual(asked, g.Asked.Count, "mã lạ thì khỏi hỏi Google");
                Assert.AreEqual(1, g.Tokens, "vé vào Google dùng chung");
                Assert.AreEqual("https://www.googleapis.com/auth/androidpublisher", (string)g.Claims["scope"]);
                Assert.AreEqual(1, Wait<PurchasesReply>(api, api.Purchases).Items.Count);
            }
            File.Delete(file);
        }

        [Test]
        public void Google_TokenDenied_IsNotThePlayersFault()
        {
            var g = new FakeGoogle { TokenDenied = true };
            g.Orders["ok"] = (200, Order());
            string file;
            using (LiveServer s = GoogleServer(g, out file))
            {
                ServerApi api = Guest(s);
                Expect(Check(api, PurchaseKeys.Google, "ok"), PurchaseStates.Unknown);
                g.TokenDenied = false;
                Expect(Check(api, PurchaseKeys.Google, "ok"), PurchaseStates.Valid);
            }
            File.Delete(file);
        }

        [Test]
        public void OneReceipt_OnePlayer_AskingAgainIsSafe()
        {
            var g = new FakeGoogle();
            g.Orders["ok"] = (200, Order());
            g.Orders["thu"] = (200, Order(test: true));
            string file;
            using (LiveServer s = GoogleServer(g, out file, true))
            {
                ServerApi me = Guest(s), other = Guest(s);
                PurchaseReply a = Check(me, PurchaseKeys.Google, "ok"), b = Check(me, PurchaseKeys.Google, "ok");
                Expect(b, PurchaseStates.Valid);
                Assert.AreEqual(a.Key, b.Key, "hỏi lại cùng đơn (mất mạng giữa chừng): cùng khóa, máy không giao lần 2");
                Expect(Check(other, PurchaseKeys.Google, "ok"), PurchaseStates.Invalid, "used");
                Expect(Check(me, PurchaseKeys.Google, "thu"), PurchaseStates.Valid);
                List<PurchaseItem> mine = Wait<PurchasesReply>(me, me.Purchases).Items;
                Assert.AreEqual(2, mine.Count, "không ghi trùng");
                Assert.AreEqual(Pack, mine[0].ProductId);
                Assert.IsEmpty(Wait<PurchasesReply>(other, other.Purchases).Items);
            }
            File.Delete(file);
        }

        [Test]
        public void NeedsLogin_AndAWholeReceipt()
        {
            using (var s = new LiveServer())
            using (var http = new HttpClient())
            {
                StringContent Body(string t) => new StringContent(t, Encoding.UTF8, "application/json");
                Assert.AreEqual(401, (int)http.PostAsync(s.BaseUrl + "/v1/purchases", Body("{}")).Result.StatusCode);
                Assert.AreEqual(401, (int)http.GetAsync(s.BaseUrl + "/v1/purchases").Result.StatusCode);
                http.DefaultRequestHeaders.Add("Authorization", "Bearer " + Guest(s).Token);
                Assert.AreEqual(400, (int)http.PostAsync(s.BaseUrl + "/v1/purchases", Body("{\"Store\":\"google\"}")).Result.StatusCode);
            }
        }

        [Test]
        public void Google_RefundedLater_IsReportedToThePlayer()
        {
            var g = new FakeGoogle();
            g.Orders["a"] = g.Orders["b"] = g.Orders["c"] = (200, Order());
            string file;
            using (LiveServer s = GoogleServer(g, out file))
            {
                ServerApi api = Guest(s);
                Check(api, PurchaseKeys.Google, "a");
                Check(api, PurchaseKeys.Google, "b");
                g.Voided.AddRange(new[] { "la", "b", "c" });
                var watch = (RefundWatcher)s.App.Services.GetService(typeof(RefundWatcher));
                Assert.AreEqual(3, watch.CheckAsync().Result, "đọc đủ mọi trang");
                Assert.AreEqual(0, watch.CheckAsync().Result, "hỏi lại không tính trùng");
                List<PurchaseItem> items = Wait<PurchasesReply>(api, api.Purchases).Items;
                Assert.AreEqual(2, items.Count);
                Assert.IsFalse(items.Find(x => x.Key == PurchaseKeys.Of("google", "a")).Refunded);
                Assert.IsTrue(items.Find(x => x.Key == PurchaseKeys.Of("google", "b")).Refunded);
                Expect(Check(api, PurchaseKeys.Google, "c"), PurchaseStates.Invalid, "refunded");
            }
            File.Delete(file);
        }

        // ------------------------------------------------------------------ App Store

        /// <summary>Chuỗi 3 chứng thư giống của Apple: gốc → trung gian → chứng thư ký biên lai, có đúng 2 dấu riêng.</summary>
        private sealed class FakeApple
        {
            public readonly X509Certificate2 Root;
            private readonly X509Certificate2 _mid, _leaf;
            private readonly ECDsa _leafKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);

            public FakeApple(bool marks = true)
            {
                DateTimeOffset from = DateTimeOffset.UtcNow.AddYears(-1), to = DateTimeOffset.UtcNow.AddYears(1);
                ECDsa rootKey = ECDsa.Create(ECCurve.NamedCurves.nistP384), midKey = ECDsa.Create(ECCurve.NamedCurves.nistP384);
                Root = Request("CN=Goc gia", rootKey, true, null).CreateSelfSigned(from, to);
                _mid = Request("CN=Trung gian gia", midKey, true, marks ? "1.2.840.113635.100.6.2.1" : null).Create(Root, from, to, new byte[] { 2 }).CopyWithPrivateKey(midKey);
                _leaf = Request("CN=Ky bien lai gia", _leafKey, false, marks ? "1.2.840.113635.100.6.11.1" : null).Create(_mid, from, to, new byte[] { 3 });
            }

            private static CertificateRequest Request(string name, ECDsa key, bool ca, string oid)
            {
                var r = new CertificateRequest(name, key, HashAlgorithmName.SHA256);
                r.CertificateExtensions.Add(new X509BasicConstraintsExtension(ca, false, 0, true));
                r.CertificateExtensions.Add(new X509KeyUsageExtension(ca ? X509KeyUsageFlags.KeyCertSign : X509KeyUsageFlags.DigitalSignature, true));
                if (oid != null) r.CertificateExtensions.Add(new X509Extension(oid, new byte[] { 5, 0 }, false));
                return r;
            }

            public string Sign(JObject payload)
            {
                string C(X509Certificate2 c) => Convert.ToBase64String(c.RawData);
                string head = ReceiptVerifier.Base64Url(Encoding.UTF8.GetBytes(new JObject { ["alg"] = "ES256", ["x5c"] = new JArray(C(_leaf), C(_mid), C(Root)) }.ToString()));
                string body = ReceiptVerifier.Base64Url(Encoding.UTF8.GetBytes(payload.ToString()));
                return head + "." + body + "." + ReceiptVerifier.Base64Url(_leafKey.SignData(Encoding.ASCII.GetBytes(head + "." + body), HashAlgorithmName.SHA256));
            }
        }

        private static JObject Sale(string id, string env = "Production", string bundle = Bundle, string product = Pack) => new JObject
        {
            ["transactionId"] = id, ["bundleId"] = bundle, ["productId"] = product, ["environment"] = env, ["signedDate"] = NetProto.ToMs(DateTime.UtcNow),
        };

        [Test]
        public void Apple_RefundNotice_OnlyWithApplesSignature()
        {
            FakeApple apple = new FakeApple(), stranger = new FakeApple();
            string root = Path.GetTempFileName();
            File.WriteAllBytes(root, apple.Root.Export(X509ContentType.Cert));
            using (var s = new LiveServer(o => o.AppleRootCert = root))
            using (var http = new HttpClient())
            {
                ServerApi api = Guest(s);
                Expect(Check(api, PurchaseKeys.Apple, apple.Sign(Sale("77"))), PurchaseStates.Valid);
                string Notice(string type, FakeApple outer, FakeApple inner, string bundle = Bundle) => outer.Sign(new JObject
                {
                    ["notificationType"] = type, ["signedDate"] = NetProto.ToMs(DateTime.UtcNow), ["data"] = new JObject { ["signedTransactionInfo"] = inner.Sign(Sale("77", bundle: bundle)) },
                });
                int Post(string payload) => (int)http.PostAsync(s.BaseUrl + "/v1/apple/notifications", new StringContent(new JObject { ["signedPayload"] = payload }.ToString(), Encoding.UTF8, "application/json")).Result.StatusCode;
                bool Refunded() => Wait<PurchasesReply>(api, api.Purchases).Items[0].Refunded;
                Assert.AreEqual(400, Post(Notice("REFUND", stranger, apple)));
                Assert.AreEqual(400, Post(Notice("REFUND", apple, stranger)));
                Assert.AreEqual(400, Post(Notice("REFUND", apple, apple, "com.la.app")));
                Assert.AreEqual(400, Post("bậy"));
                Assert.AreEqual(200, Post(Notice("TEST", apple, apple)));
                Assert.IsFalse(Refunded(), "chữ ký lạ thì không thu gì của ai");
                Assert.AreEqual(200, Post(Notice("REFUND", apple, apple)));
                Assert.IsTrue(Refunded());
                Assert.AreEqual(200, Post(Notice("REFUND_REVERSED", apple, apple)));
                Assert.IsFalse(Refunded());
            }
            File.Delete(root);
        }

        [Test]
        public void Apple_SignatureChainAndContent()
        {
            FakeApple apple = new FakeApple(), stranger = new FakeApple(), noMarks = new FakeApple(false);
            string root = Path.GetTempFileName(), root2 = Path.GetTempFileName();
            File.WriteAllBytes(root, apple.Root.Export(X509ContentType.Cert));
            File.WriteAllBytes(root2, noMarks.Root.Export(X509ContentType.Cert));
            using (var s = new LiveServer(o => o.AppleRootCert = root))
            {
                ServerApi api = Guest(s);
                CollectionAssert.AreEqual(new[] { PurchaseKeys.Apple }, Wait<PurchasesReply>(api, api.Purchases).Stores);
                string good = apple.Sign(Sale("2000001"));
                PurchaseReply ok = Check(api, PurchaseKeys.Apple, good);
                Expect(ok, PurchaseStates.Valid);
                Assert.AreEqual(PurchaseKeys.Of(PurchaseKeys.Apple, "2000001"), ok.Key);
                Expect(Check(api, PurchaseKeys.Apple, apple.Sign(Sale("2", bundle: "com.la.app"))), PurchaseStates.Invalid, "bundle");
                Expect(Check(api, PurchaseKeys.Apple, apple.Sign(Sale("3", product: "com.la.mon"))), PurchaseStates.Invalid, "product");
                Expect(Check(api, PurchaseKeys.Apple, apple.Sign(Sale("4", "Sandbox"))), PurchaseStates.Invalid, "sandbox");
                JObject back = Sale("5");
                back["revocationDate"] = 1;
                Expect(Check(api, PurchaseKeys.Apple, apple.Sign(back)), PurchaseStates.Invalid, "refunded");

                // sửa nội dung nhưng giữ chữ ký; chuỗi do người khác tự ký; chữ bậy
                string[] p = good.Split('.');
                string forged = p[0] + "." + ReceiptVerifier.Base64Url(Encoding.UTF8.GetBytes(Sale("2000002").ToString())) + "." + p[2];
                foreach (string bad in new[] { forged, stranger.Sign(Sale("6")), "a.b.c", "chữ bậy", p[0] + "." + p[1] + "." })
                    Expect(Check(api, PurchaseKeys.Apple, bad), PurchaseStates.Invalid, "signature");
                Assert.AreEqual(1, Wait<PurchasesReply>(api, api.Purchases).Items.Count);
            }
            using (var s = new LiveServer(o => o.AppleRootCert = root2))
                Expect(Check(Guest(s), PurchaseKeys.Apple, noMarks.Sign(Sale("7"))), PurchaseStates.Invalid, "signature");
            using (var s = new LiveServer(o => { o.AppleRootCert = root; o.AllowSandbox = true; }))
                Expect(Check(Guest(s), PurchaseKeys.Apple, apple.Sign(Sale("8", "Sandbox"))), PurchaseStates.Valid);
            File.Delete(root);
            File.Delete(root2);
        }
    }
}
