/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.SDK
 * 文件名：SoftwareModels
 * 描述：软件实例相关模型
 *----------------------------------------------------------------*/

using Newtonsoft.Json;

namespace HaiTang.Library.Api2018k.SDK
{
    /// <summary>
    /// 软件实例信息（对应服务端 SOFT 集合）。
    /// </summary>
    public sealed class SoftwareInfo
    {
        /// <summary>软件实例 ID（软件唯一标识，卡密归属依据）。</summary>
        [JsonProperty("softwareId")]
        public string SoftwareId { get; set; } = string.Empty;

        /// <summary>软件名称。</summary>
        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>当前版本号。</summary>
        [JsonProperty("version")]
        public string Version { get; set; } = string.Empty;

        /// <summary>强制更新的最低版本号。</summary>
        [JsonProperty("lowVersion")]
        public string? LowVersion { get; set; }

        /// <summary>是否强制更新。</summary>
        [JsonProperty("force")]
        public bool Force { get; set; }

        /// <summary>更新内容说明。</summary>
        [JsonProperty("remark")]
        public string? Remark { get; set; }

        /// <summary>公告内容。</summary>
        [JsonProperty("notice")]
        public string? Notice { get; set; }

        /// <summary>下载地址。</summary>
        [JsonProperty("url")]
        public string? Url { get; set; }

        /// <summary>安装包 MD5。</summary>
        [JsonProperty("md5")]
        public string? Md5 { get; set; }

        /// <summary>累计访问次数。</summary>
        [JsonProperty("visit")]
        public int Visit { get; set; }

        /// <summary>所属账号。</summary>
        [JsonProperty("user")]
        public string User { get; set; } = string.Empty;

        /// <summary>创建时间（<c>yyyy-MM-dd HH:mm:ss</c>）。</summary>
        [JsonProperty("createTime")]
        public string? CreateTime { get; set; }

        /// <summary>最后更新时间（<c>yyyy-MM-dd HH:mm:ss</c>）。</summary>
        [JsonProperty("lasttime")]
        public string? LastTime { get; set; }

        /// <summary>MongoDB 文档主键，仅供排查使用。</summary>
        [JsonProperty("_id")]
        public string? InternalId { get; set; }
    }

    /// <summary>
    /// 单个软件的访问统计（<c>/adm/softwareVisit</c> 的元素）。
    /// </summary>
    public sealed class VisitStatistic
    {
        /// <summary>软件实例 ID。</summary>
        [JsonProperty("softwareId")]
        public string SoftwareId { get; set; } = string.Empty;

        /// <summary>软件名称。</summary>
        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>按小时分布（0-23 点）。</summary>
        [JsonProperty("visitList")]
        public List<VisitPoint> VisitList { get; set; } = new();

        /// <summary>统计总数。</summary>
        [JsonProperty("visitCount")]
        public int VisitCount { get; set; }
    }

    /// <summary>
    /// 访问量分布点（小时 -> 次数）。
    /// </summary>
    public sealed class VisitPoint
    {
        /// <summary>小时（0-23）。</summary>
        [JsonProperty("hours")]
        public int Hours { get; set; }

        /// <summary>该小时的访问次数。</summary>
        [JsonProperty("value")]
        public int Value { get; set; }
    }

    /// <summary>
    /// 软件安装包上传结果（<c>/adm/uploadSoft</c> 的 data）。
    /// </summary>
    public sealed class UploadResult
    {
        /// <summary>上传后的下载地址。</summary>
        [JsonProperty("url")]
        public string Url { get; set; } = string.Empty;
    }

    /// <summary>
    /// 软件实例分页结果（在通用分页基础上附带上传权限标记）。
    /// </summary>
    public sealed class SoftwarePageResult
    {
        /// <summary>当前页软件列表。</summary>
        public IReadOnlyList<SoftwareInfo> List { get; init; } = Array.Empty<SoftwareInfo>();

        /// <summary>满足条件的总记录数。</summary>
        public int Count { get; init; }

        /// <summary>当前页码（从 1 开始）。</summary>
        public int PageNum { get; init; }

        /// <summary>每页条数。</summary>
        public int Limit { get; init; }

        /// <summary>总页数。</summary>
        public int TotalPages => Limit <= 0 ? 0 : (int)Math.Ceiling(Count / (double)Limit);

        /// <summary>
        /// 当前账号是否允许上传安装包（服务端 <c>has_upload</c> 为 <c>y</c>）。
        /// </summary>
        public bool CanUpload { get; init; }
    }
}
