/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.SDK
 * 文件名：PermissionCatalog
 * 描述：权限目录模型 + 服务端权限目录镜像（唯一真源：服务端 permissions.js）
 *----------------------------------------------------------------*/

using Newtonsoft.Json;

namespace HaiTang.Library.Api2018k.SDK
{
    /// <summary>
    /// 单个权限项（对应服务端 <c>groups[].items[]</c>）。
    /// </summary>
    public sealed class PermissionItem
    {
        /// <summary>权限键（下发给子账户时使用的值）。</summary>
        [JsonProperty("key")]
        public string Key { get; init; } = string.Empty;

        /// <summary>中文标题，可直接用于 UI 显示。</summary>
        [JsonProperty("title")]
        public string Title { get; init; } = string.Empty;

        /// <summary>权限说明。</summary>
        [JsonProperty("desc")]
        public string Desc { get; init; } = string.Empty;

        /// <summary>
        /// 服务端是否真正校验该权限。
        /// <para>服务端目录不下发该字段，取值来自本地镜像 <see cref="AdminPermissionCatalog.IsEnforced"/>。
        /// <c>false</c> 表示该键只影响前端按钮显隐，绕过 UI 直接调接口不会被拦截。</para>
        /// </summary>
        [JsonIgnore]
        public bool IsEnforcedByServer => AdminPermissionCatalog.IsEnforced(Key);
    }

    /// <summary>
    /// 权限分组（对应服务端 <c>groups[]</c>）。
    /// </summary>
    public sealed class PermissionGroup
    {
        /// <summary>分组键，如 <c>software</c> / <c>auth</c> / <c>cloudVar</c> / <c>blackWhite</c>。</summary>
        [JsonProperty("key")]
        public string Key { get; init; } = string.Empty;

        /// <summary>分组标题。</summary>
        [JsonProperty("title")]
        public string Title { get; init; } = string.Empty;

        /// <summary>分组内的权限项。</summary>
        [JsonProperty("items")]
        public List<PermissionItem> Items { get; init; } = new();
    }

    /// <summary>
    /// 查看类权限的统一规则（对应服务端 <c>viewRule</c>）。
    /// <para>服务端已取消独立的「查看」权限点：只要分配了任意实例即可查看。</para>
    /// </summary>
    public sealed class PermissionViewRule
    {
        /// <summary>规则标识，当前固定为 <c>anySoftware</c>。</summary>
        [JsonProperty("kind")]
        public string Kind { get; init; } = string.Empty;

        /// <summary>规则的中文描述。</summary>
        [JsonProperty("title")]
        public string Title { get; init; } = string.Empty;
    }

    /// <summary>
    /// 菜单显隐规则（对应服务端 <c>menuRules[菜单名]</c>）。
    /// </summary>
    public sealed class PermissionMenuRule
    {
        /// <summary>是否需要分配了任意实例才能看到该菜单。</summary>
        [JsonProperty("needSoftware")]
        public bool NeedSoftware { get; init; }

        /// <summary>是否仅主账户可见（子账户一律隐藏）。</summary>
        [JsonProperty("mainOnly")]
        public bool MainOnly { get; init; }
    }

    /// <summary>
    /// 权限目录快照（服务端 <c>/adm/permissionCatalog</c> 的完整响应）。
    /// </summary>
    public sealed class PermissionCatalogSnapshot
    {
        /// <summary>目录版本号，内容变更时由服务端递增。</summary>
        [JsonProperty("version")]
        public string Version { get; set; } = string.Empty;

        /// <summary>查看类权限规则。</summary>
        [JsonProperty("viewRule")]
        public PermissionViewRule? ViewRule { get; set; }

        /// <summary>权限分组（4 组 / 11 项）。</summary>
        [JsonProperty("groups")]
        public List<PermissionGroup> Groups { get; set; } = new();

        /// <summary>菜单显隐规则，键为菜单标识。</summary>
        [JsonProperty("menuRules")]
        public Dictionary<string, PermissionMenuRule> MenuRules { get; set; } = new();

        /// <summary>
        /// 数据来源：true 表示来自服务端，false 表示服务端不可达时回退到本地镜像。
        /// <para>本地标记，不参与 JSON 序列化。</para>
        /// </summary>
        [JsonIgnore]
        public bool IsFromServer { get; set; }

        /// <summary>
        /// 扁平化后的全部权限项（按分组顺序）。
        /// </summary>
        [JsonIgnore]
        public IReadOnlyList<PermissionItem> Items
        {
            get
            {
                var list = new List<PermissionItem>();
                foreach (PermissionGroup group in Groups)
                {
                    list.AddRange(group.Items);
                }

                return list;
            }
        }
    }

