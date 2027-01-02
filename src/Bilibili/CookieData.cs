/*----------------------------------------------------------------
 * 版权所有 (c) 2025 HaiTangYunchi  保留所有权利
 * CLR版本：4.0.30319.42000
 * 公司名称：HaiTangYunchi
 * 命名空间：HaiTang.library.bilibili
 * 唯一标识：e8c5ca74-bff6-4c9d-9cd6-0d09f90feca6
 * 文件名：CookieData
 * 
 * 创建者：海棠云螭
 * 电子邮箱：haitangyunchi@126.com
 * 创建时间：2025/9/30 0:21:00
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
    /// Cookie数据模型 - 添加设备信息支持
    /// </summary>
    public class CookieData
    {
        /// <summary>登录态 SESSDATA，请求 B 站接口时必需。</summary>
        public string SessData { get; set; } = string.Empty;

        /// <summary>CSRF 校验令牌 bili_jct。</summary>
        public string BiliJct { get; set; } = string.Empty;

        /// <summary>B 站用户 ID（DedeUserID），与 mid 等价。</summary>
        public string DedeUserID { get; set; } = string.Empty;

        /// <summary>刷新令牌，用于登录态续期。</summary>
        public string RefreshToken { get; set; } = string.Empty;

        /// <summary>凭据最近一次写入时间（本地时间）。</summary>
        public DateTime LastUpdate { get; set; } = DateTime.Now;

        /// <summary>凭据过期时间，默认写入后 1 个月。</summary>
        public DateTime ExpireTime { get; set; } = DateTime.Now.AddMonths(1);

        /// <summary>保存凭据时所使用的设备指纹，用于保持登录环境一致。</summary>
        public DeviceInfo DeviceInfo { get; set; } = new DeviceInfo();
    }
}