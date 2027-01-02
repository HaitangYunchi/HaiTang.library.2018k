/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.SDK
 * 文件名：AdminSdk.AuthCard
 * 描述：卡密管理（创建 / 列表 / 导出 / 删除 / 备注 / 换绑次数 / 解绑 / 分配）
 *----------------------------------------------------------------*/

namespace HaiTang.Library.Api2018k.SDK
{
    /// <summary>
    /// AdminSdk 卡密管理部分。
    /// </summary>
    public sealed partial class AdminSdk
    {
        /// <summary>
        /// 批量创建卡密。
        /// </summary>
        /// <param name="options">创建参数</param>
        /// <param name="ct">取消令牌</param>
        /// <returns>新创建的卡密编号列表（服务端 data 为字符串数组）</returns>
        /// <remarks>
        /// 服务端要求账号具备 <c>authCreate</c> 权限，单次最多 100 个；
        /// <see cref="CreateAuthCardOptions.Day"/>、<see cref="CreateAuthCardOptions.Hour"/>、
        /// <see cref="CreateAuthCardOptions.Minute"/> 全为 0 表示创建永久卡密。
        /// </remarks>
        public async Task<AdminApiResult<List<string>>> CreateAuthCardsAsync(
            CreateAuthCardOptions options,
            CancellationToken ct = default)
        {
            if (options is null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (string.IsNullOrWhiteSpace(options.SoftwareId))
            {
                throw new ArgumentException("软件实例 ID 不能为空。", nameof(options));
            }

            if (options.Count is < 1 or > 100)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(options), options.Count, "创建数量必须在 1~100 之间。");
            }

            if (options.Day < 0 || options.Hour < 0 || options.Minute < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(options), "有效天数、小时、分钟均不能为负数。");
            }

            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new
            {
                softwareId = options.SoftwareId,
                day = options.Day,
                hour = options.Hour,
                minute = options.Minute,
                createNumber = options.Count,
                remark = options.Remark,
                bindCount = options.BindCount
            };