    /// <summary>
    /// 权限键目录（服务端 <c>src/constants/permissions.js</c> 的离线镜像）。
    /// </summary>
    /// <remarks>
    /// <para>键集合、分组标题、说明文案均与服务端保持一致，服务端不可达时用镜像构造快照
    /// （<see cref="PermissionCatalogSnapshot.IsFromServer"/> = false）保证功能可用。</para>
    /// <para>服务端变更权限目录时必须同步更新本镜像并递增 <see cref="MirrorVersion"/>；
    /// 若只是临时放行未收录的键，可将 <see cref="AdminSdkOptions.ValidatePermissionKeys"/> 设为 <c>false</c>。</para>
    /// </remarks>
    public static class AdminPermissionCatalog
    {
        /// <summary>通配符，表示全部权限。</summary>
        public const string Wildcard = "*";

        /// <summary>实例新增。</summary>
        public const string SoftCreate = "softCreate";

        /// <summary>实例编辑。</summary>
        public const string SoftEdit = "softEdit";

        /// <summary>实例删除。</summary>
        public const string SoftDelete = "softDelete";

        /// <summary>卡密新增。</summary>
        public const string AuthCreate = "authCreate";

        /// <summary>卡密删除。</summary>
        public const string AuthDelete = "authDelete";

        /// <summary>卡密导出。</summary>
        public const string AuthExport = "authExport";

        /// <summary>卡密解绑|换绑。</summary>
        public const string AuthUnbind = "authUnbind";

        /// <summary>云变量新增（含修改）。</summary>
        public const string CloudVarAdd = "cloudVarAdd";

        /// <summary>云变量删除。</summary>
        public const string CloudVarDelete = "cloudVarDelete";

        /// <summary>黑白名单新增（含修改）。</summary>
        public const string BlackWhiteAdd = "blackWhiteAdd";

        /// <summary>黑白名单删除。</summary>
        public const string BlackWhiteDelete = "blackWhiteDelete";

        /// <summary>
        /// 镜像对应的服务端目录版本号，用于与服务端快照比对。
        /// </summary>
        public const string MirrorVersion = "2027-01-01.2";

        /// <summary>
        /// 服务端强校验权限键集合。
        /// </summary>
        private static readonly HashSet<string> EnforcedKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            SoftCreate, SoftEdit, SoftDelete,
            AuthCreate, AuthDelete, AuthExport, AuthUnbind,
            CloudVarAdd,
            BlackWhiteAdd
        };

        /// <summary>
        /// 权限分组（与服务端 <c>PERMISSION_GROUPS</c> 完全一致）。
        /// </summary>
        public static IReadOnlyList<PermissionGroup> Groups { get; } = new List<PermissionGroup>
        {
            new()
            {
                Key = "software",
                Title = "实例权限",
                Items = new List<PermissionItem>
                {
                    Item(SoftCreate, "实例新增", "创建新的软件实例"),
                    Item(SoftEdit, "实例编辑", "修改实例基础信息"),
                    Item(SoftDelete, "实例删除", "删除实例及其关联数据")
                }
            },
            new()
            {
                Key = "auth",
                Title = "卡密权限",
                Items = new List<PermissionItem>
                {
                    Item(AuthCreate, "卡密新增", "批量生成卡密"),
                    Item(AuthDelete, "卡密删除", "删除已生成的卡密"),
                    Item(AuthExport, "卡密导出", "导出卡密数据"),
                    Item(AuthUnbind, "卡密解绑|换绑", "解绑或更换机器码")
                }
            },
            new()
            {
                Key = "cloudVar",
                Title = "云变量",
                Items = new List<PermissionItem>
                {
                    Item(CloudVarAdd, "云变量新增", "新增或修改云变量"),
                    Item(CloudVarDelete, "云变量删除", "删除云变量")
                }
            },
            new()
            {
                Key = "blackWhite",
                Title = "黑白名单",
                Items = new List<PermissionItem>
                {
                    Item(BlackWhiteAdd, "黑白名单新增", "新增或修改名单条目"),
                    Item(BlackWhiteDelete, "黑白名单删除", "删除名单条目")
                }
            }
        };

        /// <summary>
        /// 全部权限项（4 组 11 项，不含通配符 <c>*</c>）。
        /// </summary>
        public static IReadOnlyList<PermissionItem> All { get; } = Flatten(Groups);

        /// <summary>
        /// 查看类权限规则镜像（服务端不可达时用）。
        /// </summary>
        public static PermissionViewRule ViewRule { get; } = new()
        {
            Kind = "anySoftware",
            Title = "已分配任意实例即可查看"
        };

        /// <summary>
        /// 菜单显隐规则镜像（服务端不可达时用）。
        /// </summary>
        public static IReadOnlyDictionary<string, PermissionMenuRule> MenuRules { get; } =
            new Dictionary<string, PermissionMenuRule>(StringComparer.Ordinal)
            {
                ["softWare"] = new() { NeedSoftware = true },
                ["auth"] = new() { NeedSoftware = true },
                ["cloudVariables"] = new() { NeedSoftware = true },
                ["blackWhiteList"] = new() { NeedSoftware = true },
                ["customer"] = new() { MainOnly = true },
                ["proxy"] = new() { MainOnly = true }
            };

