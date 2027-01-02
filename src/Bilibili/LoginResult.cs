/*----------------------------------------------------------------
 * 版权所有 (c) 2025 HaiTangYunchi  保留所有权利
 * CLR版本：4.0.30319.42000
 * 公司名称：HaiTangYunchi
 * 命名空间：HaiTang.library.bilibili
 * 唯一标识：f1072ac1-6c18-47dd-bcc0-5e5d523c7837
 * 文件名：LoginResult
 * 
 * 创建者：海棠云螭
 * 电子邮箱：haitangyunchi@126.com
 * 创建时间：2025/9/30 0:20:31
 * 版本：V1.0.0
 * 描述：
 *
 * ----------------------------------------------------------------
 * 修改人：
 * 时间：
 * 修改说明：
 *
 * 版本：V1.0.1
 *----------------------------------------------------------------*/



namespace HaiTang.Library.Api2018k.Bilibili
{
    /// <summary>
    /// 扫码登录结果模型 - 添加设备信息支持
    /// </summary>
    public class LoginResult
    {
        /// <summary>扫码登录是否成功。</summary>
        public bool Success { get; set; }

        /// <summary>结果描述；失败时为失败原因（过期、已取消等）。</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>登录态 SESSDATA，成功后由服务端下发。</summary>
        public string SessData { get; set; } = string.Empty;

        /// <summary>CSRF 校验令牌 bili_jct。</summary>
        public string BiliJct { get; set; } = string.Empty;

        /// <summary>B 站用户 ID（DedeUserID）。</summary>
        public string DedeUserID { get; set; } = string.Empty;

        /// <summary>刷新令牌，用于登录态续期。</summary>
        public string RefreshToken { get; set; } = string.Empty;

        /// <summary>登录完成时间（本地时间）。</summary>
        public DateTime LoginTime { get; set; } = DateTime.Now;

        /// <summary>本次登录使用的设备指纹。</summary>
        public DeviceInfo DeviceInfo { get; set; } = new DeviceInfo();

        /// <summary>登录后拉取到的用户信息快照，便于实时传递给界面。</summary>
        public Dictionary<string, object> UserInfo { get; set; } = new Dictionary<string, object>();
    }
}