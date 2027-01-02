/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.Internal.Json
 * 文件名：YnBoolConverter
 * 描述：宽松布尔转换器（读 "y"/"n"，写 true/false）
 *----------------------------------------------------------------*/

using Newtonsoft.Json;

namespace HaiTang.Library.Api2018k.Internal.Json
{
    /// <summary>
    /// 布尔转换器：读取时兼容 <c>"y"/"n"</c>、<c>true/false</c>、<c>1/0</c> 等形态，
    /// 写入时只输出 <c>true</c> / <c>false</c>。
    /// </summary>
    /// <remarks>读取永不抛异常：无法识别的值降级为 <c>false</c> 并记录告警。</remarks>
    internal sealed class YnBoolConverter : JsonConverter<bool>
    {
        /// <inheritdoc/>
        public override bool ReadJson(
            JsonReader reader,
            Type objectType,
            bool existingValue,
            bool hasExistingValue,
            JsonSerializer serializer)
        {
            switch (reader.TokenType)
            {
                case JsonToken.Null:
                case JsonToken.Undefined:
                case JsonToken.None:
                    return false;

                case JsonToken.Boolean:
                    return reader.Value is true;

                case JsonToken.Integer:
                case JsonToken.Float:
                    return FlexibleNumber.TryToInt64(reader.Value, out long number) && number != 0;

                case JsonToken.String:
                    string raw = reader.Value as string ?? string.Empty;
                    if (Tools.ToBoolean(raw, out bool parsed))
                    {
                        return parsed;
                    }

                    // 空串属服务端常见的"未设置"，不告警；只有非空脏值才记录
                    if (raw.Trim().Length > 0)
                    {
                        Log.Warn($"布尔字段返回了无法识别的值“{raw}”，已按 false 处理。");
                    }

                    return false;

                default:
                    Log.Warn($"布尔字段返回了不支持的 JSON 类型 {reader.TokenType}，已按 false 处理。");
                    return false;
            }
        }

        /// <inheritdoc/>
        public override void WriteJson(JsonWriter writer, bool value, JsonSerializer serializer)
        {
            writer.WriteValue(value);
        }
    }
}
