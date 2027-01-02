/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.Models
 * 文件名：V3Models
 * 描述：/v3 接口结果模型、业务错误码与文案（与服务端 v3.js 对齐）
 *----------------------------------------------------------------*/

using Newtonsoft.Json;

namespace HaiTang.Library.Api2018k.Models
{
    /// <summary>
    /// <c>/v3</c> 接口统一结果。
    /// <para>业务失败（服务端返回 <c>success:false</c>）不抛异常，通过 <see cref="Success"/>、
    /// <see cref="Code"/>、<see cref="Message"/> 返回；只有网络、超时、解密失败才由 SDK 内部转换成失败结果。</para>
    /// </summary>
    /// <typeparam name="T">业务数据类型</typeparam>
    public sealed class V3Result<T>
    {
        /// <summary>服务端是否返回成功。</summary>
        [JsonProperty("success")]
        public bool Success { get; init; }

        /// <summary>
        /// 业务状态码：0 表示成功；1001~1016 为服务端业务错误码（见 <see cref="V3ErrorCode"/>）；
        /// -1 表示 SDK 侧失败（网络、超时、解密失败）。
        /// </summary>
        [JsonProperty("code")]
        public int Code { get; init; }

        /// <summary>提示信息（业务失败时为服务端中文原因）。</summary>
        [JsonProperty("message")]
        public string Message { get; init; } = string.Empty;

        /// <summary>业务数据，失败时为默认值或 null。</summary>
        [JsonProperty("data")]
        public T? Data { get; init; }

        /// <summary>服务端原始响应文本，便于排查（可能为空）。</summary>
        [JsonIgnore]
        public string RawData { get; init; } = string.Empty;

        /// <summary>
        /// 构造成功结果。
        /// </summary>
        /// <param name="data">业务数据</param>
        /// <param name="message">提示信息，默认“请求成功”</param>
        /// <param name="code">业务状态码，默认 0</param>
        public static V3Result<T> Ok(T data, string message = "请求成功", int code = 0) => new()
        {
            Success = true,
            Code = code,
            Message = message,
            Data = data
        };

        /// <summary>
        /// 构造失败结果。
        /// </summary>
        /// <param name="code">业务状态码（1001~1016 或 -1）</param>
        /// <param name="message">失败原因；传 null 时按 <paramref name="code"/> 取内置文案</param>
        public static V3Result<T> Fail(int code, string? message = null) => new()
        {
            Success = false,
            Code = code,
            Message = message ?? V3ErrorCode.GetDescription(code),
            Data = default
        };
    }

    /// <summary>
    /// 卡密详情（<c>/v3/getAuthInfo</c> 解密后的明文）。
    /// </summary>
    public sealed class V3AuthCardInfo
    {
        /// <summary>卡密编号。</summary>
        [JsonProperty("authId")]
        public string AuthId { get; set; } = string.Empty;

        /// <summary>所属实例 ID。</summary>
        [JsonProperty("softwareId")]
        public string SoftwareId { get; set; } = string.Empty;

        /// <summary>绑定的机器码；未绑定时为空字符串。</summary>
        [JsonProperty("machineCode")]
        public string MachineCode { get; set; } = string.Empty;

        /// <summary>是否已激活（已绑定机器码）。</summary>
        [JsonProperty("status")]
        public bool IsActivated { get; set; }

        /// <summary>是否为不限时卡（天/时/分为 0）。</summary>
        [JsonProperty("isPermanent")]
        public bool IsPermanent { get; set; }

        /// <summary>有效天数。</summary>
        [JsonProperty("numberOfDays")]
        public int Day { get; set; }

        /// <summary>有效小时数。</summary>
        [JsonProperty("numberOfHours")]
        public int Hour { get; set; }

        /// <summary>有效分钟数。</summary>
        [JsonProperty("numberOfMinutes")]
        public int Minute { get; set; }

        /// <summary>创建时间文本（服务端格式 <c>yyyy-MM-dd HH:mm:ss</c>）。</summary>
        [JsonProperty("createTime")]
        public string CreateTime { get; set; } = string.Empty;

        /// <summary>到期时间戳（毫秒）；永久卡或未激活卡为 null。</summary>
        [JsonProperty("endTime")]
        public long? ExpireAt { get; set; }

        /// <summary>服务端当前时间戳（毫秒）。</summary>
        [JsonProperty("timeStamp")]
        public long ServerTime { get; set; }
    }

    /// <summary>
    /// 登录态校验结果（<c>/v3/checkLogin</c>）。
    /// </summary>
    public sealed class V3LoginState
    {
        /// <summary>实例 ID。</summary>
        [JsonProperty("softwareId")]
        public string SoftwareId { get; set; } = string.Empty;

        /// <summary>客户邮箱。</summary>
        [JsonProperty("email")]
        public string Email { get; set; } = string.Empty;

