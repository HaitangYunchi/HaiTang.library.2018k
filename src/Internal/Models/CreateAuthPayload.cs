/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.Internal.Models
 * 文件名：CreateAuthPayload
 * 描述：/v3 创建网络认证的加密载荷
 *----------------------------------------------------------------*/

using Newtonsoft.Json;

namespace HaiTang.Library.Api2018k.Internal.Models
{
    /// <summary>
    /// <c>/v3/createNetworkAuthentication</c> 的加密载荷。
    /// <para>服务端要求 <c>day</c> / <c>hour</c> / <c>minute</c> 缺省即表示不限制，
    /// 因此未指定时保持 <c>null</c> 而非 0。</para>
    /// </summary>
    internal sealed class CreateAuthPayload
    {
        /// <summary>有效天数，null 表示不按天限制。</summary>
        [JsonProperty("day")]
        public int? Day { get; set; }

        /// <summary>有效小时数，null 表示不按小时限制。</summary>
        [JsonProperty("hour")]
        public int? Hour { get; set; }

        /// <summary>有效分钟数，null 表示不按分钟限制。</summary>
        [JsonProperty("minute")]
        public int? Minute { get; set; }

        /// <summary>备注。</summary>
        [JsonProperty("remark")]
        public string? Remark { get; set; }

        /// <summary>申请时间戳（毫秒），服务端用于审计与防重放。</summary>
        [JsonProperty("times")]
        public long Times { get; set; }
    }
}
