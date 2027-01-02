/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.SDK.Internal
 * 文件名：AdminHttpTransport
 * 描述：AdminSdk 唯一网络出口（信封解包 / 401 重登 / 幂等重试 / 超时 / 响应解密）
 *----------------------------------------------------------------*/

using HaiTang.Library.Api2018k.Internal.Json;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;

namespace HaiTang.Library.Api2018k.SDK.Internal
{
    /// <summary>
    /// AdminSdk 的网络传输层。所有后台请求都从这里发出。
    /// </summary>
    /// <remarks>
    /// 职责边界：
    /// <list type="bullet">
    /// <item>拼装请求、注入 <c>token</c> 头（每请求独立，不使用 DefaultRequestHeaders）</item>
    /// <item>解包服务端统一信封 <c>{ code, success, message, data }</c></item>
    /// <item>401 时触发一次静默重登并重放请求</item>
    /// <item>仅对幂等端点做有限重试，写操作永不自动重试</item>
    /// <item>可选的响应 AES 解密</item>
    /// </list>
    /// </remarks>
    internal sealed class AdminHttpTransport
    {
        private static readonly HttpClient Http;

        private static readonly HashSet<string> IdempotentEndpoints = new(StringComparer.OrdinalIgnoreCase)
        {
            "softwareList", "softwareSelect", "authList", "exportTable", "subUserList",
            "customerList", "dataCount", "softwareVisit", "cloudVariablesList",
            "blackWhiteList", "message/list", "message/event", "user", "user-config",
            "getMyPermissions", "getUserPermissions", "heartbeat",
            "permissionCatalog", "agentEntry"
        };

        private readonly AdminSdkOptions _options;
        private readonly Func<string?> _tokenProvider;
        private readonly Func<CancellationToken, Task<bool>> _reauthAsync;

        static AdminHttpTransport()
        {
            var handler = new SocketsHttpHandler
            {
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                PooledConnectionIdleTimeout = TimeSpan.FromMinutes(1),
                MaxConnectionsPerServer = 10,
                ConnectTimeout = TimeSpan.FromSeconds(10)
            };

            // 超时由每次请求的 CancellationTokenSource 控制，便于区分"超时"与"用户取消"
            Http = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        }

        /// <summary>
        /// 初始化传输层。
        /// </summary>
        /// <param name="options">SDK 配置</param>
        /// <param name="tokenProvider">读取当前 token 的委托（每次请求实时读取）</param>
        /// <param name="reauthAsync">静默重登委托，返回是否重登成功</param>
        public AdminHttpTransport(
            AdminSdkOptions options,
            Func<string?> tokenProvider,
            Func<CancellationToken, Task<bool>> reauthAsync)
        {
            _options = options;
            _tokenProvider = tokenProvider;
            _reauthAsync = reauthAsync;
        }

        /// <summary>
        /// 发送 JSON 请求并返回解包后的信封（不判断业务成功与否）。
        /// </summary>
        /// <param name="endpoint">相对接口路径，如 <c>login</c>、<c>message/event</c></param>
        /// <param name="body">请求体对象，null 表示无请求体</param>
        /// <param name="ct">取消令牌</param>
        /// <param name="idempotent">是否允许重试；null 表示按内置幂等清单判断</param>
        public async Task<AdminEnvelope> PostAsync(
            string endpoint,
            object? body,
            CancellationToken ct,
            bool? idempotent = null)
        {
            bool canRetry = idempotent ?? IdempotentEndpoints.Contains(endpoint);
            int maxAttempts = canRetry ? Math.Max(0, _options.RetryCount) + 1 : 1;

            Func<HttpContent?> contentFactory = body is null
                ? static () => null
                : () => new StringContent(
                    JsonConvert.SerializeObject(body, JsonSettings.Admin),
                    Encoding.UTF8,
                    "application/json");

            AdminApiException? lastError = null;
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                if (attempt > 0)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(300 * attempt), ct).ConfigureAwait(false);
                }