        /// <summary>签发该登录态时使用的加密格式是否为 API 模式。</summary>
        [JsonProperty("isAPI")]
        public bool IsApi { get; set; }

        /// <summary>登录态是否仍然有效。</summary>
        [JsonProperty("isValid")]
        public bool IsValid { get; set; }
    }

    /// <summary>
    /// 创建卡密结果（<c>/v3/createNetworkAuthentication</c>）。
    /// </summary>
    public sealed class V3CreateAuthResult
    {
        /// <summary>新生成的卡密编号。</summary>
        [JsonProperty("authId")]
        public string AuthId { get; set; } = string.Empty;
    }

    /// <summary>
    /// 卡密充值结果（<c>/v3/customerRecharge</c>）。
    /// </summary>
    public sealed class V3RechargeResult
    {
        /// <summary>服务端是否处理成功。</summary>
        [JsonProperty("success")]
        public bool Success { get; set; }

        /// <summary>服务端提示信息。</summary>
        [JsonProperty("message")]
        public string Message { get; set; } = string.Empty;
    }

    /// <summary>
    /// <c>/v3</c> 业务错误码常量与文案（与服务端 <c>v3.js</c> 的 <c>businessErrorCodes</c> 逐条一致）。
    /// </summary>
    /// <remarks>服务端在业务失败时返回 <c>{ success: false, code: 10xx, message: 文本 }</c>，
    /// 文案可能随版本微调，对外判断请以 <see cref="GetDescription"/> 之外的 <c>Code</c> 为准。</remarks>
    public static class V3ErrorCode
    {
        /// <summary>softwareId 为空（1001）。</summary>
        public const int SoftwareIdEmpty = 1001;

        /// <summary>softwareId 不存在（1002）。</summary>
        public const int SoftwareIdNotFound = 1002;

        /// <summary>权限不足（1003）。</summary>
        public const int PermissionDenied = 1003;

        /// <summary>数据格式错误（1004）。</summary>
        public const int DataFormatError = 1004;

        /// <summary>业务流程错误（1005）。</summary>
        public const int BusinessFlowError = 1005;

        /// <summary>机器码不能为空（1006）。</summary>
        public const int MachineCodeRequired = 1006;

        /// <summary>创建卡密：卡密信息不能为空（1007）。</summary>
        public const int AuthInfoRequired = 1007;

        /// <summary>创建卡密异常：不是一个正确的 JSON（1008）。</summary>
        public const int CreateAuthInvalidJson = 1008;

        /// <summary>解绑异常：卡密不存在（1009）。</summary>
        public const int UnbindAuthNotFound = 1009;

        /// <summary>解绑异常：机器编号不能为空（1010）。</summary>
        public const int UnbindMachineCodeRequired = 1010;

        /// <summary>卡密编号不存在（1011）。</summary>
        public const int AuthIdNotFound = 1011;

        /// <summary>机器编号不能为空（1012）。</summary>
        public const int MachineCodeMissing = 1012;

        /// <summary>失败，卡密已经使用过了（1013）。</summary>
        public const int AuthAlreadyUsed = 1013;

        /// <summary>卡密异常（1014）。</summary>
        public const int AuthAbnormal = 1014;

        /// <summary>卡密异常（与 1014 文案相同，服务端按上下文区分）（1015）。</summary>
        public const int AuthAbnormalInReplaceBind = 1015;

        /// <summary>创建失败：请求数据已经过期（1016）。</summary>
        public const int RequestExpired = 1016;

        /// <summary>
        /// 获取业务错误码对应的中文文案（与服务端 <c>businessErrorCodes</c> 完全一致）。
        /// </summary>
        /// <param name="code">业务错误码；0 返回“请求成功”，未知码返回“未知错误（码）”</param>
        public static string GetDescription(int code)
        {
            return code switch
            {
                SoftwareIdEmpty => "softwareId 为空",
                SoftwareIdNotFound => "softwareId 不存在",
                PermissionDenied => "权限不足",
                DataFormatError => "数据格式错误",
                BusinessFlowError => "业务流程错误",
                MachineCodeRequired => "机器码不能为空",
                AuthInfoRequired => "创建卡密:卡密信息不能为空",
                CreateAuthInvalidJson => "创建卡密异常:不是一个正确的JSON",
                UnbindAuthNotFound => "解绑异常:卡密不存在",
                UnbindMachineCodeRequired => "解绑异常:机器编号不能为空",
                AuthIdNotFound => "卡密编号不存在",
                MachineCodeMissing => "机器编号不能为空",
                AuthAlreadyUsed => "失败,卡密已经使用过了",
                AuthAbnormal => "卡密异常",
                AuthAbnormalInReplaceBind => "卡密异常",
                RequestExpired => "创建失败:请求数据已经过期",
                0 => "请求成功",
                _ => $"未知错误（{code}）"
            };
        }
    }
}
