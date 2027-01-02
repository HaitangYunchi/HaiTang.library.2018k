/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.SDK
 * 文件名：AccountModels
 * 描述：子账户 / 云变量 / 黑白名单 / 客户 / 统计 / 消息 / 配置模型
 *----------------------------------------------------------------*/

using Newtonsoft.Json;

namespace HaiTang.Library.Api2018k.SDK
{
    /// <summary>
    /// 子账户（代理）信息（对应服务端 AGENT 集合，已去除密码字段）。
    /// </summary>
    public sealed class SubUserInfo
    {
        /// <summary>子账户名。</summary>
        [JsonProperty("user")]
        public string User { get; set; } = string.Empty;

        /// <summary>昵称。</summary>
        [JsonProperty("nick")]
        public string? Nick { get; set; }

        /// <summary>邮箱。</summary>
        [JsonProperty("email")]
        public string? Email { get; set; }

        /// <summary>创建时间。</summary>
        [JsonProperty("time")]
        public string? Time { get; set; }

        /// <summary>最后登录时间。</summary>
        [JsonProperty("lastLogin")]
        public string? LastLogin { get; set; }

        /// <summary>父账户名。</summary>
        [JsonProperty("parentId")]
        public string? ParentId { get; set; }

        /// <summary>可管理的软件 ID 列表（<c>"*"</c> 表示全部）。</summary>
        [JsonProperty("softwareIds")]
        public List<string> SoftwareIds { get; set; } = new();

        /// <summary>权限类型列表（<c>"*"</c> 表示全部）。</summary>
        [JsonProperty("permissionTypes")]
        public List<string> PermissionTypes { get; set; } = new();

        /// <summary>创建时间（ISO 文本）。</summary>
        [JsonProperty("createdAt")]
        public string? CreatedAt { get; set; }

        /// <summary>更新时间（ISO 文本）。</summary>
        [JsonProperty("updatedAt")]
        public string? UpdatedAt { get; set; }

        /// <summary>是否在线（仅 <c>subUserList</c> 返回）。</summary>
        [JsonProperty("isOnline")]
        public bool IsOnline { get; set; }
    }

    /// <summary>
    /// 创建 / 更新子账户的参数。
    /// </summary>
    public sealed class SubUserSaveRequest
    {
        /// <summary>子账户名，必填，至少 4 个字符且不能含中文。</summary>
        public string User { get; init; } = string.Empty;

        /// <summary>密码。创建时必填（至少 6 位），更新时留空表示不修改。</summary>
        public string? Password { get; init; }

        /// <summary>邮箱。</summary>
        public string? Email { get; init; }

        /// <summary>昵称。</summary>
        public string? Nick { get; init; }

        /// <summary>可管理的软件 ID 列表，<c>["*"]</c> 表示全部。</summary>
        public List<string>? SoftwareIds { get; init; }

        /// <summary>权限类型列表，<c>["*"]</c> 表示全部。</summary>
        public List<string>? PermissionTypes { get; init; }
    }

    /// <summary>
    /// 云变量项。
    /// </summary>
    public sealed class CloudVariable
    {
        /// <summary>变量名。</summary>
        [JsonProperty("key")]
        public string Key { get; set; } = string.Empty;

        /// <summary>变量值。</summary>
        [JsonProperty("value")]
        public string Value { get; set; } = string.Empty;

        /// <summary>是否启用（服务端字段 <c>status</c> 取值为 <c>"y"/"n"</c>，此处已归一为布尔）。</summary>
        [JsonProperty("status")]
        public bool Enabled { get; set; } = true;

        /// <summary>归属软件 ID，空字符串表示全局变量。</summary>
        [JsonProperty("softwareId")]
        public string SoftwareId { get; set; } = string.Empty;
    }

    /// <summary>
    /// 黑白名单类型。
    /// </summary>
    public enum BlackWhiteType
    {
        /// <summary>白名单。</summary>
        White = 0,

        /// <summary>黑名单。</summary>
        Black = 1
    }