                try
                {
                    return await SendOnceAsync(endpoint, contentFactory, ct, allowReauth: true).ConfigureAwait(false);
                }
                catch (AdminApiException ex) when (
                    canRetry && attempt < maxAttempts - 1 &&
                    ex.Kind is AdminApiErrorKind.Network or AdminApiErrorKind.Timeout or AdminApiErrorKind.Server)
                {
                    lastError = ex;
                }
            }

            throw lastError ?? new AdminApiException(AdminApiErrorKind.Network, "请求失败。", endpoint);
        }

        /// <summary>
        /// 上传单个文件（multipart/form-data，字段名固定为 <c>file</c>）。
        /// </summary>
        /// <param name="endpoint">相对接口路径</param>
        /// <param name="filePath">本地文件绝对路径</param>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminEnvelope> PostFileAsync(string endpoint, string filePath, CancellationToken ct)
        {
            if (!File.Exists(filePath))
            {
                throw new AdminApiException(
                    AdminApiErrorKind.InvalidArgument, $"文件不存在：{filePath}", endpoint);
            }

            byte[] bytes = await File.ReadAllBytesAsync(filePath, ct).ConfigureAwait(false);
            string fileName = Path.GetFileName(filePath);

            HttpContent? ContentFactory()
            {
                var form = new MultipartFormDataContent();
                var fileContent = new ByteArrayContent(bytes);
                fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                form.Add(fileContent, "file", fileName);
                return form;
            }

            return await SendOnceAsync(endpoint, ContentFactory, ct, allowReauth: true).ConfigureAwait(false);
        }

        /// <summary>
        /// 执行一次请求（不含重试），处理鉴权、状态码与信封解析。
        /// </summary>
        private async Task<AdminEnvelope> SendOnceAsync(
            string endpoint,
            Func<HttpContent?> contentFactory,
            CancellationToken ct,
            bool allowReauth)
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
            linked.CancelAfter(_options.Timeout);

            using var request = new HttpRequestMessage(HttpMethod.Post, BuildUri(endpoint));

            string? token = _tokenProvider();
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.TryAddWithoutValidation("token", token);
            }

            request.Content = contentFactory();

            HttpResponseMessage response;
            try
            {
                response = await Http.SendAsync(request, HttpCompletionOption.ResponseContentRead, linked.Token)
                    .ConfigureAwait(false);
            }
            catch (HttpRequestException ex)
            {
                throw new AdminApiException(
                    AdminApiErrorKind.Network, $"网络请求失败：{ex.Message}", endpoint, null, null, ex);
            }
            catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
            {
                throw new AdminApiException(
                    AdminApiErrorKind.Timeout,
                    $"请求超时（{_options.Timeout.TotalSeconds:0} 秒）：{endpoint}",
                    endpoint, null, null, ex);
            }

            using (response)
            {
                string text;
                try
                {
                    text = await response.Content.ReadAsStringAsync(linked.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
                {
                    throw new AdminApiException(
                        AdminApiErrorKind.Timeout, $"读取响应超时：{endpoint}", endpoint, null, null, ex);
                }

                int status = (int)response.StatusCode;

                if (status == 401)
                {
                    if (allowReauth && await _reauthAsync(ct).ConfigureAwait(false))
                    {
                        return await SendOnceAsync(endpoint, contentFactory, ct, allowReauth: false)
                            .ConfigureAwait(false);
                    }

                    throw new AdminApiException(
                        AdminApiErrorKind.Unauthorized, "登录状态已失效，请重新登录。",
                        endpoint, status, ExtractMessage(text));
                }

                if (!response.IsSuccessStatusCode)
                {
                    string? serverMessage = ExtractMessage(text);
                    throw new AdminApiException(
                        AdminApiErrorKind.Server,
                        serverMessage is null
                            ? $"服务端返回 HTTP {status}。"
                            : $"服务端返回 HTTP {status}：{serverMessage}",
                        endpoint, status, serverMessage);
                }

                AdminEnvelope? envelope;
                try
                {
                    envelope = JsonConvert.DeserializeObject<AdminEnvelope>(text, JsonSettings.Admin);
                }
                catch (Exception ex)
                {
                    throw new AdminApiException(
                        AdminApiErrorKind.Serialization, "响应内容解析失败。", endpoint, status, null, ex);
                }

                if (envelope is null)
                {
                    throw new AdminApiException(
                        AdminApiErrorKind.Serialization, "响应内容为空。", endpoint, status);
                }

                DecryptIfNeeded(envelope, endpoint);
                return envelope;
            }
        }

        /// <summary>
        /// 拼接完整请求地址，兼容基地址是否以 <c>/</c> 结尾。
        /// </summary>
        private Uri BuildUri(string endpoint)
        {
            string baseUrl = _options.BaseUrl.EndsWith('/') ? _options.BaseUrl : _options.BaseUrl + "/";
            return new Uri(new Uri(baseUrl, UriKind.Absolute), endpoint);
        }

        /// <summary>
        /// 按需解密响应数据。服务端密文格式为 <c>iv(Hex):base64(密文)</c>，AES-CBC/PKCS7。
        /// </summary>
        private void DecryptIfNeeded(AdminEnvelope envelope, string endpoint)
        {
            string? key = _options.ResponseEncryptionKey;
            if (string.IsNullOrEmpty(key) || envelope.Data is not { Type: JTokenType.String })
            {
                return;
            }

            string cipher = envelope.Data.Value<string>() ?? string.Empty;
            int separator = cipher.IndexOf(':');
            if (separator <= 0 || separator >= cipher.Length - 1)
            {
                return;
            }

            try
            {
                string ivHex = cipher[..separator];
                byte[] cipherBytes = Convert.FromBase64String(cipher[(separator + 1)..]);

                using var aes = Aes.Create();
                aes.Key = Encoding.UTF8.GetBytes(key);
                aes.IV = Convert.FromHexString(ivHex);
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                using ICryptoTransform decryptor = aes.CreateDecryptor();
                byte[] plain = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
                envelope.Data = JToken.Parse(Encoding.UTF8.GetString(plain));
            }
            catch (Exception ex)
            {
                Log.Warn($"AdminSdk 响应解密失败（{endpoint}）：{ex.Message}");
            }
        }

        /// <summary>
        /// 从响应体中提取服务端提示信息。
        /// </summary>
        private static string? ExtractMessage(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            try
            {
                return JsonConvert.DeserializeObject<AdminEnvelope>(text, JsonSettings.Admin)?.Message;
            }
            catch
            {
                return null;
            }
        }
    }
}
