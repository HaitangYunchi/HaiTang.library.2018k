/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.Internal.Models
 * 文件名：CloudVariablePayload
 * 描述：云变量请求载荷（status 使用服务端要求的 "y"/"n"）
 *----------------------------------------------------------------*/

using Newtonsoft.Json;

namespace HaiTang.Library.Api2018k.Internal.Models
{
    /// <summary>
    /// 云变量请求载荷。
    /// <para>服务端以字符串 <c>"y"/"n"</c> 表示启用状态，公开模型 <c>CloudVariable.Enabled</c> 为布尔，
    /// 请求前必须经本载荷转换，避免 <c>"status": true</c> 这类服务端无法识别的形态。</para>
    /// </summary>
    internal sealed class CloudVariablePayload
    {
        /// <summary>变量名。</summary>
        [JsonProperty("key")]
        public string Key { get; set; } = string.Empty;

        /// <summary>变量值。</summary>
        [JsonProperty("value")]
        public string Value { get; set; } = string.Empty;

        /// <summary>启用状态：<c>"y"</c> 启用 / <c>"n"</c> 停用。</summary>
        [JsonProperty("status")]
        public string Status { get; set; } = "y";

        /// <summary>归属软件 ID，空字符串表示全局变量。</summary>
        [JsonProperty("softwareId")]
        public string SoftwareId { get; set; } = string.Empty;
    }
}