    /// <summary>
    /// 黑白名单项。
    /// </summary>
    public sealed class BlackWhiteItem
    {
        /// <summary>类型：白名单 / 黑名单（服务端以 <c>"white"/"black"</c> 字符串存储）。</summary>
        [JsonProperty("type")]
        public BlackWhiteType Type { get; set; } = BlackWhiteType.White;

        /// <summary>值（通常是机器码或账号）。</summary>
        [JsonProperty("value")]
        public string Value { get; set; } = string.Empty;

        /// <summary>备注。</summary>
        [JsonProperty("remark")]
        public string? Remark { get; set; }

        /// <summary>归属软件 ID，空字符串表示全部软件。</summary>
        [JsonProperty("softwareId")]
        public string SoftwareId { get; set; } = string.Empty;
    }

    /// <summary>
    /// 终端客户信息（对应服务端 CUST 集合，已去除密码与归属字段）。
    /// </summary>
    public sealed class CustomerInfo
    {
        /// <summary>客户 ID。</summary>
        [JsonProperty("customerId")]
        public string CustomerId { get; set; } = string.Empty;

        /// <summary>头像地址。</summary>
        [JsonProperty("avatarUrl")]
        public string? AvatarUrl { get; set; }

        /// <summary>昵称。</summary>
        [JsonProperty("nickName")]
        public string? NickName { get; set; }

        /// <summary>注册时所属软件 ID。</summary>
        [JsonProperty("softwareId")]
        public string? SoftwareId { get; set; }

        /// <summary>邮箱。</summary>
        [JsonProperty("email")]
        public string Email { get; set; } = string.Empty;

        /// <summary>注册时间。</summary>
        [JsonProperty("createTime")]
        public string? CreateTime { get; set; }

        /// <summary>各软件的授权到期时间，值为 <c>license</c> 表示永久。</summary>
        [JsonProperty("keys")]
        public Dictionary<string, string>? Keys { get; set; }
    }

    /// <summary>
    /// 数据总览（<c>/adm/dataCount</c> 的 data）。
    /// </summary>
    public sealed class DataCountResult
    {
        /// <summary>近 10 天访问趋势。</summary>
        [JsonProperty("countDaily")]
        public List<DailyVisit> CountDaily { get; set; } = new();

        /// <summary>各软件按小时的访问分布。</summary>
        [JsonProperty("visitList")]
        public List<VisitStatistic> VisitList { get; set; } = new();

        /// <summary>卡密激活总数。</summary>
        [JsonProperty("activationCount")]
        public int ActivationCount { get; set; }

        /// <summary>本月访问总量。</summary>
        [JsonProperty("monthCount")]
        public double MonthCount { get; set; }
    }

    /// <summary>
    /// 单日访问量。
    /// </summary>
    public sealed class DailyVisit
    {
        /// <summary>日期（<c>yyyy-MM-dd</c>）。</summary>
        [JsonProperty("date")]
        public string Date { get; set; } = string.Empty;

        /// <summary>当日访问次数。</summary>
        [JsonProperty("visit")]
        public int Visit { get; set; }
    }

    /// <summary>
    /// 操作日志（<c>/adm/message/event</c> 的元素）。
    /// </summary>
    public sealed class EventLogItem
    {
        /// <summary>所属账号。</summary>
        [JsonProperty("user")]
        public string? User { get; set; }

        /// <summary>类型（<c>system</c> / <c>api</c> / <c>chat</c>）。</summary>
        [JsonProperty("type")]
        public string? Type { get; set; }

        /// <summary>图标样式名。</summary>
        [JsonProperty("icon")]
        public string? Icon { get; set; }

        /// <summary>日志内容。</summary>
        [JsonProperty("message")]
        public string? Message { get; set; }

        /// <summary>时间（<c>yyyy-MM-dd HH:mm:ss</c>）。</summary>
        [JsonProperty("time")]
        public string? Time { get; set; }
    }

    /// <summary>
    /// 留言板消息（<c>/adm/message/list</c> 的元素）。
    /// </summary>
    public sealed class ChatMessageItem
    {
        /// <summary>发送者账号。</summary>
        [JsonProperty("user")]
        public string? User { get; set; }

        /// <summary>消息类型。</summary>
        [JsonProperty("type")]
        public string? Type { get; set; }

