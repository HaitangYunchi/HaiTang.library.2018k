/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.Internal.Json
 * 文件名：BlackWhiteTypeConverter
 * 描述：黑白名单类型枚举转换器（"white" / "black"）
 *----------------------------------------------------------------*/

using HaiTang.Library.Api2018k.SDK;
using Newtonsoft.Json;

namespace HaiTang.Library.Api2018k.Internal.Json
{
    /// <summary>
    /// 黑白名单类型转换器：把服务端的 <c>"white"</c> / <c>"black"</c> 映射为
    /// <see cref="BlackWhiteType"/> 枚举，写入时再还原为小写字符串（仅请求载荷使用）。
    /// </summary>
    /// <remarks>读取永不抛异常：无法识别的值降级为 <see cref="BlackWhiteType.White"/> 并记录告警。</remarks>
    internal sealed class BlackWhiteTypeConverter : JsonConverter<BlackWhiteType>
    {
        /// <inheritdoc/>
        public override BlackWhiteType ReadJson(
            JsonReader reader,
            Type objectType,
            BlackWhiteType existingValue,
            bool hasExistingValue,
            JsonSerializer serializer)
        {
            if (reader.TokenType is JsonToken.String)
            {
                string raw = (reader.Value as string ?? string.Empty).Trim();
                if (raw.Length == 0)
                {
                    return BlackWhiteType.White;
                }

                if (string.Equals(raw, "white", StringComparison.OrdinalIgnoreCase))
                {
                    return BlackWhiteType.White;
                }

                if (string.Equals(raw, "black", StringComparison.OrdinalIgnoreCase))
                {
                    return BlackWhiteType.Black;
                }

                Log.Warn($"黑白名单类型返回了无法识别的值“{raw}”，已按 white 处理。");
                return BlackWhiteType.White;
            }

            if (reader.TokenType is JsonToken.Null or JsonToken.Undefined or JsonToken.None)
            {
                return BlackWhiteType.White;
            }

            Log.Warn($"黑白名单类型返回了不支持的 JSON 类型 {reader.TokenType}，已按 white 处理。");
            return BlackWhiteType.White;
        }

        /// <inheritdoc/>
        public override void WriteJson(JsonWriter writer, BlackWhiteType value, JsonSerializer serializer)
        {
            writer.WriteValue(value == BlackWhiteType.Black ? "black" : "white");
        }
    }
}
