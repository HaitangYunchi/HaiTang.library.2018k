/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.Internal.Json
 * 文件名：JsonSettings
 * 描述：统一序列化设置（数字 int/long、布尔 true/false，禁止 y/n 外泄）
 *----------------------------------------------------------------*/

using Newtonsoft.Json;

namespace HaiTang.Library.Api2018k.Internal.Json
{
    /// <summary>
    /// 统一 JSON 序列化设置。
    /// <para>所有 <c>JsonConvert.DeserializeObject&lt;T&gt;</c> / <c>SerializeObject</c> 调用点都必须显式传入
    /// <see cref="V3"/> 或 <see cref="Admin"/>，禁止修改 <c>JsonConvert.DefaultSettings</c>（会污染宿主进程）。</para>
    /// </summary>
    /// <remarks>
    /// 设置目标：服务端返回的 <c>"y"/"n"</c>、数字字符串、空串等脏数据在读取阶段归一为
    /// <c>bool</c> / <c>int</c> / <c>long</c>，公开模型与对外输出不再出现 <c>"y"</c>、<c>"n"</c> 与数字字符串。
    /// </remarks>
    internal static class JsonSettings
    {
        /// <summary>
        /// <c>/v3</c> 接口专用：解密后的明文 JSON 与加密载荷都走这套设置。
        /// </summary>
        internal static readonly JsonSerializerSettings V3 = Create();

        /// <summary>
        /// <c>/adm</c> 接口专用：服务端信封、模型与请求体都走这套设置。
        /// </summary>
        internal static readonly JsonSerializerSettings Admin = Create();

        /// <summary>
        /// 创建一套统一设置（每次调用返回独立实例，避免并发调用方互相覆盖 <c>Formatting</c>）。
        /// </summary>
        /// <param name="formatting">序列化缩进方式，默认不缩进</param>
        internal static JsonSerializerSettings Create(Formatting formatting = Formatting.None)
        {
            return new JsonSerializerSettings
            {
                Formatting = formatting,

                // 写方向：null 字段不下发（与既有 /adm 请求行为保持一致）
                NullValueHandling = NullValueHandling.Ignore,

                // 读方向：禁止把日期字符串自动转成 DateTime，否则 long 时间戳映射会被破坏
                DateParseHandling = DateParseHandling.None,

                // 不做全球化区域相关解析，避免不同系统区域导致数字解析差异
                Culture = System.Globalization.CultureInfo.InvariantCulture,

                Converters =
                {
                    new YnBoolConverter(),
                    new FlexibleInt32Converter(),
                    new FlexibleInt64Converter(),
                    new NullableFlexibleInt32Converter(),
                    new NullableFlexibleInt64Converter(),
                    new BlackWhiteTypeConverter()
                }
            };
        }
    }
}
