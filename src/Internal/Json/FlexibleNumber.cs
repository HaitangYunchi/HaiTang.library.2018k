/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.Internal.Json
 * 文件名：FlexibleNumber
 * 描述：宽松数值解析（数字、数字字符串、布尔、空串统一归一）
 *----------------------------------------------------------------*/

using System.Globalization;

namespace HaiTang.Library.Api2018k.Internal.Json
{
    /// <summary>
    /// 宽松数值解析助手。
    /// <para>服务端同一字段可能返回数字、数字字符串、空字符串或 null，
    /// 四个数值转换器共用本类完成归一化，避免各自重复实现。</para>
    /// <para>本类任何情况下都不抛异常：无法解析时返回 <c>false</c>，由调用方降级为默认值。</para>
    /// </summary>
    internal static class FlexibleNumber
    {
        /// <summary>
        /// 尝试把原始值解析为 <see cref="long"/>。
        /// </summary>
        /// <param name="raw">JSON 读取到的原始值（<see cref="Newtonsoft.Json.JsonReader.Value"/>）</param>
        /// <param name="value">解析结果</param>
        /// <returns>解析成功返回 true；null、空串、空格串与非法值返回 false</returns>
        internal static bool TryToInt64(object? raw, out long value)
        {
            value = 0L;

            switch (raw)
            {
                case null:
                    return false;
                case long l:
                    value = l;
                    return true;
                case int i:
                    value = i;
                    return true;
                case short s:
                    value = s;
                    return true;
                case byte b:
                    value = b;
                    return true;
                case decimal m when m >= long.MinValue && m <= long.MaxValue:
                    value = (long)m;
                    return true;
                case double d when !double.IsNaN(d) && d >= long.MinValue && d <= long.MaxValue:
                    value = (long)d;
                    return true;
                case float f when !float.IsNaN(f) && f >= long.MinValue && f <= long.MaxValue:
                    value = (long)f;
                    return true;
                case bool boolean:
                    value = boolean ? 1L : 0L;
                    return true;
                case string text:
                    string trimmed = text.Trim();
                    if (trimmed.Length == 0)
                    {
                        return false;
                    }

                    return long.TryParse(
                        trimmed,
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out value);
                default:
                    return false;
            }
        }

        /// <summary>
        /// 尝试把原始值解析为 <see cref="int"/>。
        /// </summary>
        /// <param name="raw">JSON 读取到的原始值</param>
        /// <param name="value">解析结果</param>
        /// <returns>解析成功返回 true；null、空串、空格串、非法值与越界值返回 false</returns>
        internal static bool TryToInt32(object? raw, out int value)
        {
            value = 0;

            if (!TryToInt64(raw, out long parsed))
            {
                return false;
            }

            if (parsed < int.MinValue || parsed > int.MaxValue)
            {
                return false;
            }

            value = (int)parsed;
            return true;
        }
    }
}
