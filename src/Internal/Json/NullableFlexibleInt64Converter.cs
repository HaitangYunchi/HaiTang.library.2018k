/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.Internal.Json
 * 文件名：NullableFlexibleInt64Converter
 * 描述：long? 转换器（空串 / null → null）
 *----------------------------------------------------------------*/

using Newtonsoft.Json;

namespace HaiTang.Library.Api2018k.Internal.Json
{
    /// <summary>
    /// <see cref="Nullable{T}"/>（long）转换器：读取时空串与 null 归一为 <c>null</c>，
    /// 数字字符串（<c>"1728546641290"</c>）正常解析；写入时输出数字或 <c>null</c>。
    /// </summary>
    /// <remarks>
    /// 典型用途：卡密到期时间戳（<c>endTime</c>），
    /// 服务端对未激活卡密写入空字符串，此时应保持 <c>null</c>（未到期 / 永久）语义。
    /// </remarks>
    internal sealed class NullableFlexibleInt64Converter : JsonConverter<long?>
    {
        /// <inheritdoc/>
        public override long? ReadJson(
            JsonReader reader,
            Type objectType,
            long? existingValue,
            bool hasExistingValue,
            JsonSerializer serializer)
        {
            if (FlexibleNumber.TryToInt64(reader.Value, out long value))
            {
                return value;
            }

            FlexibleInt32Converter.WarnIfDirty(reader);
            return null;
        }

        /// <inheritdoc/>
        public override void WriteJson(JsonWriter writer, long? value, JsonSerializer serializer)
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
