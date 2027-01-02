using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using PawAI.Online;

namespace PawAI.Server
{
    /// <summary>Tài khoản dịch vụ Google (file khóa JSON): ký 1 JWT bằng khóa riêng rồi đổi lấy vé sống khoảng 1 giờ. Dùng cho kiểm đơn Google Play và gửi thông báo đẩy.</summary>
    public sealed class GoogleAccount
    {
        private readonly string _scope, _email, _keyId, _tokenUri, _pem;
        private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);
        private string _token;
        private DateTime _until;

        /// <summary>Đọc file khóa. Ném lỗi khi file hỏng: biết ngay lúc mở máy chủ.</summary>
        public GoogleAccount(string file, string scope)
        {
            JObject key = JObject.Parse(File.ReadAllText(file));
            _scope = scope;
            _email = (string)key["client_email"];
            _keyId = (string)key["private_key_id"];
            _pem = (string)key["private_key"];
            _tokenUri = (string)key["token_uri"] ?? "https://oauth2.googleapis.com/token";
            ProjectId = (string)key["project_id"];
            using (RSA rsa = RSA.Create()) rsa.ImportFromPem(_pem);
            if (string.IsNullOrEmpty(_email)) throw new InvalidOperationException("file khóa thiếu client_email");
        }

        public string ProjectId { get; }

        public async Task<string> TokenAsync(HttpClient http, DateTime now)
        {
            await _gate.WaitAsync();
            try
            {
                if (_token != null && now < _until) return _token;
                long iat = NetProto.ToMs(now) / 1000;
                string head = Jwt.Part(new JObject { ["alg"] = "RS256", ["typ"] = "JWT", ["kid"] = _keyId });
                string claims = Jwt.Part(new JObject { ["iss"] = _email, ["scope"] = _scope, ["aud"] = _tokenUri, ["iat"] = iat, ["exp"] = iat + 3600 });
                string signature;
                using (RSA rsa = RSA.Create())
                {
                    rsa.ImportFromPem(_pem);
                    signature = Jwt.Base64Url(rsa.SignData(Encoding.ASCII.GetBytes(head + "." + claims), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
                }
                var form = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer", ["assertion"] = head + "." + claims + "." + signature,
                });
                using (HttpResponseMessage res = await http.PostAsync(_tokenUri, form))
                {
                    if (!res.IsSuccessStatusCode) throw new InvalidOperationException("Google không cấp vé cho tài khoản dịch vụ (" + (int)res.StatusCode + ")");
                    JObject o = JObject.Parse(await res.Content.ReadAsStringAsync());
                    _token = (string)o["access_token"];
                    _until = now.AddSeconds(Math.Max(60, ((int?)o["expires_in"] ?? 3600) - 300));
                    return _token;
                }
            }
            finally
            {
                _gate.Release();
            }
        }
    }

    public static class Jwt
    {
        public static string Part(JObject o) => Base64Url(Encoding.UTF8.GetBytes(o.ToString(Newtonsoft.Json.Formatting.None)));

        public static string Base64Url(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
