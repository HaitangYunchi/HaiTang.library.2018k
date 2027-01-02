/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.Internal.Models
 * 文件名：ModelMapper
 * 描述：传输层 DTO ↔ 公开模型 / 请求载荷 的唯一转换入口
 *----------------------------------------------------------------*/

using HaiTang.Library.Api2018k.Internal.Json;
using HaiTang.Library.Api2018k.Models;
using HaiTang.Library.Api2018k.SDK;

namespace HaiTang.Library.Api2018k.Internal.Models
{
    /// <summary>
    /// 传输层 DTO 与公开模型之间的映射器。
    /// <para>入方向：携带 <c>"y"/"n"</c>、数字字符串的 DTO → 强类型公开模型；</para>
    /// <para>出方向：公开模型 → 服务端能识别的载荷（<c>"y"/"n"</c>、<c>"white"/"black"</c>）。</para>
    /// </summary>
    internal static class ModelMapper
    {
        /// <summary>
        /// 永久有效的时间戳（2100-01-01 00:00:00 UTC），与 <c>/v3</c> 服务端常量保持一致。
        /// </summary>
        private const long PermanentTimestamp = 7258089599000L;

        /// <summary>
        /// 把 <c>/v3/obtainSoftware</c> 解密后的 DTO 映射为公开模型 <see cref="Mysoft"/>。
        /// </summary>
        /// <param name="source">解密后的软件配置 DTO，可为 null</param>
        /// <returns>强类型软件配置；<paramref name="source"/> 为 null 时返回空对象</returns>
        /// <remarks>
        /// 服务端约定：<c>isItEffective=y</c> 且 <c>expirationDate</c> 为空串表示永久有效，
        /// 且此时天/时/分三项均空，按 99999 天处理（既有行为，保持不变）。
        /// </remarks>
        internal static Mysoft ToMysoft(Json2018K? source)
        {
            if (source is null)
            {
                return new Mysoft();
            }

            Tools.ToBoolean(source.isItEffective, out bool isItEffective);

            long expirationDate;
            if (isItEffective && string.IsNullOrEmpty(source.expirationDate))
            {
                expirationDate = PermanentTimestamp;
            }
            else
            {
                FlexibleNumber.TryToInt64(source.expirationDate, out expirationDate);
            }

            int days;
            int hours;
            int minutes;
            if (isItEffective
                && string.IsNullOrEmpty(source.numberOfDays)
                && string.IsNullOrEmpty(source.numberOfHours)
                && string.IsNullOrEmpty(source.numberOfMinutes))
            {
                days = 99999;
                hours = 0;
                minutes = 0;
            }
            else
            {
                FlexibleNumber.TryToInt32(source.numberOfDays, out days);
                FlexibleNumber.TryToInt32(source.numberOfHours, out hours);
                FlexibleNumber.TryToInt32(source.numberOfMinutes, out minutes);
            }

            Tools.ToBoolean(source.mandatoryUpdate, out bool mandatoryUpdate);
            FlexibleNumber.TryToInt32(source.numberOfVisits, out int visits);
            FlexibleNumber.TryToInt64(source.timeStamp, out long timeStamp);

            return new Mysoft
            {
                author = source.user ?? string.Empty,
                softwareMd5 = source.softwareMd5 ?? string.Empty,
                softwareName = source.softwareName ?? string.Empty,
                softwareId = source.softwareId ?? string.Empty,
                versionNumber = source.versionNumber ?? string.Empty,
                mandatoryUpdate = mandatoryUpdate,
                numberOfVisits = visits,
                miniVersion = source.miniVersion ?? string.Empty,
                timeStamp = timeStamp,
                networkVerificationId = source.networkVerificationId ?? string.Empty,
                isItEffective = isItEffective,
                numberOfDays = days,
                numberOfHours = hours,
                numberOfMinutes = minutes,
                networkVerificationRemarks = source.networkVerificationRemarks ?? string.Empty,
                expirationDate = expirationDate,
                downloadLink = source.downloadLink ?? string.Empty,
                notice = source.notice ?? string.Empty,
                versionInformation = source.versionInformation ?? string.Empty,
                bilibiliLink = "https://space.bilibili.com/3493128132626725"
            };
        }

        /// <summary>
        /// 把公开模型云变量转换为服务端请求载荷（<c>Enabled</c> → <c>"y"/"n"</c>）。
        /// </summary>
        /// <param name="variables">云变量集合</param>
        internal static List<CloudVariablePayload> ToPayloads(IEnumerable<CloudVariable> variables)
        {
            var payloads = new List<CloudVariablePayload>();
            foreach (CloudVariable item in variables)
            {
                payloads.Add(new CloudVariablePayload
                {
                    Key = item.Key ?? string.Empty,
                    Value = item.Value ?? string.Empty,
                    Status = item.Enabled ? "y" : "n",
                    SoftwareId = item.SoftwareId ?? string.Empty
                });
            }

            return payloads;
        }

        /// <summary>
        /// 把公开模型黑白名单转换为服务端请求载荷（枚举 → <c>"white"/"black"</c>）。
        /// </summary>
        /// <param name="items">黑白名单集合</param>
        internal static List<BlackWhiteItemPayload> ToPayloads(IEnumerable<BlackWhiteItem> items)
        {
            var payloads = new List<BlackWhiteItemPayload>();
            foreach (BlackWhiteItem item in items)
            {
                payloads.Add(new BlackWhiteItemPayload
                {
                    Type = item.Type == BlackWhiteType.Black ? "black" : "white",
                    Value = item.Value ?? string.Empty,
                    Remark = item.Remark,
                    SoftwareId = item.SoftwareId ?? string.Empty
                });
            }

            return payloads;
        }
    }
}
