/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.Internal.Json
 * 文件名：NullableFlexibleInt32Converter
 * 描述：int? 转换器（空串 / null → null）
 *----------------------------------------------------------------*/

using Newtonsoft.Json;

namespace HaiTang.Library.Api2018k.Internal.Json
{
    /// <summary>
    /// <see cref="Nullable{T}"/>（int）转换器：读取时空串与 null 归一为 <c>null</c>，
    /// 数字字符串（<c>"3"</c> → 3）正常解析；写入时输出数字或 <c>null</c>。
    /// </summary>
    /// <remarks>
    /// 典型用途：卡密剩余换绑次数（<c>bindCount</c>），
    /// 服务端用 <c>null</c> 表示"不限次"，用数字表示剩余次数。
    /// </remarks>
    internal sealed class NullableFlexibleInt32Converter : JsonConverter<int?>
    {
        /// <inheritdoc/>
        public override int? ReadJson(
            JsonReader reader,
            Type objectType,
            int? existingValue,
            bool hasExistingValue,
            JsonSerializer serializer)
        {
            if (FlexibleNumber.TryToInt32(reader.Value, out int value))
            {
                return value;
            }

            FlexibleInt32Converter.WarnIfDirty(reader);
            return null;
        }

        /// <inheritdoc/>
        public override void WriteJson(JsonWriter writer, int? value, JsonSerializer serializer)
        {
            if (value.HasValue)
            {
                writer.WriteValue(value.Value);
            }
            else
            {
                writer.WriteNull();
            }
        }
    }
}
