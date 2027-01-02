/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.SDK
 * 文件名：AuthCardModels
 * 描述：卡密（网络验证）相关模型
 *----------------------------------------------------------------*/

using Newtonsoft.Json;

namespace HaiTang.Library.Api2018k.SDK
{
    /// <summary>
    /// 卡密信息（对应服务端 AUTH 集合）。
    /// </summary>
    /// <remarks>
    /// 服务端 AUTH 集合用 <c>privateKey</c> 存放软件实例 ID，
    /// 本模型的 <see cref="SoftwareId"/> 已正确映射到该字段。
    /// </remarks>
    public sealed class AuthCardInfo
    {
        /// <summary>卡密编号。</summary>
        [JsonProperty("authId")]
        public string AuthId { get; set; } = string.Empty;

        /// <summary>所属软件实例 ID（服务端字段为 <c>privateKey</c>）。</summary>
        [JsonProperty("privateKey")]
        public string SoftwareId { get; set; } = string.Empty;

        /// <summary>是否已激活。</summary>
        [JsonProperty("status")]
        public bool IsActivated { get; set; }

        /// <summary>绑定的机器码。</summary>
        [JsonProperty("macid")]
        public string? MachineCode { get; set; }

        /// <summary>有效天数。</summary>
        [JsonProperty("day")]
        public int Day { get; set; }

        /// <summary>有效小时数。</summary>
        [JsonProperty("hour")]
        public int Hour { get; set; }

        /// <summary>有效分钟数。</summary>
        [JsonProperty("minute")]
        public int Minute { get; set; }

        /// <summary>备注。</summary>
        [JsonProperty("remark")]
        public string? Remark { get; set; }

        /// <summary>剩余可换绑次数，null 表示未限制。</summary>
        [JsonProperty("bindCount")]
        public int? BindCount { get; set; }

        /// <summary>创建时间（<c>yyyy-MM-dd HH:mm:ss</c>）。</summary>
        [JsonProperty("createDat")]
        public string? CreateTime { get; set; }

        /// <summary>创建时间戳（毫秒）。</summary>
        [JsonProperty("time")]
        public long Time { get; set; }

        /// <summary>到期时间戳（毫秒）。<c>null</c> 表示永久有效或尚未激活。</summary>
        /// <remarks>服务端未激活卡密写入的是空字符串，空串与 null 均归一为 <c>null</c>。</remarks>
        [JsonProperty("endTime")]
        public long? EndTimeMs { get; set; }

        /// <summary>到期时间文本（<c>yyyy-MM-dd HH:mm:ss</c>）。</summary>
        [JsonProperty("endTimeDate")]
        public string? EndTimeDate { get; set; }

        /// <summary>被分配到的子账户，null 表示未分配。</summary>
        [JsonProperty("agent")]
        public string? Agent { get; set; }

        /// <summary>所属账号。</summary>
        [JsonProperty("user")]
        public string? User { get; set; }

        /// <summary>是否永久有效（天数、小时、分钟均为 0）。</summary>
        [JsonIgnore]
        public bool IsPermanent => Day == 0 && Hour == 0 && Minute == 0;

        /// <summary>是否已过期。永久卡与未激活卡恒为 false。</summary>
        [JsonIgnore]
        public bool IsExpired =>
            !IsPermanent && IsActivated && EndTimeMs is > 0 &&
            EndTimeMs < DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        /// <summary>剩余时长。永久卡或未激活卡返回 null。</summary>
        [JsonIgnore]
        public TimeSpan? Remaining =>
            IsPermanent || EndTimeMs is not > 0
                ? null
                : TimeSpan.FromMilliseconds(
                    Math.Max(0, EndTimeMs.Value - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
    }

    /// <summary>
    /// 批量创建卡密的参数。
    /// </summary>
    public sealed class CreateAuthCardOptions
    {
        /// <summary>软件实例 ID，必填。</summary>
        public string SoftwareId { get; init; } = string.Empty;

        /// <summary>有效天数。与 <see cref="Hour"/>、<see cref="Minute"/> 全为 0 时表示永久有效。</summary>
        public int Day { get; init; }

        /// <summary>有效小时数。</summary>
        public int Hour { get; init; }

        /// <summary>有效分钟数。</summary>
        public int Minute { get; init; }

        /// <summary>创建数量，服务端上限为 100。</summary>
        public int Count { get; init; } = 1;

        /// <summary>备注。</summary>
        public string Remark { get; init; } = string.Empty;

        /// <summary>剩余可换绑次数，null 表示不限制。</summary>
        public int? BindCount { get; init; }
    }

    /// <summary>
    /// 卡密列表/导出的查询条件。
    /// </summary>
    public sealed class AuthCardQuery
    {
        /// <summary>软件实例 ID。</summary>
        public string? SoftwareId { get; init; }

        /// <summary>激活状态：true=已激活，false=未激活，null=全部。</summary>
        public bool? Status { get; init; }

        /// <summary>
        /// 是否只查询已过期卡密。
        /// <para>为 true 时忽略 <see cref="Status"/>，发送 <c>status:"invalid"</c>。</para>
        /// </summary>
        public bool QueryExpired { get; init; }

        /// <summary>时长筛选类型：<c>day</c> / <c>hour</c> / <c>minute</c>。</summary>
        public string? TimeType { get; init; }

        /// <summary>时长筛选数值，需与 <see cref="TimeType"/> 配合。</summary>
        public int? TimeValue { get; init; }

        /// <summary>卡密编号（精确）。</summary>
        public string? AuthId { get; init; }

        /// <summary>机器码（精确）。</summary>
        public string? MachineCode { get; init; }

        /// <summary>备注关键字（模糊）。</summary>
        public string? Remark { get; init; }

        /// <summary>分配状态：true=已分配，false=未分配，null=全部（仅主账户有效）。</summary>
        public bool? AssignStatus { get; init; }

        /// <summary>按指定子账户筛选（仅主账户有效）。</summary>
        public string? Agent { get; init; }

        /// <summary>页码，从 1 开始。</summary>
        public int PageNum { get; init; } = 1;

        /// <summary>每页条数，默认 20，上限 100。</summary>
        public int Limit { get; init; } = 20;
    }
}
