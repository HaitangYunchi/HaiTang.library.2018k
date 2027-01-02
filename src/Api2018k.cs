/*----------------------------------------------------------------
 * 版权所有 (c) 2025 HaiTangYunchi  保留所有权利
 * CLR版本：4.0.30319.42000
 * 公司名称：HaiTangYunchi
 * 命名空间： HaiTang.Library.Api2018k
 * 唯一标识：62a74e2f-ef1d-4b37-956d-2e572887051c
 * 文件名：Api2018k
 * 
 * 创建者：海棠云螭
 * 电子邮箱：haitangyunchi@126.com
 * 创建时间：2025/12/1 14:04:17
 * 版本：V1.0.0
 * 描述：v3 版本 API 封装库 门面类
 *
 * ----------------------------------------------------------------
 * 修改人：
 * 时间：
 * 修改说明：
 *
 * 版本：V1.0.1
 *----------------------------------------------------------------*/

using HaiTang.Library.Api2018k.Internal.Json;
using HaiTang.Library.Api2018k.Internal.Models;
using HaiTang.Library.Api2018k.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace HaiTang.Library.Api2018k
{
    /// <summary>
    /// 提供与软件更新、用户管理、卡密验证、云变量操作等相关的 API 封装方法。
    /// 支持多 API 地址故障转移、健康检测、加密解密等功能。
    /// 此类是密封的，实现 IDisposable，敏感信息通过 Constants 安全委托访问。
    /// </summary>
    public sealed class Update : IDisposable
    {
        #region 常量定义

        private static readonly string _error = "<空>";
        private static readonly string _worring = "<错误>";
        private const string DefaultApiUrl = "http://api.2018k.cn";
        
        /// <summary>
        /// 表示永久有效的时间戳值（2100-01-01 00:00:00 UTC）
        /// </summary>
        private const long PermanentTimestamp = 7258089599000;
        private static string OpenApiUrl = DefaultApiUrl;
        private static string ErrorApiUrl = "0.0.0.0";

        private static int currentApiIndex = 0;
        private static readonly Dictionary<string, ApiHealthStatus> apiHealthStatus = new Dictionary<string, ApiHealthStatus>();
        private static readonly TimeSpan healthCacheDuration = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan healthCheckTimeout = TimeSpan.FromSeconds(5);
        private static readonly object lockObject = new object();

        // 全局单例 HttpClient
        private static readonly HttpClient _httpClient;
        private static readonly HttpClient healthCheckClient;
        private bool _disposed = false;

        /// <summary>
        /// 实例级取消源：<see cref="Dispose"/> 时取消，用于中断在途的 /v3 请求。
        /// </summary>
        private readonly CancellationTokenSource _disposeCts = new();

        #endregion

        #region 静态构造函数（初始化HttpClient和健康状态）

        static Update()
        {
            var handler = new SocketsHttpHandler
            {
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                PooledConnectionIdleTimeout = TimeSpan.FromMinutes(1),
                MaxConnectionsPerServer = 10,
                EnableMultipleHttp2Connections = true
            };
            _httpClient = new HttpClient(handler);
            _httpClient.Timeout = TimeSpan.FromSeconds(30);
            _httpClient.DefaultRequestHeaders.ConnectionClose = false;

            healthCheckClient = new HttpClient(new HttpClientHandler { ServerCertificateCustomValidationCallback = (_, _, _, _) => true })
            {
                Timeout = healthCheckTimeout
            };

            foreach (var apiUrl in Constants.ApiAddressList)
                apiHealthStatus[apiUrl] = new ApiHealthStatus();

            StartBackgroundHealthCheck();
        }

        #endregion

        #region 缓存相关

        private static Mysoft _cachedSoftwareInfo = new Mysoft();
        private static bool _isSoftwareSuccess = false;
        private static DateTime _lastCacheTime = DateTime.MinValue;
        private static readonly object _cacheLock = new object();
        private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

        private static UserInfo _cachedUserInfo = new UserInfo();
        private static DateTime _userLastCacheTime = DateTime.MinValue;
        private static readonly object _UserCacheLock = new object();
        private static readonly TimeSpan UserCacheDuration = TimeSpan.FromMinutes(5);

        /// <summary>
        /// 获取缓存的软件信息
        /// </summary>
        /// <returns>返回缓存的软件信息对象</returns>
        public static Mysoft GetCachedSoftwareInfo()
        {
            lock (_cacheLock) { return _cachedSoftwareInfo ?? new Mysoft(); }
        }

        /// <summary>
        /// 设置缓存的软件信息
        /// </summary>
        /// <param name="success">是否成功获取软件信息</param>
        /// <param name="softwareInfo">要缓存的软件信息对象</param>
        public static void SetCachedSoftwareInfo(bool success, Mysoft softwareInfo)
        {
            lock (_cacheLock)
            {
                _cachedSoftwareInfo = softwareInfo;
                _isSoftwareSuccess = success;
                _lastCacheTime = DateTime.Now;
            }
        }

        /// <summary>
        /// 检查软件信息缓存是否有效
        /// </summary>
        /// <returns>如果缓存有效返回true，否则返回false</returns>
        public static bool IsCacheValid()
        {
            lock (_cacheLock)
            {
                return _cachedSoftwareInfo != null && DateTime.Now - _lastCacheTime < CacheDuration;
            }
        }

        /// <summary>
        /// 清除软件信息缓存
        /// </summary>
        public static void ClearStaticCache()
        {
            lock (_cacheLock) { _cachedSoftwareInfo = new Mysoft(); _lastCacheTime = DateTime.MinValue; }
        }

        /// <summary>
        /// 获取缓存的用户信息
        /// </summary>
        /// <returns>返回缓存的用户信息对象</returns>
        public static UserInfo GetCachedUserInfo()
        {
            lock (_UserCacheLock) { return _cachedUserInfo ?? new UserInfo(); }
        }

        /// <summary>
        /// 设置缓存的用户信息
        /// </summary>
        /// <param name="userInfo">要缓存的用户信息对象</param>
        public static void SetCachedUserInfo(UserInfo userInfo)
        {
            lock (_UserCacheLock)
            {
                _cachedUserInfo = userInfo;
                _userLastCacheTime = DateTime.Now;
            }
        }

        /// <summary>
        /// 检查用户信息缓存是否有效
        /// </summary>
        /// <returns>如果缓存有效返回true，否则返回false</returns>
        public static bool IsUserCacheValid()
        {
            lock (_UserCacheLock)
            {
                return _cachedUserInfo != null && DateTime.Now - _userLastCacheTime < UserCacheDuration;
            }
        }

        /// <summary>
        /// 清除用户信息缓存
        /// </summary>
        public static void ClearUserCache()
        {
            lock (_UserCacheLock) { _cachedUserInfo = new UserInfo(); _userLastCacheTime = DateTime.MinValue; }
        }

        #endregion

        #region 服务器时间校准

        /// <summary>
        /// 服务端时间与本机时间的偏移量。
        /// <para>由 <c>obtainSoftware</c> 返回的 <c>timeStamp</c> 采样后平滑得出（最近 3 次取中位数），
        /// 尚未取得采样时为 <see cref="TimeSpan.Zero"/>，即回退本机 UTC 时间。</para>
        /// </summary>
        public static TimeSpan ServerTimeOffset { get; private set; } = TimeSpan.Zero;

        private static readonly object _serverTimeLock = new();

        private static readonly Queue<long> _serverTimeSamples = new();

        /// <summary>
        /// 记录一次服务端时间采样并重算偏移量。
        /// </summary>
        /// <param name="serverMilliseconds">服务端时间戳（毫秒）</param>
        /// <param name="localMilliseconds">本机 UTC 时间戳（毫秒）</param>
        private static void RecordServerTime(long serverMilliseconds, long localMilliseconds)
        {
            if (serverMilliseconds <= 0)
            {
                return;
            }

            lock (_serverTimeLock)
            {
                _serverTimeSamples.Enqueue(serverMilliseconds - localMilliseconds);
                while (_serverTimeSamples.Count > 3)
                {
                    _serverTimeSamples.Dequeue();
                }

                long[] ordered = _serverTimeSamples.OrderBy(value => value).ToArray();
                ServerTimeOffset = TimeSpan.FromMilliseconds(ordered[ordered.Length / 2]);
            }
        }

        /// <summary>
        /// 当前时间戳（毫秒），已叠加服务端时间偏移，用于服务端 10~20 秒时效校验。
        /// </summary>
        private long NowMs()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + (long)ServerTimeOffset.TotalMilliseconds;
        }

        #endregion

        #region 软件实例方法

        /// <summary>
        /// 初始化并检测实例是否正常
        /// </summary>
        /// <param name="ID">软件ID，可选参数。如果提供，将通过安全方式设置到Constants中</param>
        /// <param name="key">开发者密钥，可选参数。如果提供，将通过安全方式设置到Constants中</param>
        /// <param name="Code">机器码，可选参数。如果不提供，将自动获取</param>
        /// <returns>返回一个元组，包含是否成功和软件配置信息</returns>
        public async Task<(bool Success, Mysoft? config)> InitializationAsync(string? ID = null, string? key = null, string? Code = null)
        {
            // 如果参数非空，则通过安全方式设置 Constants（仅当未通过 SecureString 设置时）
            // 如果参数为空，则自动则使用 Constants 中的值，并获取机器码并设置到 Constants
            if (!string.IsNullOrEmpty(ID))
            {
                var secureId = Tools.CreateSecureString(ID);
                Tools.SetSoftwareId(secureId);
            }
            if (!string.IsNullOrEmpty(key))
            {
                var secureKey = Tools.CreateSecureString(key);
                Tools.SetDeveloperKey(secureKey);
            }
            Constants.LOCAL_MACHINE_CODE = Code ?? Tools.GetMachineCodeEx();

            if (IsCacheValid())
                return (GetCachedSoftwareInfo().author != null, GetCachedSoftwareInfo());

            try
            {
                var softwareInfo = await GetSoftwareInfoAsync().ConfigureAwait(false);
                if (softwareInfo?.author != null)
                    SetCachedSoftwareInfo(true, softwareInfo);
                return (softwareInfo?.author != null, softwareInfo);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "获取软件信息时发生异常");
                return (false, null);
            }
        }

        /// <summary>
        /// 检查软件是否已可用
        /// </summary>
        /// <returns>成功返回true，否则返回false</returns>
        [Obsolete("方法已经合并到 InitializationAsync()，2027年01月01日正式禁用此方法", false)]
        public async Task<bool> GetSoftCheck()
        {
            var (success, _) = await InitializationAsync();
            return success;
        }

        /// <summary>
        /// 获取软件的全部配置信息
        /// </summary>
        /// <returns>返回软件配置信息对象</returns>
        public async Task<Mysoft> GetSoftAll()
        {
            var (_, softwareInfo) = await InitializationAsync();
            return softwareInfo ?? new Mysoft();
        }

        /// <summary>
        /// 获取软件ID
        /// </summary>
        /// <returns>返回软件ID字符串</returns>
        public async Task<string> GetSoftwareID()
        {
            var (_, info) = await InitializationAsync();
            return info?.softwareId ?? _error;
        }

        /// <summary>
        /// 获取软件版本号
        /// </summary>
        /// <returns>返回版本号字符串</returns>
        public async Task<string> GetVersionNumber()
        {
            var (_, info) = await InitializationAsync();
            return info?.versionNumber ?? _error;
        }

        /// <summary>
        /// 获取软件名称
        /// </summary>
        /// <returns>返回软件名称字符串</returns>
        public async Task<string> GetSoftwareName()
        {
            var (_, info) = await InitializationAsync();
            return info?.softwareName ?? _error;
        }

        /// <summary>
        /// 获取版本信息
        /// </summary>
        /// <returns>返回版本信息字符串</returns>
        public async Task<string> GetVersionInformation()
        {
            var (_, info) = await InitializationAsync();
            return info?.versionInformation ?? _error;
        }

        /// <summary>
        /// 获取软件公告
        /// </summary>
        /// <returns>返回公告内容字符串</returns>
        public async Task<string> GetNotice()
        {
            var (_, info) = await InitializationAsync();
            return info?.notice ?? _error;
        }

        /// <summary>
        /// 获取软件下载链接
        /// </summary>
        /// <returns>返回下载链接字符串</returns>
        public async Task<string> GetDownloadLink()
        {
            var (_, info) = await InitializationAsync();
            return info?.downloadLink ?? _error;
        }

        /// <summary>
        /// 获取软件访问次数
        /// </summary>
        /// <returns>返回访问次数字符串</returns>
        public async Task<string> GetNumberOfVisits()
        {
            var (_, info) = await InitializationAsync();
            return info?.numberOfVisits.ToString() ?? _error;
        }

        /// <summary>
        /// 获取软件最低版本要求
        /// </summary>
        /// <returns>返回最低版本号字符串</returns>
        public async Task<string> GetMiniVersion()
        {
            var (_, info) = await InitializationAsync();
            return info?.miniVersion ?? _error;
        }

        /// <summary>
        /// 检查软件是否有效
        /// </summary>
        /// <returns>如果软件有效返回true，否则返回false</returns>
        public async Task<bool> GetIsItEffective()
        {
            var (_, info) = await InitializationAsync();
            return info?.isItEffective ?? false;
        }

        /// <summary>
        /// 获取软件过期日期
        /// </summary>
        /// <returns>返回过期日期字符串</returns>
        public async Task<string> GetExpirationDate()
        {
            var (_, info) = await InitializationAsync();
            return info?.expirationDate.ToString() ?? _error;
        }

        /// <summary>
        /// 获取软件备注信息
        /// </summary>
        /// <returns>返回备注信息字符串</returns>
        public async Task<string> GetRemarks()
        {
            var (_, info) = await InitializationAsync();
            return info?.networkVerificationRemarks ?? _error;
        }

        /// <summary>
        /// 获取软件有效天数（只取 <c>numberOfDays</c>，不再降级取小时/分钟）。
        /// </summary>
        /// <returns>有效天数，0 表示未按天设置</returns>
        /// <remarks>10 小时卡密返回 0，请改用 <see cref="GetNumberOfHours"/>。</remarks>
        public async Task<int> GetNumberOfDays()
        {
            var (_, info) = await InitializationAsync();
            return info?.numberOfDays ?? 0;
        }

        /// <summary>
        /// 获取软件有效小时数（只取 <c>numberOfHours</c>）。
        /// </summary>
        /// <returns>有效小时数，0 表示未按小时设置</returns>
        public async Task<int> GetNumberOfHours()
        {
            var (_, info) = await InitializationAsync();
            return info?.numberOfHours ?? 0;
        }

        /// <summary>
        /// 获取软件有效分钟数（只取 <c>numberOfMinutes</c>）。
        /// </summary>
        /// <returns>有效分钟数，0 表示未按分钟设置</returns>
        public async Task<int> GetNumberOfMinutes()
        {
            var (_, info) = await InitializationAsync();
            return info?.numberOfMinutes ?? 0;
        }

        /// <summary>
        /// 获取网络验证ID
        /// </summary>
        /// <returns>返回网络验证ID字符串</returns>
        public async Task<string> GetNetworkVerificationId()
        {
            var (_, info) = await InitializationAsync();
            return info?.networkVerificationId ?? _error;
        }

        /// <summary>
        /// 获取时间戳
        /// </summary>
        /// <returns>返回时间戳数值</returns>
        public async Task<long> GetTimeStamp()
        {
            var (_, info) = await InitializationAsync();
            return info?.timeStamp ?? 0;
        }

        /// <summary>
        /// 检查是否需要强制更新
        /// </summary>
        /// <returns>如果需要强制更新返回true，否则返回false</returns>
        public async Task<bool> GetMandatoryUpdate()
        {
            var (_, info) = await InitializationAsync();
            return info?.mandatoryUpdate ?? false;
        }

        /// <summary>
        /// 获取软件MD5值
        /// </summary>
        /// <returns>返回MD5字符串</returns>
        public async Task<string> GetSoftwareMd5()
        {
            var (_, info) = await InitializationAsync();
            return info?.softwareMd5 ?? _error;
        }

        /// <summary>
        /// 获取指定名称的云变量值
        /// </summary>
        /// <param name="VarName">云变量名称</param>
        /// <returns>返回云变量值字符串</returns>
        public async Task<string> GetCloudVariables(string VarName)
        {
            var (JsonData, Success) = await GetCloudVariablesData();
            if (!Success) return _error;
            if (string.IsNullOrWhiteSpace(JsonData)) return string.Empty;
            try
            {
                JArray jsonArray = JArray.Parse(JsonData);
                List<KeyValuePair<string, string>> configList = new List<KeyValuePair<string, string>>();
                foreach (JObject item in jsonArray)
                {
                    string CloudKey = item["key"]?.ToString() ?? string.Empty;
                    string CloudValue = item["value"]?.ToString() ?? string.Empty;
                    configList.Add(new KeyValuePair<string, string>(CloudKey, CloudValue));
                }

                // 变量不存在时返回空字符串，避免调用方对 null 做二次判空
                var _Var = configList.FirstOrDefault(p => p.Key == VarName);
                return _Var.Value ?? string.Empty;
            }
            catch (Exception ex)
            {
                Log.Warn($"解析云变量数据失败：{ex.Message}");
                return string.Empty;
            }
        }

        /// <summary>
        /// 获取实例下所有云变量
        /// </summary>
        /// <returns>返回JSON格式的云变量数据；无变量或解析失败时返回 <c>{}</c></returns>
        public async Task<string> GetCloudVarArray()
        {
            var (JsonData, Success) = await GetCloudVariablesData();
            if (!Success) return _error;
            if (string.IsNullOrWhiteSpace(JsonData)) return "{}";
            try
            {
                JArray jsonArray = JArray.Parse(JsonData);
                JObject result = new();
                foreach (JObject item in jsonArray)
                {
                    string key = item["key"]?.ToString() ?? string.Empty;
                    string value = item["value"]?.ToString() ?? string.Empty;
                    result[key] = value;
                }
                return Tools.ToJson(result);
            }
            catch (Exception ex)
            {
                Log.Warn($"解析云变量数据失败，已返回空对象：{ex.Message}");
                return "{}";
            }
        }

        private async Task<(string JsonData, bool Success)> GetCloudVariablesData()
        {
            var (success, _) = await InitializationAsync();
            if (!success) return (string.Empty, false);
            string jsonData = string.Empty;
            bool result = false;
            await ExecuteApiRequest(async (apiUrl) =>
            {
                string softwareId = Tools.ExecuteWithSoftwareId(id => id);
                string requestUrl = $"{apiUrl}/v3/getCloudVariables?softwareId={softwareId}&isAPI=y";
                var response = await _httpClient.GetAsync(requestUrl);
                response.EnsureSuccessStatusCode();
                string jsonString = await response.Content.ReadAsStringAsync();
                var _JsonData = JsonConvert.DeserializeObject<Json2018K>(jsonString, JsonSettings.V3);
                string key = Tools.ExecuteWithDeveloperKey(k => k);
                jsonData = _JsonData?.data != null ? Tools.ServerDecrypt(_JsonData.data, key) : string.Empty;
                result = true;
                return string.Empty;
            });
            return (jsonData, result);
        }

        /// <summary>
        /// 更新云变量值
        /// </summary>
        /// <param name="VarKey">云变量名称</param>
        /// <param name="Value">新的云变量值</param>
        /// <returns>返回操作结果，包含成功状态和消息</returns>
        [Obsolete("改用 UpdateCloudVariableAsync，可拿到服务端业务码与中文失败原因。")]
        public async Task<(bool success, string message)> updateCloudVariables(string VarKey, string Value)
        {
            try
            {
                bool _response = await ExecuteApiRequest(async (apiUrl) =>
                {
                    var data = new JObject { ["key"] = VarKey, ["value"] = Value };
                    string key = Tools.ExecuteWithDeveloperKey(k => k);
                    string encryptedData = Tools.ServerEncrypt(data, key);
                    string softwareId = Tools.ExecuteWithSoftwareId(id => id);
                    string requestUrl = $"{apiUrl}/v3/updateCloudVariables?info={Uri.EscapeDataString(encryptedData)}&softwareId={softwareId}&isAPI=y";
                    var response = await _httpClient.GetAsync(requestUrl);
                    response.EnsureSuccessStatusCode();
                    string responseContent = await response.Content.ReadAsStringAsync();
                    var _JsonData = JsonConvert.DeserializeObject<Json2018K>(responseContent, JsonSettings.V3);
                    return (_JsonData?.success ?? false) ? "true" : "false";
                }) == "true";
                return (_response, _response ? $"{{\"key\":\"{VarKey}\",\"value\":\"{Value}\"}}" : "失败");
            }
            catch
            {
                Log.Error("修改云变量失败,网络异常或程序错误");
                return (false, "失败,网络异常或程序错误");
            }
        }

        /// <summary>
        /// 写入云变量，并返回服务端完整结果（业务码、中文原因与原始响应）。
        /// </summary>
        /// <param name="VarKey">变量名</param>
        /// <param name="Value">变量值</param>
        /// <param name="ct">取消令牌</param>
        /// <returns>
        /// 失败时 <see cref="V3Result{T}.Message"/> 为服务端中文原因，<see cref="V3Result{T}.RawData"/> 为原始响应，
        /// 可直接展示给用户或写入日志。
        /// </returns>
        /// <remarks>
        /// 服务端对“与云端当前值完全相同”的写入会返回 <c>success:false / 操作失败了</c>，
        /// 调用方应先比对旧值，避免把未修改的内容再次提交。
        /// </remarks>
        /// <exception cref="ArgumentException">变量名为空</exception>
        public async Task<V3Result<string>> UpdateCloudVariableAsync(
            string VarKey, string Value, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(VarKey))
            {
                throw new ArgumentException("云变量名称不能为空。", nameof(VarKey));
            }

            string developerKey = Tools.ExecuteWithDeveloperKey(k => k);
            string encryptedData = Tools.ServerEncrypt(new JObject { ["key"] = VarKey, ["value"] = Value }, developerKey);
            var query = new Dictionary<string, string?>
            {
                ["info"] = encryptedData
            };

            V3Result<string> result = await InvokeV3Async(
                "updateCloudVariables", query, needDecrypt: false, HttpMethod.Get, null, ct).ConfigureAwait(false);

            if (result.Success)
            {
                Log.Info($"云变量写入成功：{VarKey}");
            }
            else
            {
                Log.Warn($"云变量写入失败：{VarKey} Code={result.Code} Message={result.Message} 原始响应={result.RawData}");
            }

            return result;
        }

        /// <summary>
        /// 激活卡密（绑定当前机器码）。
        /// </summary>
        /// <param name="authId">卡密编号</param>
        /// <param name="ct">取消令牌</param>
        /// <returns>成功时 <c>Success = true</c>；失败时 <c>Code</c> 为 1001~1016 业务错误码（如 1013 已使用、1014 卡密异常）</returns>
        /// <exception cref="ArgumentException"><paramref name="authId"/> 为空</exception>
        public async Task<V3Result<string>> ActivateAsync(string authId, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(authId))
            {
                throw new ArgumentException("卡密编号不能为空。", nameof(authId));
            }

            var query = new Dictionary<string, string?>
            {
                ["authId"] = authId,
                ["machineCode"] = Constants.LOCAL_MACHINE_CODE
            };
            return await InvokeV3Async("activation", query, needDecrypt: false, HttpMethod.Get, null, ct)
                .ConfigureAwait(false);
        }

        /// <summary>
        /// 发送消息到服务器
        /// </summary>
        /// <param name="message">要发送的消息内容</param>
        /// <returns>返回服务器响应内容</returns>
        public async Task<string> MessageSend(string message)
        {
            return await ExecuteApiRequest(async (apiUrl) =>
            {
                message = Uri.EscapeDataString(message);
                string softwareId = Tools.ExecuteWithSoftwareId(id => id);
                string url = $"{apiUrl}/v3/messageSend?softwareId={softwareId}&message={message}&isAPI=y";
                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();
                string responseContent = await response.Content.ReadAsStringAsync();
                try
                {
                    var jsonObject = JsonConvert.DeserializeObject(responseContent, JsonSettings.V3);
                    return jsonObject is null ? responseContent : Tools.ToJson(jsonObject);
                }
                catch { return responseContent; }
            });
        }

        /// <summary>
        /// 创建卡密。
        /// </summary>
        /// <param name="day">有效天数，null 表示不按天限制</param>
        /// <param name="hour">有效小时数，null 表示不按小时限制</param>
        /// <param name="minute">有效分钟数，null 表示不按分钟限制</param>
        /// <param name="remark">备注</param>
        /// <param name="bindCount">最大换绑次数，null 表示不限次</param>
        /// <param name="ct">取消令牌</param>
        /// <returns>成功时 <c>Data.AuthId</c> 为新卡密编号；失败时 <c>Code</c> 为业务错误码（1016 = 请求数据已过期）</returns>
        /// <remarks>请求时间戳使用服务端校准时间（<see cref="ServerTimeOffset"/>），服务端允许 20 秒偏差。</remarks>
        public async Task<V3Result<V3CreateAuthResult>> CreateAuthCardAsync(
            int? day = null,
            int? hour = null,
            int? minute = null,
            string? remark = null,
            int? bindCount = null,
            CancellationToken ct = default)
        {
            var payload = new CreateAuthPayload
            {
                Day = day,
                Hour = hour,
                Minute = minute,
                Remark = remark,
                Times = NowMs()
            };

            var query = new Dictionary<string, string?>
            {
                ["info"] = Tools.ServerEncrypt(payload, Tools.ExecuteWithDeveloperKey(key => key)),
                ["bindCount"] = bindCount?.ToString()
            };

            V3Result<string> result = await InvokeV3Async(
                "createNetworkAuthentication", query, needDecrypt: false, HttpMethod.Get, null, ct)
                .ConfigureAwait(false);

            if (!result.Success)
            {
                return new V3Result<V3CreateAuthResult>
                {
                    Success = false,
                    Code = result.Code,
                    Message = result.Message,
                    RawData = result.RawData
                };
            }

            string authId = result.Data?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(authId))
            {
                return new V3Result<V3CreateAuthResult>
                {
                    Success = false,
                    Code = V3ErrorCode.DataFormatError,
                    Message = "服务端未返回卡密编号。",
                    RawData = result.RawData
                };
            }

            return new V3Result<V3CreateAuthResult>
            {
                Success = true,
                Code = result.Code,
                Message = result.Message,
                Data = new V3CreateAuthResult { AuthId = authId },
                RawData = result.RawData
            };
        }


        /// <summary>
        /// 解绑 / 换绑卡密。
        /// </summary>
        /// <param name="authId">卡密编号</param>
        /// <param name="machineCode">新的机器码；传 null 表示仅解绑</param>
        /// <param name="ct">取消令牌</param>
        /// <returns>失败时 <c>Code</c> 为业务错误码（1015 = 已达到最大换绑次数、1011 = 卡密不存在）</returns>
        /// <exception cref="ArgumentException"><paramref name="authId"/> 为空</exception>
        public async Task<V3Result<string>> ReplaceBindAsync(
            string authId,
            string? machineCode = null,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(authId))
            {
                throw new ArgumentException("卡密编号不能为空。", nameof(authId));
            }

            var payload = new JObject
            {
                ["authId"] = authId,
                ["machineCode"] = machineCode ?? string.Empty
            };

            var query = new Dictionary<string, string?>
            {
                ["info"] = Tools.ServerEncrypt(payload, Tools.ExecuteWithDeveloperKey(key => key))
            };

            return await InvokeV3Async("replaceBind", query, needDecrypt: false, HttpMethod.Get, null, ct)
                .ConfigureAwait(false);
        }

        /// <summary>
        /// 获取剩余使用时间
        /// </summary>
        /// <returns>返回剩余使用时间（毫秒），-1表示永久有效，0表示已过期，1表示未激活</returns>
        public async Task<long> GetRemainingUsageTime()
        {
            var (_, softwareInfo) = await InitializationAsync();
            if (softwareInfo == null) return 1;
            try
            {
                if (softwareInfo.isItEffective && softwareInfo.expirationDate == PermanentTimestamp)
                    return -1;
                else if (softwareInfo.isItEffective && softwareInfo.expirationDate > 0)
                {
                    long currentTimestamp = DateTimeOffset.Now.ToUnixTimeMilliseconds();
                    long timestamp = softwareInfo.expirationDate - currentTimestamp;
                    return timestamp > 0 ? timestamp : 0;
                }
                else return 1;
            }
            catch { return 0; }
        }

        /// <summary>
        /// 获取网络验证码
        /// </summary>
        /// <returns>返回网络验证码字符串</returns>
        public async Task<string> GetNetworkCode()
        {
            var (success, _) = await InitializationAsync();
            if (!success) return _error;
            return await ExecuteApiRequest(async (apiUrl) =>
            {
                string softwareId = Tools.ExecuteWithSoftwareId(id => id);
                var requestData = new { softwareId = softwareId, isAPI = "y" };
                string json = System.Text.Json.JsonSerializer.Serialize(requestData);
                using var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync(apiUrl + "/v3/captcha", content);
                string jsonString = await response.Content.ReadAsStringAsync();
                var _JsonData = JsonConvert.DeserializeObject<Json2018K>(jsonString, JsonSettings.V3);
                string key = Tools.ExecuteWithDeveloperKey(k => k);
                return _JsonData?.data != null ? Tools.ServerDecrypt(_JsonData.data, key) : string.Empty;
            });
        }

        /// <summary>
        /// 检查输入值是否在白名单中
        /// </summary>
        /// <param name="input">要检查的输入值</param>
        /// <returns>
        /// 返回一个元组，包含：
        /// - Success: 操作是否成功
        /// - Message: 操作结果消息
        /// </returns>
        public async Task<(bool Success, string Message)> GetWhiteList(string input)
        {
            var (success, _) = await InitializationAsync();
            if (!success) return (false, _error);
            string jsonData = string.Empty;
            bool result = false;
            string _message =await ExecuteApiRequest(async (apiUrl) =>
            {
                string softwareId = Tools.ExecuteWithSoftwareId(id => id);
                string requestUrl = $"{apiUrl}/v3/getWhiteList?softwareId={softwareId}&check={input}&isAPI=y";
                var response = await _httpClient.GetAsync(requestUrl);
                response.EnsureSuccessStatusCode();
                string jsonString = await response.Content.ReadAsStringAsync();
                var _JsonData = JsonConvert.DeserializeObject<Json2018K>(jsonString, JsonSettings.V3);
                string key = Tools.ExecuteWithDeveloperKey(k => k);
                jsonData = _JsonData?.data != null ? Tools.ServerDecrypt(_JsonData.data, key) : string.Empty;
                Tools.ToBoolean(jsonData, out bool _result);
                if (_result)
                {
                    result = true;
                    return $"已在白名单中找到  {input}";
                }
                else
                {
                    result = false;
                    return $"未在白名单中找到  {input}";
                }
                
            });
            return (result, _message);

        }

        /// <summary>
        /// 检查输入值是否在黑名单中
        /// </summary>
        /// <param name="input">要检查的输入值</param>
        /// <returns>
        /// 返回一个元组，包含：
        /// - Success: 操作是否成功
        /// - Message: 操作结果消息
        /// </returns>
        public async Task<(bool Success, string Message)> GetBlackList(string input)
        {
            bool result = false;
            var (success, _) = await InitializationAsync();
            if (!success) return (false, _error);
            string jsonData = string.Empty;
            string _message = await ExecuteApiRequest(async (apiUrl) =>
            {
                string softwareId = Tools.ExecuteWithSoftwareId(id => id);
                string requestUrl = $"{apiUrl}/v3/getBlackList?softwareId={softwareId}&check={input}&isAPI=y";
                var response = await _httpClient.GetAsync(requestUrl);
                response.EnsureSuccessStatusCode();
                string jsonString = await response.Content.ReadAsStringAsync();
                var _JsonData = JsonConvert.DeserializeObject<Json2018K>(jsonString, JsonSettings.V3);
                string key = Tools.ExecuteWithDeveloperKey(k => k);
                jsonData = _JsonData?.data != null ? Tools.ServerDecrypt(_JsonData.data, key) : string.Empty;
                Tools.ToBoolean(jsonData, out bool _result);
                if (_result)
                {
                    result = true;
                    return $"已在黑名单中找到  {input}";
                }
                result = false;
                return $"未在黑名单中找到  {input}";

            });
            return (result, _message);
        }
        #endregion

        #region /v3 统一管道与新接口

        /// <summary>
        /// <c>/v3</c> 统一调用管道：拼 URL、注入 <c>softwareId</c> 与 <c>isAPI=y</c>、复用故障转移、判信封、按需解密。
        /// </summary>
        /// <param name="endpoint">接口名（不含 <c>/v3/</c> 前缀，如 <c>getAuthInfo</c>）</param>
        /// <param name="query">查询参数，值为 null 的项会被忽略</param>
        /// <param name="needDecrypt">是否用开发者密钥解密 <c>data</c></param>
        /// <param name="method">GET 或 POST</param>
        /// <param name="body">POST 请求体（GET 传 null）</param>
        /// <param name="ct">取消令牌</param>
        /// <returns>成功时 <c>Data</c> 为明文 JSON/文本；业务失败时 <c>Code</c> 为 1001~1016；SDK 侧失败为 -1</returns>
        private async Task<V3Result<string>> InvokeV3Async(
            string endpoint,
            IDictionary<string, string?>? query,
            bool needDecrypt,
            HttpMethod method,
            object? body,
            CancellationToken ct = default)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(Update));
            }

            // 与实例释放联动：Dispose 后所有在途请求立即取消
            using CancellationTokenSource linkedCts =
                CancellationTokenSource.CreateLinkedTokenSource(ct, _disposeCts.Token);
            CancellationToken token = linkedCts.Token;

            string softwareId = Tools.ExecuteWithSoftwareId(id => id);
            string developerKey = Tools.ExecuteWithDeveloperKey(key => key);
            bool isGet = method == HttpMethod.Get;

            var parameters = new List<string>();
            if (query is not null)
            {
                foreach (KeyValuePair<string, string?> pair in query)
                {
                    if (pair.Value is not null)
                    {
                        parameters.Add($"{pair.Key}={Uri.EscapeDataString(pair.Value)}");
                    }
                }
            }

            // softwareId 统一注入，避免每个方法各自拼接漏字段
            if (!string.IsNullOrEmpty(softwareId)
                && !parameters.Any(item => item.StartsWith("softwareId=", StringComparison.Ordinal)))
            {
                parameters.Add($"softwareId={Uri.EscapeDataString(softwareId)}");
            }

            if (isGet)
            {
                parameters.Add("isAPI=y");
            }

            string responseText;
            try
            {
                responseText = await ExecuteApiRequest(async (apiUrl) =>
                {
                    if (isGet)
                    {
                        string url = parameters.Count > 0
                            ? $"{apiUrl}/v3/{endpoint}?{string.Join("&", parameters)}"
                            : $"{apiUrl}/v3/{endpoint}";
                        using var response = await _httpClient.GetAsync(url, token).ConfigureAwait(false);
                        response.EnsureSuccessStatusCode();
                        return await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
                    }

                    string json = JsonConvert.SerializeObject(body ?? new { }, JsonSettings.V3);
                    using var content = new StringContent(json, Encoding.UTF8, "application/json");
                    using var response2 = await _httpClient.PostAsync($"{apiUrl}/v3/{endpoint}", content, token)
                        .ConfigureAwait(false);
                    response2.EnsureSuccessStatusCode();
                    return await response2.Content.ReadAsStringAsync(token).ConfigureAwait(false);
                }).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                // 由 Dispose 触发的中断
                throw new ObjectDisposedException(nameof(Update));
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"/v3/{endpoint} 请求异常");
                return V3Result<string>.Fail(-1, "网络异常或程序错误，请稍后重试。");
            }

            if (string.IsNullOrEmpty(responseText))
            {
                return V3Result<string>.Fail(-1, "网络异常或服务端无响应，请稍后重试。");
            }

            return ParseV3Response(responseText, needDecrypt, developerKey);
        }

        /// <summary>
        /// 解析 <c>/v3</c> 信封（<c>{ code, success, message, data }</c>）并按需解密。
        /// </summary>
        /// <param name="responseText">服务端原始响应</param>
        /// <param name="needDecrypt">是否解密 <c>data</c></param>
        /// <param name="developerKey">开发者密钥（即 openId）</param>
        private static V3Result<string> ParseV3Response(string responseText, bool needDecrypt, string developerKey)
        {
            JObject envelope;
            try
            {
                envelope = JObject.Parse(responseText);
            }
            catch (Exception ex)
            {
                Log.Warn($"解析 /v3 响应失败：{ex.Message}");
                return V3Result<string>.Fail(-1, "服务端响应不是合法 JSON。");
            }

            int code = 0;
            JToken? codeToken = envelope["code"];
            if (codeToken is not null && codeToken.Type != JTokenType.Null)
            {
                int.TryParse(codeToken.ToString(), out code);
            }

            bool success = false;
            JToken? successToken = envelope["success"];
            if (successToken is not null && successToken.Type != JTokenType.Null)
            {
                Tools.ToBoolean(successToken.ToString(), out success);
            }

            string message = envelope["message"]?.ToString() ?? string.Empty;

            if (!success)
            {
                int failCode = code == 0 ? -1 : code;
                return new V3Result<string>
                {
                    Success = false,
                    Code = failCode,
                    Message = string.IsNullOrWhiteSpace(message)
                        ? V3ErrorCode.GetDescription(failCode)
                        : message,
                    RawData = responseText
                };
            }

            JToken? dataToken = envelope["data"];
            string data = dataToken is null || dataToken.Type == JTokenType.Null
                ? string.Empty
                : dataToken.Type == JTokenType.String
                    ? dataToken.Value<string>() ?? string.Empty
                    : dataToken.ToString(Formatting.None);

            if (needDecrypt && data.Length > 0)
            {
                try
                {
                    data = Tools.ServerDecrypt(data, developerKey);
                }
                catch (Exception ex)
                {
                    Log.Warn($"解密 /v3 响应失败：{ex.Message}");
                    return V3Result<string>.Fail(-1, "解密失败。");
                }

                if (string.IsNullOrWhiteSpace(data))
                {
                    return V3Result<string>.Fail(-1, "解密失败。");
                }
            }

            return new V3Result<string>
            {
                Success = true,
                Code = code,
                Message = string.IsNullOrWhiteSpace(message) ? "请求成功" : message,
                Data = data,
                RawData = responseText
            };
        }

        /// <summary>
        /// 查询卡密详情（无需登录、无需激活）。
        /// </summary>
        /// <param name="authId">卡密编号</param>
        /// <param name="ct">取消令牌</param>
        /// <returns>成功时 <c>Data</c> 为卡密详情；永久卡 <c>ExpireAt</c> 为 null</returns>
        /// <exception cref="ArgumentException"><paramref name="authId"/> 为空</exception>
        public async Task<V3Result<V3AuthCardInfo>> GetAuthCardInfoAsync(
            string authId,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(authId))
            {
                throw new ArgumentException("卡密编号不能为空。", nameof(authId));
            }

            var query = new Dictionary<string, string?> { ["authId"] = authId };
            V3Result<string> result = await InvokeV3Async(
                "getAuthInfo", query, needDecrypt: true, HttpMethod.Get, null, ct).ConfigureAwait(false);

            if (!result.Success)
            {
                return new V3Result<V3AuthCardInfo>
                {
                    Success = false,
                    Code = result.Code,
                    Message = result.Message,
                    RawData = result.RawData
                };
            }

            V3AuthCardInfo? info;
            try
            {
                info = JsonConvert.DeserializeObject<V3AuthCardInfo>(result.Data ?? string.Empty, JsonSettings.V3);
            }
            catch (Exception ex)
            {
                Log.Warn($"解析卡密详情失败：{ex.Message}");
                return new V3Result<V3AuthCardInfo>
                {
                    Success = false,
                    Code = V3ErrorCode.DataFormatError,
                    Message = "卡密详情格式错误。",
                    RawData = result.RawData
                };
            }

            if (info is null)
            {
                return new V3Result<V3AuthCardInfo>
                {
                    Success = false,
                    Code = V3ErrorCode.DataFormatError,
                    Message = "卡密详情为空。",
                    RawData = result.RawData
                };
            }

            // 永久卡的到期时间对调用方无意义，统一归一为 null
            if (info.IsPermanent)
            {
                info.ExpireAt = null;
            }

            return new V3Result<V3AuthCardInfo>
            {
                Success = true,
                Code = result.Code,
                Message = result.Message,
                Data = info,
                RawData = result.RawData
            };
        }

        /// <summary>
        /// 校验登录态是否仍然有效。
        /// </summary>
        /// <param name="refreshToken">登录返回的刷新令牌（可传加密值，SDK 会自动解密；也接受已解密的明文）</param>
        /// <param name="ct">取消令牌</param>
        /// <returns>有效时 <c>Success = true</c> 且 <c>Data.IsValid = true</c>；
        /// 失效时 <c>Success = false</c>、<c>Message = "登录状态已过期"</c></returns>
        /// <exception cref="ArgumentException"><paramref name="refreshToken"/> 为空、疑似密文却解密失败，
        /// 或传入的是时间加密串（TimeCrypt）而非 refreshToken</exception>
        public async Task<V3Result<V3LoginState>> CheckLoginAsync(
            string refreshToken,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                throw new ArgumentException("刷新令牌不能为空。", nameof(refreshToken));
            }

            string plainToken = ResolveRefreshToken(refreshToken);

            var query = new Dictionary<string, string?> { ["key"] = plainToken };
            V3Result<string> result = await InvokeV3Async(
                "checkLogin", query, needDecrypt: false, HttpMethod.Get, null, ct).ConfigureAwait(false);

            if (!result.Success)
            {
                Log.Warn($"checkLogin 校验失败：Code={result.Code}，Message={result.Message}，原始响应={TruncateRaw(result.RawData)}");
                return new V3Result<V3LoginState>
                {
                    Success = false,
                    Code = result.Code,
                    Message = string.IsNullOrWhiteSpace(result.Message) ? "登录状态已过期" : result.Message,
                    RawData = result.RawData
                };
            }

            V3LoginState? state;
            try
            {
                state = JsonConvert.DeserializeObject<V3LoginState>(
                    result.Data ?? string.Empty, JsonSettings.V3);
            }
            catch (Exception ex)
            {
                Log.Warn($"解析登录态失败：{ex.Message}");
                return new V3Result<V3LoginState>
                {
                    Success = false,
                    Code = V3ErrorCode.DataFormatError,
                    Message = "登录态格式错误。",
                    RawData = result.RawData
                };
            }

            if (state is null)
            {
                return new V3Result<V3LoginState>
                {
                    Success = false,
                    Code = V3ErrorCode.DataFormatError,
                    Message = "登录态为空。",
                    RawData = result.RawData
                };
            }

            state.IsValid = true;
            return new V3Result<V3LoginState>
            {
                Success = true,
                Code = result.Code,
                Message = result.Message,
                Data = state,
                RawData = result.RawData
            };
        }

        /// <summary>
        /// 解析传入的 refreshToken：能解开就取明文，明文原样返回；
        /// 疑似密文却解不开、或解出的内容是时间戳（TimeCrypt 误用）时直接抛错，
        /// 避免把无效值当作令牌发给服务端后只得到「登录状态已过期」。
        /// </summary>
        /// <param name="refreshToken">调用方传入的令牌（密文或明文）。</param>
        /// <returns>用于请求的明文令牌。</returns>
        /// <exception cref="ArgumentException">疑似密文解密失败，或传入的是时间加密串。</exception>
        private string ResolveRefreshToken(string refreshToken)
        {
            string token = refreshToken.Trim();
            string developerKey = Tools.ExecuteWithDeveloperKey(key => key);

            string decrypted;
            try
            {
                // 用会抛异常的重载：Tools.ServerDecrypt 内部吞异常并返回「程序异常: …」，无法区分成败
                decrypted = Tools.ServerDecryptToJson(token, developerKey);
            }
            catch (Exception ex)
            {
                if (LooksLikeCipherToken(token))
                {
                    throw new ArgumentException(
                        "刷新令牌解密失败：请传入登录接口返回的原始令牌，或已解密的明文令牌。",
                        nameof(refreshToken),
                        ex);
                }

                // 不像密文，按已解密的明文令牌继续
                return token;
            }

            if (string.IsNullOrWhiteSpace(decrypted) || decrypted.Any(char.IsControl))
            {
                return token;
            }

            if (LooksLikeUnixTimestamp(decrypted))
            {
                throw new ArgumentException(
                    "传入的是时间加密串（TimeCrypt，内容为登录时间戳），不是 refreshToken；"
                    + "客户端登录响应不下发 refreshToken，无法用它校验登录态。",
                    nameof(refreshToken));
            }

            return decrypted;
        }

        /// <summary>判断字符串外形是否像 Base64 密文（长度 ≥ 24、字符集合法、长度为 4 的倍数）。</summary>
        private static bool LooksLikeCipherToken(string value)
        {
            if (value.Length < 24 || value.Length % 4 != 0)
            {
                return false;
            }

            foreach (char ch in value)
            {
                if (!char.IsLetterOrDigit(ch)
                    && ch != '+' && ch != '/' && ch != '=' && ch != '-' && ch != '_')
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>判断解密结果是否为 Unix 时间戳（10 位秒或 13 位毫秒）。</summary>
        private static bool LooksLikeUnixTimestamp(string value)
        {
            string text = value.Trim();
            return text.Length is 10 or 13 && text.All(char.IsAsciiDigit);
        }

        /// <summary>日志用的原始响应截断，避免超长报文刷屏。</summary>
        private static string TruncateRaw(string? raw)
            => string.IsNullOrEmpty(raw) ? "(空)" : raw!.Length <= 300 ? raw : raw[..300] + "…";

        #endregion

        #region 用户方法

        /// <summary>
        /// 注册新用户
        /// </summary>
        /// <param name="email">用户邮箱</param>
        /// <param name="password">用户密码</param>
        /// <param name="nickName">用户昵称，可选参数</param>
        /// <param name="avatarUrl">用户头像URL，可选参数</param>
        /// <param name="captcha">验证码，可选参数</param>
        /// <param name="ct">取消令牌</param>
        /// <returns>成功时 <c>Success = true</c>；失败时 <c>Message</c> 保留服务端中文原因（如“该邮箱已被注册”）</returns>
        public async Task<V3Result<bool>> RegisterCustomerAsync(
            string email,
            string password,
            string? nickName = null,
            string? avatarUrl = null,
            string? captcha = null,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                throw new ArgumentException("邮箱不能为空。", nameof(email));
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                throw new ArgumentException("密码不能为空。", nameof(password));
            }

            // POST 不拼查询串，softwareId 必须随请求体下发
            string softwareId = Tools.ExecuteWithSoftwareId(id => id);
            var body = new { softwareId, email, password, avatarUrl, nickName, captcha };
            V3Result<string> result = await InvokeV3Async(
                "customerRegister", null, needDecrypt: false, HttpMethod.Post, body, ct)
                .ConfigureAwait(false);

            return new V3Result<bool>
            {
                Success = result.Success,
                Code = result.Code,
                Message = result.Message,
                Data = result.Success,
                RawData = result.RawData
            };
        }

        /// <summary>
        /// 初始化用户信息
        /// </summary>
        /// <param name="ID">软件ID，可选参数</param>
        /// <param name="key">开发者密钥，可选参数</param>
        /// <param name="email">用户邮箱</param>
        /// <param name="password">用户密码</param>
        /// <returns>返回用户信息对象</returns>
        public async Task<UserInfo> InitializationUserAsync(string email, string password,string? ID = null, string? key = null)
        {
            if (!string.IsNullOrEmpty(ID))
            {
                var secureId = Tools.CreateSecureString(ID);
                Tools.SetSoftwareId(secureId);
            }             
            if (!string.IsNullOrEmpty(key))
            {
                var secureKey = Tools.CreateSecureString(key);
                Tools.SetDeveloperKey(secureKey);
            }
            Constants.EMAIL = email;
            Constants.PASSWORD = password;
           
            Constants.LOCAL_MACHINE_CODE = Tools.GetMachineCodeEx();

            if (IsUserCacheValid()) return GetCachedUserInfo();
            var userInfo = await GetUserInfoAsync();
            if (userInfo.Email != string.Empty) SetCachedUserInfo(userInfo);
            return userInfo ?? new UserInfo();
        }

        /// <summary>
        /// 获取用户信息
        /// </summary>
        /// <returns>返回用户信息对象</returns>
        public async Task<UserInfo> GetUserInfo()
        {
            var userInfo = await InitializationUserAsync(Constants.EMAIL, Constants.PASSWORD);
            return userInfo.Email == string.Empty ? new UserInfo() : userInfo;
        }

        /// <summary>
        /// 获取用户ID
        /// </summary>
        /// <returns>返回用户ID字符串</returns>
        public async Task<string> GetUserId()
        {
            var userInfo = await GetUserInfo();
            return userInfo.CustomerId ?? _worring;
        }

        /// <summary>
        /// 获取用户头像URL
        /// </summary>
        /// <returns>返回头像URL字符串</returns>
        public async Task<string> GetUserAvatar()
        {
            var userInfo = await GetUserInfo();
            return userInfo.AvatarUrl ?? _worring;
        }

        /// <summary>
        /// 获取用户昵称
        /// </summary>
        /// <returns>返回用户昵称字符串</returns>
        public async Task<string> GetUserNickname()
        {
            var userInfo = await GetUserInfo();
            return userInfo.Nickname ?? _worring;
        }

        /// <summary>
        /// 获取用户邮箱
        /// </summary>
        /// <returns>返回用户邮箱字符串</returns>
        public async Task<string> GetUserEmail()
        {
            var userInfo = await GetUserInfo();
            return userInfo.Email ?? _worring;
        }

        /// <summary>
        /// 获取用户余额
        /// </summary>
        /// <returns>返回用户余额数值</returns>
        public async Task<int> GetUserBalance()
        {
            var userInfo = await GetUserInfo();
            return userInfo?.Balance ?? 0;
        }

        /// <summary>
        /// 获取用户许可证状态
        /// </summary>
        /// <returns>如果用户有许可证返回true，否则返回false</returns>
        public async Task<bool> GetUserLicense()
        {
            var userInfo = await GetUserInfo();
            return userInfo.HasLicense;
        }

        /// <summary>
        /// 获取用户登录时间戳
        /// </summary>
        /// <returns>返回时间戳</returns>
        public async Task<string> GetUserTimeCrypt()
        {
            var userInfo = await GetUserInfo();
            return userInfo.TimeCrypt ?? _worring;
        }

        /// <summary>
        /// 卡密充值（给当前登录客户续期）。
        /// </summary>
        /// <param name="authId">卡密编号</param>
        /// <param name="ct">取消令牌</param>
        /// <returns>成功时 <c>Data.Success = true</c>；失败时 <c>Message</c> 为服务端原因</returns>
        /// <exception cref="ArgumentException"><paramref name="authId"/> 为空</exception>
        public async Task<V3Result<V3RechargeResult>> RechargeAsync(string authId, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(authId))
            {
                throw new ArgumentException("卡密编号不能为空。", nameof(authId));
            }

            string customerId = await GetUserId().ConfigureAwait(false);
            var body = new { customerId, authId };
            V3Result<string> result = await InvokeV3Async(
                "customerRecharge", null, needDecrypt: false, HttpMethod.Post, body, ct)
                .ConfigureAwait(false);

            return new V3Result<V3RechargeResult>
            {
                Success = result.Success,
                Code = result.Code,
                Message = result.Message,
                Data = new V3RechargeResult
                {
                    Success = result.Success,
                    Message = result.Message
                },
                RawData = result.RawData
            };
        }

        #endregion

        

        #region 私有方法

        /// <summary>
        /// 异步获取软件信息
        /// </summary>
        /// <returns>返回软件信息对象</returns>
        private async Task<Mysoft> GetSoftwareInfoAsync()
        {
            return await Tools.ExecuteWithBoth(async (softwareId, developerKey) =>
            {
                string jsonResult = await ExecuteApiRequest(async (apiUrl) =>
                {
                    string requestUrl = $"{apiUrl}/v3/obtainSoftware?softwareId={softwareId}&machineCode={Constants.LOCAL_MACHINE_CODE}&isAPI=y";
                    var response = await _httpClient.GetAsync(requestUrl);
                    response.EnsureSuccessStatusCode();
                    return await response.Content.ReadAsStringAsync();
                });
                if (string.IsNullOrEmpty(jsonResult)) return new Mysoft();
                var _JsonData = JsonConvert.DeserializeObject<Json2018K>(jsonResult, JsonSettings.V3);
                if (_JsonData?.user == null) return new Mysoft();
                string JsonData = _JsonData.data != null ? Tools.ServerDecrypt(_JsonData.data, developerKey) : string.Empty;
                if (string.IsNullOrEmpty(JsonData)) return new Mysoft();
                var json2018K = JsonConvert.DeserializeObject<Json2018K>(JsonData, JsonSettings.V3);
                Mysoft soft = ModelMapper.ToMysoft(json2018K);

                // obtainSoftware 的 timeStamp 是服务端当前时间，用于校准本机时钟偏差
                RecordServerTime(soft.timeStamp, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                return soft;
            });
        }

        /// <summary>
        /// 异步获取用户信息
        /// </summary>
        /// <returns>返回用户信息对象</returns>
        private async Task<UserInfo> GetUserInfoAsync()
        {
            long timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var userinfo = await ExecuteApiRequest(async (apiUrl) =>
            {
                string softwareId = Tools.ExecuteWithSoftwareId(id => id);
                var requestData = new
                {
                    softwareId = softwareId,
                    email = Constants.EMAIL,
                    password = Constants.PASSWORD,
                    timeStamp = timestamp
                };
                string json = System.Text.Json.JsonSerializer.Serialize(requestData);
                using var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync(apiUrl + "/v3/customerLogin", content);
                string jsonString = await response.Content.ReadAsStringAsync();
                var _JsonData = JsonConvert.DeserializeObject<JsonUser>(jsonString, JsonSettings.V3);
                if (_JsonData?.Data != null)
                    return Tools.ToJson(_JsonData.Data);
                else
                    return Tools.ToJson(new UserInfo());
            });
            var JsonUserData = JsonConvert.DeserializeObject<UserInfo>(userinfo, JsonSettings.V3);
            return JsonUserData == null ? new UserInfo() : ConvertToUserConfig(JsonUserData);
        }

        /// <summary>
        /// 将UserInfo对象转换为标准用户信息对象
        /// </summary>
        /// <param name="source">源UserInfo对象</param>
        /// <returns>转换后的标准用户信息对象</returns>
        private UserInfo ConvertToUserConfig(UserInfo source)
        {
            if (source == null) return new UserInfo();
            return new UserInfo
            {
                CustomerId = source.CustomerId,
                AvatarUrl = source.AvatarUrl,
                Nickname = source.Nickname,
                Email = source.Email,
                Balance = source.Balance,
                HasLicense = source.HasLicense,
                TimeCrypt = source.TimeCrypt,
                Timestamp = source.Timestamp
            };
        }

        /// <summary>
        /// 检查网络连接是否可用
        /// </summary>
        /// <returns>如果网络可用返回true，否则返回false</returns>
        private static bool IsNetworkAvailable()
        {
            try { return NetworkInterface.GetIsNetworkAvailable(); }
            catch { Log.Error("检查网络连接状态时出现异常"); return false; }
        }

        /// <summary>
        /// API健康状态类
        /// </summary>
        private class ApiHealthStatus
        {
            public bool IsHealthy { get; set; } = true;
            public DateTime LastChecked { get; set; } = DateTime.MinValue;
            public Exception? LastError { get; set; }
            public bool IsChecking { get; set; }
        }

        /// <summary>
        /// 启动后台健康检查任务
        /// </summary>
        private static void StartBackgroundHealthCheck()
        {
            Task.Run(async () =>
            {
                while (true)
                {
                    try
                    {
                        await CheckAllApisHealthAsync();
                        await Task.Delay(TimeSpan.FromSeconds(30));
                    }
                    catch { await Task.Delay(TimeSpan.FromSeconds(60)); }
                }
            });
        }

        /// <summary>
        /// 检查所有API的健康状态
        /// </summary>
        /// <returns>异步任务</returns>
        private static async Task CheckAllApisHealthAsync()
        {
            var tasks = Constants.ApiAddressList.Select(CheckApiHealthAsync).ToArray();
            await Task.WhenAll(tasks);
        }

        /// <summary>
        /// 检查指定API的健康状态
        /// </summary>
        /// <param name="apiUrl">要检查的API地址</param>
        /// <returns>异步任务</returns>
        private static async Task CheckApiHealthAsync(string apiUrl)
        {
            var status = apiHealthStatus[apiUrl];
            if (status.IsChecking) return;
            lock (lockObject)
            {
                if (status.IsChecking) return;
                status.IsChecking = true;
            }
            try
            {
                bool isHealthy = await PerformHealthCheckAsync(apiUrl);
                lock (lockObject)
                {
                    status.IsHealthy = isHealthy;
                    status.LastChecked = DateTime.Now;
                    status.LastError = isHealthy ? null : new Exception("健康检测失败");
                    status.IsChecking = false;
                }
            }
            catch (Exception ex)
            {
                lock (lockObject)
                {
                    status.IsHealthy = false;
                    status.LastChecked = DateTime.Now;
                    status.LastError = ex;
                    status.IsChecking = false;
                }
            }
        }

        /// <summary>
        /// 执行API健康检查
        /// </summary>
        /// <param name="apiUrl">要检查的API地址</param>
        /// <returns>如果API健康返回true，否则返回false</returns>
        private static async Task<bool> PerformHealthCheckAsync(string apiUrl)
        {
            // 服务端只提供 /v3/ 根路径探针，返回 {"code":0,"success":true,...}
            string checkUrl = $"{apiUrl}/v3/";
            try
            {
                using var cts = new CancellationTokenSource(healthCheckTimeout);
                using var response = await healthCheckClient.GetAsync(checkUrl, cts.Token).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                {
                    Log.Warn($"API健康检查失败：{checkUrl} 返回 HTTP {(int)response.StatusCode}");
                    return false;
                }

                string body = await response.Content.ReadAsStringAsync(cts.Token).ConfigureAwait(false);
                bool ok = body.Contains("\"success\":true", StringComparison.OrdinalIgnoreCase);
                if (!ok)
                {
                    Log.Warn($"API健康检查失败：{checkUrl} 响应缺少 success:true（可能命中了错误页面）");
                }

                return ok;
            }
            catch (Exception ex) when (ex is TaskCanceledException || ex is OperationCanceledException)
            {
                throw new Exception($"API健康检查超时: {checkUrl}", ex);
            }
            catch (HttpRequestException ex)
            {
                throw new Exception($"API健康检测网络请求异常: {checkUrl}", ex);
            }
        }

        /// <summary>
        /// 获取最佳可用的API地址
        /// </summary>
        /// <returns>返回可用的API地址</returns>
        private static string GetBestAvailableApiUrl()
        {
            if (Constants.DEVELOPMENT_MODE)
            {
                return Constants.CurrentApiUrl; 

            }
            lock (lockObject)
            {
                if (!IsNetworkAvailable()) return DefaultApiUrl;
                if (IsApiHealthy(OpenApiUrl)) return OpenApiUrl;
                for (int i = 0; i < Constants.ApiAddressList.Length; i++)
                {
                    var index = (currentApiIndex + i + 1) % Constants.ApiAddressList.Length;
                    var apiUrl = Constants.ApiAddressList[index];
                    if (IsApiHealthy(apiUrl))
                    {
                        currentApiIndex = index;
                        OpenApiUrl = apiUrl;
                        return apiUrl;
                    }
                }
                OpenApiUrl = ErrorApiUrl;
                return OpenApiUrl;
            }
        }

        /// <summary>
        /// 检查API是否健康
        /// </summary>
        /// <param name="apiUrl">要检查的API地址</param>
        /// <returns>如果API健康返回true，否则返回false</returns>
        private static bool IsApiHealthy(string apiUrl)
        {
            if (apiUrl == DefaultApiUrl) return true;
            var status = apiHealthStatus[apiUrl];
            if (DateTime.Now - status.LastChecked < healthCacheDuration)
                return status.IsHealthy;
            _ = Task.Run(() => CheckApiHealthAsync(apiUrl));
            return status.IsHealthy;
        }

        /// <summary>
        /// 标记API为不健康状态
        /// </summary>
        /// <param name="apiUrl">API地址</param>
        /// <param name="error">错误信息</param>
        private static void MarkApiAsUnhealthy(string apiUrl, Exception error)
        {
            if (apiUrl == DefaultApiUrl) return;
            lock (lockObject)
            {
                var status = apiHealthStatus[apiUrl];
                status.IsHealthy = false;
                status.LastError = error;
                status.LastChecked = DateTime.Now;
            }
            _ = Task.Run(() => CheckApiHealthAsync(apiUrl));
        }

        /// <summary>
        /// 执行API请求
        /// </summary>
        /// <param name="requestFunc">请求函数</param>
        /// <returns>返回API响应内容</returns>
        private static async Task<string> ExecuteApiRequest(Func<string, Task<string>> requestFunc)
        {
            string bestApiUrl = GetBestAvailableApiUrl();
            if (bestApiUrl == ErrorApiUrl) return string.Empty;
            try
            {
                var result = await requestFunc(bestApiUrl);
                return result ?? string.Empty;
            }
            catch (HttpRequestException ex) when (IsNetworkAvailable())
            {
                string errorMsg = $"【开发模式】API 请求失败 - 地址: {bestApiUrl}, 错误: {ex.Message}";
                Log.Error(errorMsg);
                
                if (Constants.DEVELOPMENT_MODE)
                {
                    Console.WriteLine(errorMsg);
                    throw new Exceptions.ApiRequestException(errorMsg, ex, bestApiUrl, true);
                }
                
                MarkApiAsUnhealthy(bestApiUrl, ex);
                bestApiUrl = GetBestAvailableApiUrl();
                if (bestApiUrl != OpenApiUrl)
                {
                    try
                    {
                        var retryResult = await requestFunc(bestApiUrl);
                        return retryResult ?? string.Empty;
                    }
                    catch (Exception retryEx)
                    {
                        string retryErrorMsg = $"【开发模式】API 重试失败 - 地址: {bestApiUrl}, 错误: {retryEx.Message}";
                        Log.Error(retryErrorMsg);
                        
                        if (Constants.DEVELOPMENT_MODE)
                        {
                            Console.WriteLine(retryErrorMsg);
                            throw new Exceptions.ApiRequestException(retryErrorMsg, retryEx, bestApiUrl, true);
                        }
                        MarkApiAsUnhealthy(bestApiUrl, retryEx);
                    }
                }
                return string.Empty;
            }
            catch (Exception ex)
            {
                string errorMsg = $"【开发模式】API 请求发生未知错误 - 地址: {bestApiUrl}, 错误: {ex.Message}";
                Log.Error(errorMsg);
                
                if (Constants.DEVELOPMENT_MODE)
                {
                    Console.WriteLine(errorMsg);
                    throw new Exceptions.ApiRequestException(errorMsg, ex, bestApiUrl, true);
                }
                return string.Empty;
            }
        }

        #endregion

        #region IDisposable 实现

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            // 取消在途请求，避免释放后仍有回调写日志
            try
            {
                _disposeCts.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // 已释放，忽略
            }
            finally
            {
                _disposeCts.Dispose();
            }

            // 静态 HttpClient 不在此释放：多个实例共享，应在应用程序关闭时统一释放
        }

        #endregion
    }
}