        /// <summary>发送者昵称。</summary>
        [JsonProperty("nickName")]
        public string? NickName { get; set; }

        /// <summary>发送者头像。</summary>
        [JsonProperty("avatarUrl")]
        public string? AvatarUrl { get; set; }

        /// <summary>消息内容。</summary>
        [JsonProperty("message")]
        public string? Message { get; set; }

        /// <summary>发送时间。</summary>
        [JsonProperty("time")]
        public string? Time { get; set; }
    }

    /// <summary>
    /// GitCode 绑定配置（<c>/adm/user-config</c> 的 data）。
    /// </summary>
    public sealed class UserConfigInfo
    {
        /// <summary>所属账号。</summary>
        [JsonProperty("user")]
        public string? User { get; set; }

        /// <summary>仓库所有者名。</summary>
        [JsonProperty("gitcodeName")]
        public string? GitcodeName { get; set; }

        /// <summary>仓库名。</summary>
        [JsonProperty("gitcodeRepo")]
        public string? GitcodeRepo { get; set; }

        /// <summary>仓库地址。</summary>
        [JsonProperty("gitcodeProjectUrl")]
        public string? GitcodeProjectUrl { get; set; }

        /// <summary>GitCode 访问令牌（敏感）。</summary>
        [JsonProperty("gitcodeToken")]
        public string? GitcodeToken { get; set; }
    }

    /// <summary>
    /// 子账户分页结果（服务端额外返回在线人数）。
    /// </summary>
    public sealed class SubUserPageResult
    {
        /// <summary>当前页子账户列表。</summary>
        public IReadOnlyList<SubUserInfo> List { get; init; } = Array.Empty<SubUserInfo>();

        /// <summary>子账户总数。</summary>
        public int Count { get; init; }

        /// <summary>当前页码（从 1 开始）。</summary>
        public int PageNum { get; init; }

        /// <summary>每页条数。</summary>
        public int Limit { get; init; }

        /// <summary>总页数。</summary>
        public int TotalPages => Limit <= 0 ? 0 : (int)Math.Ceiling(Count / (double)Limit);

        /// <summary>当前在线子账户数量。</summary>
        public int OnlineCount { get; init; }
    }

    /// <summary>
    /// 操作日志查询条件（<c>/adm/message/event</c>）。
    /// </summary>
    public sealed class EventLogQuery
    {
        /// <summary>页码，从 1 开始。</summary>
        public int PageNum { get; init; } = 1;

        /// <summary>每页条数，1~200（与服务端上限一致）。</summary>
        public int Limit { get; init; } = 20;

        /// <summary>日志类型：<c>system</c> / <c>api</c> / <c>chat</c>，null 表示全部。</summary>
        public string? Type { get; init; }

        /// <summary>内容关键字（不区分大小写模糊匹配）。</summary>
        public string? Keyword { get; init; }

        /// <summary>
        /// 时间范围，必须是 2 个元素（<c>["2026-01-01 00:00:00", "2026-12-31 23:59:59"]</c>），null 表示不限。
        /// </summary>
        public string[]? TimeRange { get; init; }
    }

    /// <summary>
    /// 待重置密码的账号信息（<c>/adm/rePasswordInfo</c> 响应）。
    /// </summary>
    public sealed class PasswordResetInfo
    {
        /// <summary>账号名。</summary>
        [JsonProperty("user")]
        public string? User { get; set; }

        /// <summary>登录名（当前与服务端账号名一致）。</summary>
        [JsonProperty("loginName")]
        public string? LoginName { get; set; }

        /// <summary>注册邮箱（服务端已打码，如 <c>ab***@qq.com</c>）。</summary>
        [JsonProperty("email")]
        public string? Email { get; set; }
    }

    /// <summary>
    /// openId 重置结果（<c>/adm/resetOpenId</c> 响应）。
    /// </summary>
    public sealed class ResetOpenIdResult
    {
        /// <summary>新生成的 openId（32 位大写十六进制），同时是实例报文的 AES 加密密钥。</summary>
        [JsonProperty("openId")]
        public string OpenId { get; set; } = string.Empty;
    }
}
