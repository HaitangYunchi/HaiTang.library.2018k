/*----------------------------------------------------------------
 * 版权所有 (c) 2025 HaiTangYunchi  保留所有权利
 * CLR版本：4.0.30319.42000
 * 公司名称：HaiTangYunchi
 * 命名空间：HaiTang.library.bilibili
 * 唯一标识：3f99b2a4-79bf-4c52-9c15-883ba68ca488
 * 文件名：BilibiliCookieService
 * 
 * 创建者：海棠云螭
 * 电子邮箱：haitangyunchi@126.com
 * 创建时间：2025/9/30 0:18:55
 * 版本：V1.0.0
 * 描述：
 *
 * ----------------------------------------------------------------
 * 修改人：
 * 时间：
 * 修改说明：
 *
 * 版本：V1.0.1
 *----------------------------------------------------------------*/

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace HaiTang.Library.Api2018k.Bilibili
{
    /// <summary>
    /// B站Cookie服务类
    /// 处理扫码登录、Cookie保存和验证 - 增强设备信息支持
    /// </summary>
    public class BilibiliCookieService : IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly string _cookieFilePath;
        private readonly DeviceInfo _deviceInfo;
        private CancellationTokenSource _pollingCancellationTokenSource;

        // 添加DeviceInfo参数
        /// <summary>
        /// 初始化 B 站 Cookie 服务并准备带设备指纹的 HTTP 客户端。
        /// </summary>
        /// <param name="cookieFilePath">Cookie 持久化文件路径，默认为当前目录下的 cookies.dat。</param>
        /// <param name="deviceInfo">设备指纹信息；传 null 时使用 <see cref="DeviceInfo"/> 的默认值。</param>
        public BilibiliCookieService(string cookieFilePath = "cookies.dat", DeviceInfo deviceInfo = null)
        {
            _cookieFilePath = cookieFilePath;
            _deviceInfo = deviceInfo ?? new DeviceInfo(); // 使用默认设备信息

            _httpClient = new HttpClient();

            // 使用完整的设备信息用户代理
            _httpClient.DefaultRequestHeaders.Add("User-Agent", _deviceInfo.GetFullUserAgent());

            // 添加更多设备标识头信息
            _httpClient.DefaultRequestHeaders.Add("X-Device-Id", _deviceInfo.DeviceId);
            _httpClient.DefaultRequestHeaders.Add("X-Device-Name", _deviceInfo.DeviceName);
            _httpClient.DefaultRequestHeaders.Add("X-App-Name", _deviceInfo.AppName);
            _httpClient.DefaultRequestHeaders.Add("X-App-Version", _deviceInfo.AppVersion);

            _httpClient.Timeout = TimeSpan.FromSeconds(30);
        }

        /// <summary>
        /// 向 B 站申请扫码登录二维码。
        /// </summary>
        /// <returns>二维码标识（用于轮询登录状态）与二维码内容 URL（供客户端渲染为图片）。</returns>
        /// <exception cref="Exception">请求失败或响应中缺少二维码信息时抛出，异常信息包含原始原因。</exception>
        public async Task<(string qrcodeKey, string qrcodeUrl)> GenerateQRCodeAsync()
        {
            try
            {
                // 添加设备信息到请求参数
                var url = $"https://passport.bilibili.com/x/passport-login/web/qrcode/generate?device_name={Uri.EscapeDataString(_deviceInfo.DeviceName)}";
                var response = await _httpClient.GetStringAsync(url);
                using var doc = JsonDocument.Parse(response);
                var data = doc.RootElement.GetProperty("data");

                string qrcodeUrl = data.GetProperty("url").GetString() ?? string.Empty;
                string qrcodeKey = data.GetProperty("qrcode_key").GetString() ?? string.Empty;

                if (string.IsNullOrEmpty(qrcodeUrl) || string.IsNullOrEmpty(qrcodeKey))
                {
                    throw new Exception("获取二维码信息失败");
                }

                return (qrcodeKey, qrcodeUrl);
            }
            catch (Exception ex)
            {
                throw new Exception($"生成二维码失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 轮询扫码登录状态，最多约 60 次（每次间隔约 2 秒），可通过 <see cref="StopPolling"/> 提前终止。
        /// </summary>
        /// <param name="qrcodeKey">由 <see cref="GenerateQRCodeAsync"/> 返回的二维码标识。</param>
        /// <param name="progress">可选的进度回调，用于向界面反馈当前扫码状态文案。</param>
        /// <returns>登录结果；未扫码成功时在 Message 中说明原因（过期、已取消等）。</returns>
        public async Task<LoginResult> StartPollingLoginStatusAsync(string qrcodeKey, IProgress<string> progress = null)
        {
            _pollingCancellationTokenSource = new CancellationTokenSource();
            var result = new LoginResult();

            try
            {
                int maxRetry = 60;
                int currentRetry = 0;

                while (currentRetry < maxRetry && !_pollingCancellationTokenSource.Token.IsCancellationRequested)
                {
                    try
                    {
                        // 在轮询请求中添加设备信息
                        var url = $"https://passport.bilibili.com/x/passport-login/web/qrcode/poll?qrcode_key={qrcodeKey}&device_name={Uri.EscapeDataString(_deviceInfo.DeviceName)}";
                        var response = await _httpClient.GetAsync(url, _pollingCancellationTokenSource.Token);

                        var responseText = await response.Content.ReadAsStringAsync();
                        using var doc = JsonDocument.Parse(responseText);
                        var data = doc.RootElement.GetProperty("data");
                        int code = data.GetProperty("code").GetInt32();
                        string message = data.GetProperty("message").GetString() ?? string.Empty;

                        switch (code)
                        {
                            case 0:
                                result.Success = true;
                                result.Message = "登录成功！";

                                if (response.Headers.TryGetValues("Set-Cookie", out var cookieHeaders))
                                {
                                    ExtractCookiesFromHeaders(cookieHeaders, result);
                                }

                                if (data.TryGetProperty("refresh_token", out var refreshToken))
                                {
                                    result.RefreshToken = refreshToken.GetString() ?? string.Empty;
                                }

                                // 在登录结果中添加设备信息
                                result.DeviceInfo = _deviceInfo;

                                progress?.Report("登录成功！");
                                return result;

                            case 86038:
                                result.Success = false;
                                result.Message = "二维码已过期，请重新生成";
                                progress?.Report("二维码已过期");
                                return result;

                            case 86090:
                                progress?.Report("二维码已扫描，请在手机上确认");
                                break;

                            case 86101:
                                progress?.Report("等待扫码...");
                                break;

                            default:
                                progress?.Report($"状态: {message}");
                                break;
                        }

                        await Task.Delay(3000, _pollingCancellationTokenSource.Token);
                        currentRetry++;
                    }
                    catch (TaskCanceledException)
                    {
                        result.Success = false;
                        result.Message = "登录已取消";
                        break;
                    }
                    catch (Exception ex)
                    {
                        progress?.Report($"轮询错误: {ex.Message}");
                        await Task.Delay(3000, _pollingCancellationTokenSource.Token);
                        currentRetry++;
                    }
                }

                if (!result.Success && string.IsNullOrEmpty(result.Message))
                {
                    result.Success = false;
                    result.Message = "登录超时";
                }

                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = $"登录过程出错: {ex.Message}";
                return result;
            }
        }

        /// <summary>
        /// 停止正在进行的登录状态轮询。可重复调用。
        /// </summary>
        public void StopPolling()
        {
            _pollingCancellationTokenSource?.Cancel();
        }

        private void ExtractCookiesFromHeaders(IEnumerable<string> cookieHeaders, LoginResult result)
        {
            foreach (var header in cookieHeaders)
            {
                var cookies = header.Split(';');
                foreach (var cookie in cookies)
                {
                    var parts = cookie.Trim().Split('=');
                    if (parts.Length >= 2)
                    {
                        var name = parts[0].Trim();
                        var value = parts[1].Trim();

                        switch (name)
                        {
                            case "SESSDATA":
                                result.SessData = value;
                                break;
                            case "bili_jct":
                                result.BiliJct = value;
                                break;
                            case "DedeUserID":
                                result.DedeUserID = value;
                                break;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 将登录结果持久化到 Cookie 文件（JSON 序列化，有效期标记为 1 个月）。
        /// </summary>
        /// <param name="loginResult">扫码登录成功后得到的凭据。</param>
        /// <remarks>
        /// 当前实现直接写入明文 JSON（DPAPI 加密代码处于注释状态），凭据文件应存放在仅当前用户可读的目录。
        /// </remarks>
        /// <exception cref="Exception">写入文件失败时抛出。</exception>
        public void SaveCookies(LoginResult loginResult)
        {
            try
            {
                var cookieData = new CookieData
                {
                    SessData = loginResult.SessData,
                    BiliJct = loginResult.BiliJct,
                    DedeUserID = loginResult.DedeUserID,
                    RefreshToken = loginResult.RefreshToken,
                    LastUpdate = DateTime.Now,
                    ExpireTime = DateTime.Now.AddMonths(1),
                    // 保存设备信息
                    DeviceInfo = _deviceInfo
                };

                string json = JsonSerializer.Serialize(cookieData, new JsonSerializerOptions
                {
                    WriteIndented = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });
                byte[] encryptedBytes = Encoding.UTF8.GetBytes(json);
                //byte[] encryptedBytes = ProtectedData.Protect(
                //    Encoding.UTF8.GetBytes(json),
                //    null,
                //    DataProtectionScope.LocalMachine);

                File.WriteAllBytes(_cookieFilePath, encryptedBytes);
            }
            catch (Exception ex)
            {
                throw new Exception($"保存Cookie失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 从 Cookie 文件读取登录凭据。
        /// </summary>
        /// <returns>读取成功返回 Cookie 数据；文件不存在时返回 null。</returns>
        /// <exception cref="Exception">文件存在但内容无法解析时抛出。</exception>
        public CookieData LoadCookies()
        {
            try
            {
                if (!File.Exists(_cookieFilePath))
                {
                    return null;
                }

                byte[] encryptedBytes = File.ReadAllBytes(_cookieFilePath);
                //byte[] decryptedBytes = ProtectedData.Unprotect(encryptedBytes, null, DataProtectionScope.LocalMachine);
                string json = Encoding.UTF8.GetString(encryptedBytes);

                return JsonSerializer.Deserialize<CookieData>(json, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });
            }
            catch (Exception ex)
            {
                throw new Exception($"读取Cookie失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 校验 Cookie 是否仍然有效：先检查本地过期时间，再请求 B 站用户信息接口确认。
        /// </summary>
        /// <param name="cookies">待校验的 Cookie 数据，允许为 null。</param>
        /// <returns>未过期且接口返回成功时为 true；null、已过期或请求异常均返回 false。</returns>
        public async Task<bool> ValidateCookiesAsync(CookieData cookies)
        {
            if (cookies == null || string.IsNullOrEmpty(cookies.SessData) || cookies.ExpireTime < DateTime.Now)
                return false;

            try
            {
                using var client = new HttpClient();
                client.DefaultRequestHeaders.Add("Cookie", $"SESSDATA={cookies.SessData}; bili_jct={cookies.BiliJct}");
                client.DefaultRequestHeaders.Add("User-Agent", _deviceInfo.GetFullUserAgent());

                // 修改：添加设备信息头
                client.DefaultRequestHeaders.Add("X-Device-Id", _deviceInfo.DeviceId);
                client.DefaultRequestHeaders.Add("X-Device-Name", _deviceInfo.DeviceName);

                var response = await client.GetAsync("https://api.bilibili.com/x/space/myinfo");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 删除本地 Cookie 文件；文件不存在时静默返回。
        /// </summary>
        public void ClearCookies()
        {
            if (File.Exists(_cookieFilePath))
            {
                File.Delete(_cookieFilePath);
            }
        }

        /// <summary>
        /// 释放轮询取消令牌与 HTTP 客户端。调用后不应再使用本实例。
        /// </summary>
        public void Dispose()
        {
            _pollingCancellationTokenSource?.Dispose();
            _httpClient?.Dispose();
        }
    }
}