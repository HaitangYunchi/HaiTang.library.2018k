/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.Internal.Models
 * 文件名：BlackWhiteItemPayload
 * 描述：黑白名单请求载荷（type 使用服务端要求的 "white"/"black"）
 *----------------------------------------------------------------*/

using HaiTang.Library.Api2018k.SDK;
using Newtonsoft.Json;

namespace HaiTang.Library.Api2018k.Internal.Models
{
    /// <summary>
    /// 黑白名单请求载荷。
    /// <para>公开模型 <c>BlackWhiteItem.Type</c> 为 <see cref="BlackWhiteType"/> 枚举，
    /// 请求前必须转回服务端识别的 <c>"white"</c> / <c>"black"</c> 小写字符串。</para>
    /// </summary>
    internal sealed class BlackWhiteItemPayload
    {
        /// <summary>类型：<c>"white"</c> 白名单 / <c>"black"</c> 黑名单。</summary>
        [JsonProperty("type")]
        public string Type { get; set; } = "white";

        /// <summary>名单值（通常是机器码或账号）。</summary>
        [JsonProperty("value")]
        public string Value { get; set; } = string.Empty;

        /// <summary>备注。</summary>
        [JsonProperty("remark")]
        public string? Remark { get; set; }

        /// <summary>归属软件 ID，空字符串表示全部软件。</summary>
        [JsonProperty("softwareId")]
        public string SoftwareId { get; set; } = string.Empty;
    }
}