            AdminEnvelope envelope = await _transport.PostAsync("createAuth", body, ct).ConfigureAwait(false);
            return MapList<string>(envelope);
        }

        /// <summary>
        /// 分页查询卡密。
        /// </summary>
        /// <param name="query">查询条件</param>
        /// <param name="ct">取消令牌</param>
        /// <remarks>
        /// 服务端对 <c>status=true</c> 追加"未过期或永久"条件，
        /// <see cref="AuthCardQuery.QueryExpired"/> 为 true 时按 <c>endTime &lt; 当前时间</c> 返回已过期卡密。
        /// </remarks>
        public async Task<AdminApiResult<AdminPageResult<AuthCardInfo>>> GetAuthCardListAsync(
            AuthCardQuery query,
            CancellationToken ct = default)
        {
            if (query is null)
            {
                throw new ArgumentNullException(nameof(query));
            }

            int pageNum = query.PageNum;
            int limit = query.Limit;
            NormalizePaging(ref pageNum, ref limit);
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new
            {
                page = new { pageNum, limit, count = 0 },
                softwareId = query.SoftwareId,
                status = ResolveStatusFilter(query),
                timeType = query.TimeValue.HasValue ? query.TimeType ?? "day" : null,
                timeValue = query.TimeValue,
                authId = query.AuthId,
                macid = query.MachineCode,
                remark = query.Remark,
                assignStatus = query.AssignStatus,
                agent = query.Agent
            };

            AdminEnvelope envelope = await _transport.PostAsync("authList", body, ct).ConfigureAwait(false);
            AdminPageResult<AuthCardInfo> page = MapPage<AuthCardInfo>(envelope);

            return new AdminApiResult<AdminPageResult<AuthCardInfo>>
            {
                Success = envelope.Success,
                Code = envelope.Code,
                Message = envelope.Message,
                Data = envelope.Success ? page : null
            };
        }

        /// <summary>
        /// 导出符合条件的全部卡密（服务端一次性返回，不分页）。
        /// </summary>
        /// <param name="query">查询条件</param>
        /// <param name="ct">取消令牌</param>
        /// <remarks>
        /// 服务端导出接口只支持按 <c>day</c> 过滤时长，也不支持"仅已过期"筛选：
        /// 小时/分钟、分配状态、<see cref="AuthCardQuery.QueryExpired"/> 条件均会被忽略。
        /// 数据量大时请注意内存占用。
        /// </remarks>
        public async Task<AdminApiResult<List<AuthCardInfo>>> ExportAuthCardsAsync(
            AuthCardQuery query,
            CancellationToken ct = default)
        {
            if (query is null)
            {
                throw new ArgumentNullException(nameof(query));
            }

            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new
            {
                softwareId = query.SoftwareId,
                remark = query.Remark,
                status = ResolveExportStatus(query),
                day = ResolveExportDay(query),
                authId = query.AuthId,
                macid = query.MachineCode
            };

            AdminEnvelope envelope = await _transport.PostAsync("exportTable", body, ct).ConfigureAwait(false);
            return MapList<AuthCardInfo>(envelope);
        }

        /// <summary>
        /// 删除单个卡密。
        /// </summary>
        /// <param name="authId">卡密编号</param>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<bool>> DeleteAuthCardAsync(
            string authId,
            CancellationToken ct = default)
        {
            ValidateAuthId(authId);
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new { authId };
            AdminEnvelope envelope = await _transport.PostAsync("delAuth", body, ct).ConfigureAwait(false);
            AdminApiResult<bool> result = MapBoolean(envelope);

            if (!result.Success || !_options.VerifyWriteOperations)
            {
                return result;
            }

            AuthCardInfo? card = await FindAuthCardAsync(authId, ct).ConfigureAwait(false);
            bool gone = card is null;

            return new AdminApiResult<bool>
            {
                Success = gone,
                Code = result.Code,
                Message = gone ? result.Message : "服务端返回成功，但卡密仍然存在（可能无删除权限）。",
                Data = gone,
                RawData = result.RawData,
                Verified = true
            };
        }

        /// <summary>
        /// 批量删除卡密。
        /// </summary>
        /// <param name="authIds">卡密编号集合</param>
        /// <param name="ct">取消令牌</param>
        /// <remarks>开启写操作复查时，只复查首个编号是否已消失。</remarks>
        public async Task<AdminApiResult<bool>> BatchDeleteAuthCardsAsync(
            IEnumerable<string> authIds,
            CancellationToken ct = default)
        {
            if (authIds is null)
            {
                throw new ArgumentNullException(nameof(authIds));
            }

            List<string> ids = authIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (ids.Count == 0)
            {
                throw new ArgumentException("卡密编号列表不能为空。", nameof(authIds));
            }

            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new { list = ids };
            AdminEnvelope envelope = await _transport.PostAsync("batchDelAuth", body, ct).ConfigureAwait(false);
            AdminApiResult<bool> result = MapBoolean(envelope);

            if (!result.Success || !_options.VerifyWriteOperations)
            {
                return result;
            }

            AuthCardInfo? card = await FindAuthCardAsync(ids[0], ct).ConfigureAwait(false);
            bool gone = card is null;

            return new AdminApiResult<bool>
            {
                Success = gone,
                Code = result.Code,
                Message = gone
                    ? result.Message
                    : $"服务端返回成功，但卡密 {ids[0]} 仍然存在（可能无删除权限）。",
                Data = gone,
                RawData = result.RawData,
                Verified = true
            };
        }

        /// <summary>
        /// 修改卡密备注。
        /// </summary>
        /// <param name="authId">卡密编号</param>
        /// <param name="remark">新备注</param>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<bool>> UpdateAuthCardRemarkAsync(
            string authId,
            string remark,
            CancellationToken ct = default)
        {
            ValidateAuthId(authId);
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new { authId, remark };
            AdminEnvelope envelope = await _transport.PostAsync("updateAuthRemark", body, ct)
                .ConfigureAwait(false);
            AdminApiResult<bool> result = MapBoolean(envelope);

            if (!result.Success || !_options.VerifyWriteOperations)
            {
                return result;
            }

            AuthCardInfo? card = await FindAuthCardAsync(authId, ct).ConfigureAwait(false);
            bool matched = card is not null && string.Equals(card.Remark, remark, StringComparison.Ordinal);

            return new AdminApiResult<bool>
            {
                Success = matched,
                Code = result.Code,
                Message = matched ? result.Message : "服务端返回成功，但复查发现备注未生效。",
                Data = matched,
                RawData = result.RawData,
                Verified = true
            };
        }

        /// <summary>
        /// 修改卡密的剩余换绑次数。
        /// </summary>
        /// <param name="authId">卡密编号</param>
        /// <param name="bindCount">剩余次数，null 表示不限制</param>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<bool>> UpdateAuthCardBindCountAsync(
            string authId,
            int? bindCount,
            CancellationToken ct = default)
        {
            ValidateAuthId(authId);
            if (bindCount is < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bindCount), bindCount, "剩余换绑次数不能为负数。");
            }

            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new { authId, bindCount };
            AdminEnvelope envelope = await _transport.PostAsync("editAuth", body, ct).ConfigureAwait(false);
            AdminApiResult<bool> result = MapBoolean(envelope);

            if (!result.Success || !_options.VerifyWriteOperations)
            {
                return result;
            }

            AuthCardInfo? card = await FindAuthCardAsync(authId, ct).ConfigureAwait(false);
            bool matched = card is not null && card.BindCount == bindCount;

            return new AdminApiResult<bool>
            {
                Success = matched,
                Code = result.Code,
                Message = matched ? result.Message : "服务端返回成功，但复查发现换绑次数未生效。",
                Data = matched,
                RawData = result.RawData,
                Verified = true
            };
        }

        /// <summary>
        /// 强制解绑卡密的机器码。
        /// </summary>
        /// <param name="authId">卡密编号</param>
        /// <param name="machineCode">指定的机器码，null 表示清空绑定</param>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<bool>> CommitUnbindAsync(
            string authId,
            string? machineCode = null,
            CancellationToken ct = default)
        {
            ValidateAuthId(authId);
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new { authId, macid = machineCode };
            AdminEnvelope envelope = await _transport.PostAsync("commitUnBind", body, ct)
                .ConfigureAwait(false);
            AdminApiResult<bool> result = MapBoolean(envelope);

            if (!result.Success || !_options.VerifyWriteOperations)
            {
                return result;
            }

            AuthCardInfo? card = await FindAuthCardAsync(authId, ct).ConfigureAwait(false);
            bool matched = card is not null &&
                           string.Equals(card.MachineCode ?? string.Empty, machineCode ?? string.Empty,
                               StringComparison.Ordinal);

            return new AdminApiResult<bool>
            {
                Success = matched,
                Code = result.Code,
                Message = matched ? result.Message : "服务端返回成功，但复查发现机器码未变更。",
                Data = matched,
                RawData = result.RawData,
                Verified = true
            };
        }

        /// <summary>
        /// 把卡密分配给指定子账户。
        /// </summary>
        /// <param name="authIds">卡密编号集合</param>
        /// <param name="subUserName">子账户名（必须是当前账号的子账户）</param>
        /// <param name="ct">取消令牌</param>
        /// <returns><see cref="AdminApiResult{T}.Data"/> 为服务端提示文本，如"成功分配3个卡密"</returns>
        public async Task<AdminApiResult<string>> AssignAuthCardsToSubUserAsync(
            IEnumerable<string> authIds,
            string subUserName,
            CancellationToken ct = default)
        {
            if (authIds is null)
            {
                throw new ArgumentNullException(nameof(authIds));
            }

            List<string> ids = authIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (ids.Count == 0)
            {
                throw new ArgumentException("卡密编号列表不能为空。", nameof(authIds));
            }

            if (string.IsNullOrWhiteSpace(subUserName))
            {
                throw new ArgumentException("子账户名不能为空。", nameof(subUserName));
            }

            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new { authIds = ids, subUserName };
            AdminEnvelope envelope = await _transport.PostAsync("assignAuthToSubUser", body, ct)
                .ConfigureAwait(false);

            return MapObject<string>(envelope);
        }

        /// <summary>
        /// 按编号查询单个卡密，不存在或无权查看时返回 null。
        /// </summary>
        private async Task<AuthCardInfo?> FindAuthCardAsync(string authId, CancellationToken ct)
        {
            var body = new
            {
                page = new { pageNum = 1, limit = 1, count = 0 },
                softwareId = (string?)null,
                status = (object?)null,
                timeType = (string?)null,
                timeValue = (int?)null,
                authId,
                macid = (string?)null,
                remark = (string?)null,
                assignStatus = (bool?)null,
                agent = (string?)null
            };

            AdminEnvelope envelope = await _transport.PostAsync("authList", body, ct).ConfigureAwait(false);
            AdminPageResult<AuthCardInfo> page = MapPage<AuthCardInfo>(envelope);
            return page.List.FirstOrDefault();
        }

        /// <summary>
        /// 解析状态筛选值：已过期优先，其次布尔状态，均未指定时返回 null。
        /// </summary>
        private static object? ResolveStatusFilter(AuthCardQuery query)
        {
            if (query.QueryExpired)
            {
                return "invalid";
            }

            return query.Status.HasValue ? query.Status.Value : null;
        }

        /// <summary>
        /// 导出接口只认布尔状态，"仅已过期"无法表达，故该场景不下发状态条件。
        /// </summary>
        private static bool? ResolveExportStatus(AuthCardQuery query)
        {
            return query.QueryExpired ? null : query.Status;
        }

        /// <summary>
        /// 导出接口只支持按天数过滤，小时/分钟条件无法表达。
        /// </summary>
        private static int? ResolveExportDay(AuthCardQuery query)
        {
            if (!query.TimeValue.HasValue)
            {
                return null;
            }

            return query.TimeType is null or "day" ? query.TimeValue : null;
        }

        /// <summary>
        /// 校验卡密编号。
        /// </summary>
        private static void ValidateAuthId(string authId)
        {
            if (string.IsNullOrWhiteSpace(authId))
            {
                throw new ArgumentException("卡密编号不能为空。", nameof(authId));
            }
        }
    }
}
