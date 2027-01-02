using System;

namespace HaiTang.Library.Api2018k.Exceptions
{
    /// <summary>
    /// API请求异常类
    /// </summary>
    public class ApiRequestException : Exception
    {
        /// <summary>
        /// API地址
        /// </summary>
        public string ApiUrl { get; }

        /// <summary>
        /// 是否是开发模式错误
        /// </summary>
        public bool IsDevelopmentMode { get; }

        /// <summary>
        /// 使用错误信息与请求地址初始化异常。
        /// </summary>
        /// <param name="message">面向调用方的错误描述。</param>
        /// <param name="apiUrl">触发异常的 API 地址，便于排查。</param>
        /// <param name="isDevelopmentMode">是否为开发模式下产生的错误（开发模式下会携带更详细的服务端信息）。</param>
        public ApiRequestException(string message, string apiUrl, bool isDevelopmentMode = false)
            : base(message)
        {
            ApiUrl = apiUrl;
            IsDevelopmentMode = isDevelopmentMode;
        }

        /// <summary>
        /// 使用错误信息、内部异常与请求地址初始化异常，保留原始异常链。
        /// </summary>
        /// <param name="message">面向调用方的错误描述。</param>
        /// <param name="innerException">导致本次失败的原始异常。</param>
        /// <param name="apiUrl">触发异常的 API 地址，便于排查。</param>
        /// <param name="isDevelopmentMode">是否为开发模式下产生的错误（开发模式下会携带更详细的服务端信息）。</param>
        public ApiRequestException(string message, Exception innerException, string apiUrl, bool isDevelopmentMode = false)
            : base(message, innerException)
        {
            ApiUrl = apiUrl;
            IsDevelopmentMode = isDevelopmentMode;
        }
    }
}
