/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.SDK
 * 文件名：AdminApiException
 * 描述：AdminSdk 传输层异常
 *----------------------------------------------------------------*/

namespace HaiTang.Library.Api2018k.SDK
{
    /// <summary>
    /// AdminSdk 错误分类。
    /// </summary>
    public enum AdminApiErrorKind
    {
        /// <summary>网络不可达（DNS 解析失败、连接被拒绝等）。</summary>
        Network = 0,

        /// <summary>请求超时。</summary>
        Timeout = 1,

        /// <summary>鉴权失败（token 无效且静默重登未成功）。</summary>
        Unauthorized = 2,

        /// <summary>服务端异常（HTTP 5xx）。</summary>
        Server = 3,

        /// <summary>响应反序列化失败。</summary>
        Serialization = 4,

        /// <summary>请求参数非法（通常在发起请求前抛出）。</summary>
        InvalidArgument = 5
    }

    /// <summary>
    /// AdminSdk 传输层异常。
    /// <para>业务失败（服务端返回 <c>success=false</c>）不会抛出此异常，
    /// 而是通过 <see cref="AdminApiResult{T}"/> 返回。</para>
    /// </summary>
    public sealed class AdminApiException : Exception
    {
        /// <summary>
        /// 错误分类。
        /// </summary>
        public AdminApiErrorKind Kind { get; }

        /// <summary>
        /// HTTP 状态码，无响应时为 null。
        /// </summary>
        public int? HttpStatus { get; }

        /// <summary>
        /// 服务端返回的提示信息（如果有）。
        /// </summary>
        public string? ServerMessage { get; }

        /// <summary>
        /// 出错的接口路径（相对基地址，如 <c>login</c>）。
        /// </summary>
        public string? Endpoint { get; }

        /// <summary>
        /// 初始化异常实例。
        /// </summary>
        /// <param name="kind">错误分类</param>
        /// <param name="message">异常消息</param>
        /// <param name="endpoint">接口路径</param>
        /// <param name="httpStatus">HTTP 状态码</param>
        /// <param name="serverMessage">服务端提示信息</param>
        /// <param name="innerException">内部异常</param>
        public AdminApiException(
            AdminApiErrorKind kind,
            string message,
            string? endpoint = null,
            int? httpStatus = null,
            string? serverMessage = null,
            Exception? innerException = null)
            : base(message, innerException)
        {
            Kind = kind;
            Endpoint = endpoint;
            HttpStatus = httpStatus;
            ServerMessage = serverMessage;
        }
    }
}
