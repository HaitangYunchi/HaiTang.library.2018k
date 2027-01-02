/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.Internal.Json
 * 文件名：FlexibleInt64Converter
 * 描述：long 转换器（读字符串时间戳，写数字）
 *----------------------------------------------------------------*/

using Newtonsoft.Json;

namespace HaiTang.Library.Api2018k.Internal.Json
{
    /// <summary>
    /// <see cref="long"/> 转换器：读取时兼容数字与数字字符串
    /// （<c>"1728546641290"</c> → 1728546641290），写入时只输出数字。
    /// </summary>
    /// <remarks>读取永不抛异常：空串、null、非法值一律降级为 <c>0</c>。</remarks>
    internal sealed class FlexibleInt64Converter : JsonConverter<long>
    {
        /// <inheritdoc/>
        public override long ReadJson(
            JsonReader reader,
            Type objectType,
            long existingValue,
            bool hasExistingValue,
            JsonSerializer serializer)
        {
            if (FlexibleNumber.TryToInt64(reader.Value, out long value))
            {
                return value;
            }

            FlexibleInt32Converter.WarnIfDirty(reader);
            return 0L;
        }

        /// <inheritdoc/>
        public override void WriteJson(JsonWriter writer, long value, JsonSerializer serializer)
        {
            writer.WriteValue(value);
        }
    }
}
