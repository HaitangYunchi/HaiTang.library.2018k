/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.SDK
 * 文件名：SessionModels
 * 描述：会话相关模型（登录结果 / 当前用户 / 权限 / 本地持久化会话）
 *----------------------------------------------------------------*/

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HaiTang.Library.Api2018k.SDK
{
    /// <summary>
    /// 登录结果（<c>/adm/login</c>、<c>/adm/fingerLogin</c> 的 data）。
    /// </summary>
    public sealed class AdminLoginResult
    {
        /// <summary>
        /// 访问令牌，后续请求需放入 <c>token</c> 请求头（SDK 内部自动处理）。
        /// </summary>
        [JsonProperty("token")]
        public string Token { get; set; } = string.Empty;

        /// <summary>
        /// 登录账号名（主账户或子账户）。
        /// </summary>
        [JsonProperty("user")]
        public string User { get; set; } = string.Empty;

        /// <summary>
        /// 登录名（服务端下发的原始登录账号，与 <see cref="User"/> 通常一致）。
        /// </summary>
        [JsonProperty("loginName")]
        public string? LoginName { get; set; }

        /// <summary>
        /// 是否子账户登录。
        /// </summary>
        [JsonProperty("isSubUser")]
        public bool IsSubUser { get; set; }

        /// <summary>
        /// 是否为代理（子账户）。
        /// </summary>
        [JsonProperty("isAgent")]
        public bool IsAgent { get; set; }

        /// <summary>
        /// 子账户的父账户名，主账户为 null。
        /// </summary>
        [JsonProperty("parentId")]
        public string? ParentId { get; set; }

        /// <summary>
        /// 主账户的权限集合（键值对），子账户该字段为 null。
        /// </summary>
        [JsonProperty("permissions")]
        public Dictionary<string, object>? Permissions { get; set; }

        /// <summary>
        /// 子账户可管理的软件 ID 列表（<c>"*"</c> 表示全部），主账户为 null。
        /// </summary>
        [JsonProperty("softwareIds")]
        public List<string>? SoftwareIds { get; set; }

        /// <summary>
        /// 子账户的权限类型列表（<c>"*"</c> 表示全部），主账户为 null。
        /// </summary>
        [JsonProperty("permissionTypes")]
        public List<string>? PermissionTypes { get; set; }

        /// <summary>
        /// 子账户可管理的软件 ID 列表。
        /// </summary>
        /// <remarks>
        /// 新版服务端在顶层返回该字段；老版本服务端只把它放在
        /// <see cref="Permissions"/> 嵌套对象里，此处做兼容回退。
        /// </remarks>
        internal IReadOnlyList<string> ResolveSoftwareIds()
        {
            return SoftwareIds ?? ReadNestedList("softwareIds");
        }

        /// <summary>
        /// 子账户的权限类型列表。
        /// </summary>
        /// <remarks>取值顺序同 <see cref="ResolveSoftwareIds"/>：顶层优先，嵌套回退。</remarks>
        internal IReadOnlyList<string> ResolvePermissionTypes()
        {
            return PermissionTypes ?? ReadNestedList("permissionTypes");
        }

        /// <summary>
        /// 从嵌套的 <c>permissions</c> 对象中读取字符串数组。
        /// </summary>
        private IReadOnlyList<string> ReadNestedList(string key)
        {
            if (Permissions == null || !Permissions.TryGetValue(key, out object? raw) || raw == null)
            {
                return Array.Empty<string>();
            }

            if (raw is JArray array)
            {
                return array.Values<string>()
                    .Where(item => !string.IsNullOrEmpty(item))
                    .Select(item => item!)
                    .ToArray();
            }

            if (raw is IEnumerable<object> items)
            {
                return items.Select(item => item?.ToString())
                    .Where(item => !string.IsNullOrEmpty(item))
                    .Select(item => item!)
                    .ToArray();
            }

            return Array.Empty<string>();
        }
    }

    /// <summary>
    /// 当前登录账号信息（<c>/adm/user</c> 的 data，已去除密码字段）。
    /// </summary>
    /// <remarks>
    /// <see cref="OpenId"/> 与 <see cref="AccountToken"/> 属于服务端加密密钥材料，
    /// 仅在有加密需求时使用，请勿写入日志或明文存储。
    /// </remarks>
    public sealed class AdminUserInfo
    {
        /// <summary>账号名。</summary>
        [JsonProperty("user")]
        public string User { get; set; } = string.Empty;

        /// <summary>昵称。</summary>
        [JsonProperty("nick")]
        public string? Nick { get; set; }

        /// <summary>邮箱。</summary>
        [JsonProperty("email")]
        public string? Email { get; set; }

        /// <summary>QQ。</summary>
        [JsonProperty("qq")]
        public string? Qq { get; set; }

        /// <summary>注册时间（<c>yyyy-MM-dd HH:mm:ss</c>）。</summary>
        [JsonProperty("time")]
        public string? Time { get; set; }

        /// <summary>最后一次登录时间（<c>yyyy-MM-dd HH:mm:ss</c>）。</summary>
        [JsonProperty("lastLogin")]
        public string? LastLogin { get; set; }

        /// <summary>头像地址。</summary>
        [JsonProperty("avatarUrl")]
        public string? AvatarUrl { get; set; }

        /// <summary>加密用 openId（敏感）。</summary>
        [JsonProperty("openId")]
        public string? OpenId { get; set; }

        /// <summary>账号令牌（敏感）。</summary>
        [JsonProperty("accountToken")]
        public string? AccountToken { get; set; }

        /// <summary>权限集合。</summary>
        [JsonProperty("permissions")]
        public Dictionary<string, object>? Permissions { get; set; }

        /// <summary>是否已绑定 GitCode。</summary>
        [JsonProperty("is_gitcode")]
        public bool? IsGitcode { get; set; }

        /// <summary>GitCode 访问令牌（敏感）。</summary>
        [JsonProperty("gitcodeToken")]
        public string? GitcodeToken { get; set; }

        /// <summary>GitCode 仓库地址。</summary>
        [JsonProperty("gitcodeProjectUrl")]
        public string? GitcodeProjectUrl { get; set; }
    }

    /// <summary>
    /// 当前账号权限（<c>/adm/getMyPermissions</c> 的 data）。
    /// </summary>
    public sealed class MyPermissions
    {
        /// <summary>是否主账户。</summary>
        [JsonProperty("isMainUser")]
        public bool IsMainUser { get; set; }

        /// <summary>是否子账户。</summary>
        [JsonProperty("isSubUser")]
        public bool IsSubUser { get; set; }

        /// <summary>是否代理。</summary>
        [JsonProperty("isAgent")]
        public bool IsAgent { get; set; }

        /// <summary>父账户名（主账户为 null）。</summary>
        [JsonProperty("parentId")]
        public string? ParentId { get; set; }

        /// <summary>可管理的软件 ID 列表（主账户为 <c>["*"]</c>）。</summary>
        [JsonProperty("softwareIds")]
        public List<string> SoftwareIds { get; set; } = new();

        /// <summary>权限类型列表（主账户为 <c>["*"]</c>）。</summary>
        [JsonProperty("permissionTypes")]
        public List<string> PermissionTypes { get; set; } = new();

        /// <summary>
        /// 是否已分配任意实例（主账户恒为 true）。
        /// <para>服务端已取消「查看」权限点，<c>softwareIds</c> 非空即可查看实例/卡密/云变量等列表。</para>
        /// </summary>
        [JsonProperty("hasAnySoftware")]
        public bool HasAnySoftware { get; set; }
    }

    /// <summary>
    /// 账号权限详情（<c>/adm/getUserPermissions</c> 的 data）。
    /// </summary>
    public sealed class UserPermissions
    {
        /// <summary>账号名。</summary>
        [JsonProperty("user")]
        public string User { get; set; } = string.Empty;

        /// <summary>昵称。</summary>
        [JsonProperty("nick")]
        public string? Nick { get; set; }

        /// <summary>父账户名。</summary>
        [JsonProperty("parentId")]
        public string? ParentId { get; set; }

        /// <summary>是否子账户。</summary>
        [JsonProperty("isAgent")]
        public bool IsAgent { get; set; }

        /// <summary>可管理的软件 ID 列表。</summary>
        [JsonProperty("softwareIds")]
        public List<string>? SoftwareIds { get; set; }

        /// <summary>权限类型列表。</summary>
        [JsonProperty("permissionTypes")]
        public List<string>? PermissionTypes { get; set; }

        /// <summary>主账户的权限集合。</summary>
        [JsonProperty("permissions")]
        public Dictionary<string, object>? Permissions { get; set; }
    }

    /// <summary>
    /// 账号权限快照（本地缓存，用于免网络判断）。
    /// <para>由登录响应、会话恢复或权限查询接口生成，创建后不可变。</para>
    /// </summary>
    public sealed class AdminPermissions
    {
        /// <summary>账号名。</summary>
        public string User { get; init; } = string.Empty;

        /// <summary>是否子账户。</summary>
        public bool IsSubUser { get; init; }

        /// <summary>父账户名，主账户为 null。</summary>
        public string? ParentId { get; init; }

        /// <summary>可管理的软件 ID 列表；为空表示不受限（主账户）。</summary>
        public IReadOnlyList<string> SoftwareIds { get; init; } = Array.Empty<string>();

        /// <summary>权限类型列表；为空表示不受限（主账户）。</summary>
        public IReadOnlyList<string> PermissionTypes { get; init; } = Array.Empty<string>();

        /// <summary>
        /// 是否全权限：主账户，或子账户的软件范围与权限类型均包含 <c>*</c>。
        /// </summary>
        public bool IsSuperAdmin { get; init; }

        /// <summary>
        /// 是否已分配任意实例（主账户恒为 true）。
        /// </summary>
        public bool HasAnySoftware { get; init; }

        /// <summary>
        /// 是否可查看实例、卡密、云变量、黑白名单等列表。
        /// <para>服务端规则：只要已分配任意实例即可查看，不再需要独立的查看权限点。</para>
        /// </summary>
        public bool CanViewSoftwareList => IsSuperAdmin || HasAnySoftware;

        /// <summary>
        /// 是否可管理指定软件。
        /// </summary>
        /// <param name="softwareId">软件 ID</param>
        public bool CanManageSoftware(string softwareId)
        {
            if (IsSuperAdmin)
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(softwareId))
            {
                return false;
            }

            return ContainsValue(SoftwareIds, softwareId);
        }

        /// <summary>
        /// 是否具备指定权限类型。
        /// </summary>
        /// <param name="permissionType">权限类型，如 <c>softCreate</c>、<c>authCreate</c></param>
        public bool HasPermission(string permissionType)
        {
            if (IsSuperAdmin)
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(permissionType))
            {
                return false;
            }

            return ContainsValue(PermissionTypes, permissionType);
        }

        /// <summary>
        /// 软件范围与权限类型是否同时满足。
        /// </summary>
        /// <param name="softwareId">软件 ID</param>
        /// <param name="permissionType">权限类型</param>
        public bool Can(string softwareId, string permissionType)
            => CanManageSoftware(softwareId) && HasPermission(permissionType);

        /// <summary>
        /// 由登录响应生成权限快照。
        /// </summary>
        internal static AdminPermissions FromLogin(AdminLoginResult login)
        {
            // 顶层字段优先；老服务端把权限放在 permissions 嵌套对象里，需回退解析
            IReadOnlyList<string> softwareIds = login.ResolveSoftwareIds();
            IReadOnlyList<string> permissionTypes = login.ResolvePermissionTypes();

            return new AdminPermissions
            {
                User = login.User,
                IsSubUser = login.IsSubUser,
                ParentId = login.ParentId,
                SoftwareIds = softwareIds,
                PermissionTypes = permissionTypes,
                HasAnySoftware = softwareIds.Count > 0,
                IsSuperAdmin = !login.IsSubUser
                    || (ContainsStar(softwareIds) && ContainsStar(permissionTypes))
            };
        }

        /// <summary>
        /// 由权限概览生成权限快照。
        /// </summary>
        internal static AdminPermissions FromMyPermissions(string user, MyPermissions permissions) => new()
        {
            User = user,
            IsSubUser = permissions.IsSubUser,
            ParentId = permissions.ParentId,
            SoftwareIds = permissions.SoftwareIds,
            PermissionTypes = permissions.PermissionTypes,
            HasAnySoftware = permissions.HasAnySoftware || permissions.SoftwareIds.Count > 0,
            IsSuperAdmin = !permissions.IsSubUser
                || (ContainsStar(permissions.SoftwareIds) && ContainsStar(permissions.PermissionTypes))
        };

        /// <summary>
        /// 由权限详情生成权限快照。
        /// </summary>
        internal static AdminPermissions FromUserPermissions(UserPermissions permissions)
        {
            bool isSubUser = permissions.IsAgent || !string.IsNullOrEmpty(permissions.ParentId);
            return new AdminPermissions
            {
                User = permissions.User,
                IsSubUser = isSubUser,
                ParentId = permissions.ParentId,
                SoftwareIds = permissions.SoftwareIds ?? (IReadOnlyList<string>)Array.Empty<string>(),
                PermissionTypes = permissions.PermissionTypes ?? (IReadOnlyList<string>)Array.Empty<string>(),
                HasAnySoftware = permissions.SoftwareIds is { Count: > 0 },
                IsSuperAdmin = !isSubUser
                    || (ContainsStar(permissions.SoftwareIds) && ContainsStar(permissions.PermissionTypes))
            };
        }

        private static bool ContainsStar(IReadOnlyList<string>? values)
        {
            if (values is null)
            {
                return false;
            }

            for (int i = 0; i < values.Count; i++)
            {
                if (string.Equals(values[i], "*", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ContainsValue(IReadOnlyList<string> values, string target)
        {
            for (int i = 0; i < values.Count; i++)
            {
                string value = values[i];
                if (string.Equals(value, "*", StringComparison.Ordinal)
                    || string.Equals(value, target, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// 本地持久化的会话内容（DPAPI 加密后落盘，不对外暴露）。
    /// </summary>
    internal sealed class PersistedSession
    {
        /// <summary>账号名。</summary>
        [JsonProperty("user")]
        public string User { get; set; } = string.Empty;

        /// <summary>子账户所属主账户名，主账户为 null。用于静默重登时精确定位。</summary>
        [JsonProperty("parentId")]
        public string? ParentId { get; set; }

        /// <summary>子账户专属登录标识，用于静默重登时复现 <c>LoginWithAgentKeyAsync</c>。</summary>
        [JsonProperty("agentKey")]
        public string? AgentKey { get; set; }

        /// <summary>密码（仅在 PersistPassword 为 true 时保存）。</summary>
        [JsonProperty("password")]
        public string? Password { get; set; }

        /// <summary>访问令牌。</summary>
        [JsonProperty("token")]
        public string Token { get; set; } = string.Empty;

        /// <summary>保存时间（UTC）。</summary>
        [JsonProperty("savedAtUtc")]
        public DateTime SavedAtUtc { get; set; }

        /// <summary>保存该会话时使用的 API 基地址，用于识别服务端切换。</summary>
        [JsonProperty("baseUrl")]
        public string BaseUrl { get; set; } = string.Empty;
    }

    /// <summary>
    /// 子账户专属登录链接的入口信息（<c>/adm/agentEntry</c> 响应）。
    /// </summary>
    public sealed class AgentEntryInfo
    {
        /// <summary>主账户昵称。</summary>
        [JsonProperty("nick")]
        public string? Nick { get; set; }

        /// <summary>主账户登录名（服务端已打码）。</summary>
        [JsonProperty("userName")]
        public string? UserName { get; set; }

        /// <summary>该主账户下的子账户数量。</summary>
        [JsonProperty("agentCount")]
        public int AgentCount { get; set; }
    }
}