        /// <summary>
        /// 服务端真正校验的权限键（9 项）。
        /// <para>其余键只影响前端按钮显隐，绕过 UI 直接调接口不会被拦截。</para>
        /// </summary>
        public static IReadOnlyList<PermissionItem> EnforcedByServer { get; } = All
            .Where(item => EnforcedKeys.Contains(item.Key))
            .ToList();

        /// <summary>
        /// 判断权限键是否被目录收录（通配符 <c>*</c> 视为已知）。
        /// </summary>
        /// <param name="permissionType">权限键</param>
        public static bool IsKnown(string? permissionType)
        {
            if (string.IsNullOrWhiteSpace(permissionType))
            {
                return false;
            }

            if (string.Equals(permissionType, Wildcard, StringComparison.Ordinal))
            {
                return true;
            }

            foreach (PermissionItem item in All)
            {
                if (string.Equals(item.Key, permissionType, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 判断权限键是否由服务端真正校验（未知键返回 <c>false</c>）。
        /// </summary>
        /// <param name="permissionType">权限键</param>
        public static bool IsEnforced(string? permissionType)
        {
            return !string.IsNullOrWhiteSpace(permissionType) && EnforcedKeys.Contains(permissionType);
        }

        /// <summary>
        /// 获取权限键对应的中文标题；未知键返回 null。
        /// </summary>
        /// <param name="permissionType">权限键</param>
        public static string? GetName(string? permissionType)
        {
            if (string.IsNullOrWhiteSpace(permissionType))
            {
                return null;
            }

            if (string.Equals(permissionType, Wildcard, StringComparison.Ordinal))
            {
                return "全部权限";
            }

            foreach (PermissionItem item in All)
            {
                if (string.Equals(item.Key, permissionType, StringComparison.OrdinalIgnoreCase))
                {
                    return item.Title;
                }
            }

            return null;
        }

        /// <summary>
        /// 校验单个权限键，未知则抛出 <see cref="ArgumentException"/>。
        /// </summary>
        /// <param name="permissionType">权限键</param>
        /// <param name="paramName">参数名（用于异常定位）</param>
        /// <exception cref="ArgumentException">权限键为空或不在目录中</exception>
        public static void EnsureKnown(string permissionType, string? paramName = null)
        {
            if (!IsKnown(permissionType))
            {
                throw new ArgumentException(
                    $"未知权限键“{permissionType}”。可用值：{BuildKnownList()}。",
                    paramName);
            }
        }

        /// <summary>
        /// 批量校验权限键（null 表示不修改，直接放行）。
        /// </summary>
        /// <param name="permissionTypes">权限键集合</param>
        /// <param name="paramName">参数名（用于异常定位）</param>
        /// <exception cref="ArgumentException">存在为空或不在目录中的权限键</exception>
        public static void EnsureKnownAll(IEnumerable<string>? permissionTypes, string? paramName = null)
        {
            if (permissionTypes is null)
            {
                return;
            }

            foreach (string permissionType in permissionTypes)
            {
                EnsureKnown(permissionType, paramName);
            }
        }

        /// <summary>
        /// 用本地镜像构造快照（服务端不可达时的回退结果）。
        /// </summary>
        /// <param name="isFromServer">是否标记为服务端来源</param>
        internal static PermissionCatalogSnapshot CreateMirrorSnapshot(bool isFromServer = false)
        {
            return new PermissionCatalogSnapshot
            {
                Version = MirrorVersion,
                ViewRule = ViewRule,
                Groups = CloneGroups(),
                MenuRules = new Dictionary<string, PermissionMenuRule>(MenuRules, StringComparer.Ordinal),
                IsFromServer = isFromServer
            };
        }

        /// <summary>
        /// 复制分组，避免调用方修改本地镜像。
        /// </summary>
        private static List<PermissionGroup> CloneGroups()
        {
            var groups = new List<PermissionGroup>(Groups.Count);
            foreach (PermissionGroup group in Groups)
            {
                groups.Add(new PermissionGroup
                {
                    Key = group.Key,
                    Title = group.Title,
                    Items = new List<PermissionItem>(group.Items)
                });
            }

            return groups;
        }

        /// <summary>
        /// 构造权限项。
        /// </summary>
        private static PermissionItem Item(string key, string title, string desc) => new()
        {
            Key = key,
            Title = title,
            Desc = desc
        };

        /// <summary>
        /// 把分组展平为权限项列表。
        /// </summary>
        private static IReadOnlyList<PermissionItem> Flatten(IReadOnlyList<PermissionGroup> groups)
        {
            var items = new List<PermissionItem>();
            foreach (PermissionGroup group in groups)
            {
                items.AddRange(group.Items);
            }

            return items;
        }

        /// <summary>
        /// 构造"可用权限键"提示文本。
        /// </summary>
        private static string BuildKnownList()
        {
            var keys = new List<string>(All.Count + 1) { Wildcard };
            foreach (PermissionItem item in All)
            {
                keys.Add(item.Key);
            }

            return string.Join(" / ", keys);
        }
    }
}
