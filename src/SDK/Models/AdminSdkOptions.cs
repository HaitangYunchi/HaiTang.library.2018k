/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.SDK
 * 文件名：AdminSdkOptions
 * 描述：AdminSdk 运行参数
 *----------------------------------------------------------------*/

namespace HaiTang.Library.Api2018k.SDK
{
    /// <summary>
    /// <c>AdminSdk</c> 的运行参数。所有属性均为只读初始化（<c>init</c>），构造后不可变。
    /// </summary>
    /// <example>
    /// <code>
    /// var sdk = new AdminSdk(new AdminSdkOptions
    /// {
    ///     HeartbeatInterval = TimeSpan.FromMinutes(4),
    ///     PersistSession = true
    /// });
    /// </code>
    /// </example>
    public sealed class AdminSdkOptions
    {
        /// <summary>
        /// 后台 API 基地址，默认取 <see cref="Constants.AdminBaseUrl"/>（随开发模式自动切换）。
        /// </summary>
        public string BaseUrl { get; init; } = Constants.AdminBaseUrl;

        /// <summary>
        /// 单次请求超时，默认 30 秒。
        /// </summary>
        public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);

        /// <summary>
        /// 心跳间隔，默认 5 分钟。
        /// <para>服务端在线状态键（<c>online:{user}</c>）的过期时间为 300 秒，5 分钟处于临界值，
        /// 若在意在线状态准确性建议改为 4 分钟。</para>
        /// </summary>
        public TimeSpan HeartbeatInterval { get; init; } = TimeSpan.FromMinutes(5);

        /// <summary>
        /// 是否把登录会话（含 token）通过 DPAPI 加密后落盘，默认 true。
        /// </summary>
        public bool PersistSession { get; init; } = true;

        /// <summary>
        /// 持久化时是否连同密码一起加密保存，默认 true。
        /// <para>token 有效期为 20 天，只有保存密码才能在过期后静默重登续期；
        /// 设为 false 时退化为"20 天内免登录"。</para>
        /// </summary>
        public bool PersistPassword { get; init; } = true;

        /// <summary>
        /// 会话文件路径，默认 <c>%LOCALAPPDATA%\HaiTang\AdminSdk\session.bin</c>。
        /// </summary>
        public string? SessionFilePath { get; init; }

        /// <summary>
        /// 幂等请求（各类查询接口）失败后的重试次数，默认 2。写操作永不自动重试。
        /// </summary>
        public int RetryCount { get; init; } = 2;

        /// <summary>
        /// 写操作是否二次复查，默认 false。
        /// <para>服务端 <c>T.response.send()</c> 的 success 恒为 true（删除不存在的资源也会"成功"），
        /// 开启后 SDK 会在写操作后复查数据是否真的变化，结果写入
        /// <see cref="AdminApiResult{T}.Verified"/>。</para>
        /// </summary>
        public bool VerifyWriteOperations { get; init; }

        /// <summary>
        /// 服务端响应加密密钥（32 字符）。
        /// <para>服务端当前未启用响应加密中间件，保持 null 即可；启用后按 <c>iv:base64</c> 格式自动解密。</para>
        /// </summary>
        public string? ResponseEncryptionKey { get; init; }

        /// <summary>
        /// 构造时是否自动尝试恢复本地会话，默认 false（需显式调用
        /// <c>AdminSdk.TryRestoreSessionAsync</c>）。
        /// </summary>
        public bool AutoRestoreSession { get; init; }

        /// <summary>
        /// 下发子账户权限类型前，是否按 <see cref="AdminPermissionCatalog"/> 校验键合法性，默认 true。
        /// <para>服务端对未知权限键"照单全收"但不生效，开启本项可提前拦截拼写错误；
        /// 若服务端新增了权限而 SDK 尚未更新，可临时设为 false 放行。</para>
        /// </summary>
        public bool ValidatePermissionKeys { get; init; } = true;
    }
}
