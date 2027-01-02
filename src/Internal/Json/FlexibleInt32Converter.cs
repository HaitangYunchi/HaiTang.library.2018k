/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.Internal.Json
 * 文件名：FlexibleInt32Converter
 * 描述：int 转换器（读 "30"，写数字）
 *----------------------------------------------------------------*/

using Newtonsoft.Json;

namespace HaiTang.Library.Api2018k.Internal.Json
{
    /// <summary>
    /// <see cref="int"/> 转换器：读取时兼容数字与数字字符串（<c>"30"</c> → 30），
    /// 写入时只输出数字。
    /// </summary>
    /// <remarks>
    /// 读取永不抛异常：空串、null、非法值一律降级为 <c>0</c>；
    /// 空串属于服务端常见的"未设置"形态，不记录告警，只有非空脏值才告警。
    /// </remarks>
    internal sealed class FlexibleInt32Converter : JsonConverter<int>
    {
        /// <inheritdoc/>
        public override int ReadJson(
            JsonReader reader,
            Type objectType,
            int existingValue,
            bool hasExistingValue,
            JsonSerializer serializer)
        {
            if (FlexibleNumber.TryToInt32(reader.Value, out int value))
            {
                return value;
            }

            WarnIfDirty(reader);
            return 0;
        }

        /// <inheritdoc/>
        public override void WriteJson(JsonWriter writer, int value, JsonSerializer serializer)
        {
            writer.WriteValue(value);
        }

        /// <summary>
        /// 对非空且无法解析的原始值记录告警，便于排查服务端字段变更。
        /// </summary>
        /// <param name="reader">当前读取器</param>
        internal static void WarnIfDirty(JsonReader reader)
        {
            if (reader.TokenType is JsonToken.Null or JsonToken.Undefined or JsonToken.None)
            {
                return;
            }

            string raw = reader.Value?.ToString() ?? string.Empty;
            if (raw.Trim().Length == 0)
            {
                return;
            }

            Log.Warn($"数值字段返回了无法识别的值“{raw}”，已降级为默认值。");
        }
    }
}
