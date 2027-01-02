/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.SDK
 * 文件名：AdminApiResult
 * 描述：AdminSdk 统一响应模型（业务结果 / 分页结果 / 原始信封）
 *----------------------------------------------------------------*/

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HaiTang.Library.Api2018k.SDK
{
    /// <summary>
    /// AdminSdk 统一业务结果。
    /// <para>服务端返回 <c>success=false</c> 时不会抛出异常，而是返回 <see cref="Success"/>=false 并携带中文 <see cref="Message"/>。</para>
    /// <para>只有网络异常、超时、5xx、鉴权失败等场景才抛出 <see cref="AdminApiException"/>。</para>
    /// </summary>
    /// <typeparam name="T">业务数据类型</typeparam>
    public sealed class AdminApiResult<T>
    {
        /// <summary>
        /// 是否成功。取自服务端响应体的 <c>success</c> 字段。
        /// </summary>
        public bool Success { get; init; }

        /// <summary>
        /// 服务端业务码。<c>/adm/*</c> 接口当前恒为 0，业务错误通过 <see cref="Message"/> 表达。
        /// </summary>
        public int Code { get; init; }

        /// <summary>
        /// 提示信息。失败时为服务端返回的中文提示（如"您没有创建卡密的权限"）。
        /// </summary>
        public string Message { get; init; } = string.Empty;

        /// <summary>
        /// 业务数据。写操作时通常为 <c>null</c>，请结合 <see cref="RawData"/> 判断。
        /// </summary>
        public T? Data { get; init; }

        /// <summary>
        /// 服务端原始 <c>data</c> 字段内容。
        /// <para>注意：删除/更新类接口的 <c>data</c> 是时间字符串，而非业务对象。</para>
        /// </summary>
        public string? RawData { get; init; }

        /// <summary>
        /// 写操作是否已二次复查。
        /// <para>仅在 <see cref="AdminSdkOptions.VerifyWriteOperations"/> 为 true 时有意义。</para>
        /// </summary>
        public bool Verified { get; init; }
    }

    /// <summary>
    /// AdminSdk 统一分页结果。
    /// </summary>
    /// <typeparam name="T">列表元素类型</typeparam>
    public sealed class AdminPageResult<T>
    {
        /// <summary>
        /// 当前页数据。
        /// </summary>
        public IReadOnlyList<T> List { get; init; } = Array.Empty<T>();

        /// <summary>
        /// 满足条件的总记录数。
        /// </summary>
        public int Count { get; init; }

        /// <summary>
        /// 当前页码（从 1 开始）。
        /// </summary>
        public int PageNum { get; init; }

        /// <summary>
        /// 每页条数。
        /// </summary>
        public int Limit { get; init; }

        /// <summary>
        /// 总页数（由 <see cref="Count"/> 与 <see cref="Limit"/> 推算）。
        /// </summary>
        public int TotalPages => Limit <= 0 ? 0 : (int)Math.Ceiling(Count / (double)Limit);
    }

    /// <summary>
    /// 服务端响应信封：<c>{ code, success, message, data }</c>。
    /// </summary>
    internal sealed class AdminEnvelope
    {
        [JsonProperty("code")]
        public int Code { get; set; }

        [JsonProperty("success")]
        public bool Success { get; set; }

        [JsonProperty("message")]
        public string Message { get; set; } = string.Empty;

        [JsonProperty("data")]
        public JToken? Data { get; set; }
    }
}
