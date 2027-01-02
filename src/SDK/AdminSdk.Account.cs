/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.SDK
 * 文件名：AdminSdk.Account
 * 描述：账户族管理（子账户 / 云变量 / 黑白名单 / 客户 / 统计 / 消息 / 配置）
 *----------------------------------------------------------------*/

using HaiTang.Library.Api2018k.Internal.Json;
using HaiTang.Library.Api2018k.Internal.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HaiTang.Library.Api2018k.SDK
{
    /// <summary>
    /// AdminSdk 账户族管理部分。
    /// </summary>
    public sealed partial class AdminSdk
    {
        #region 子账户

        /// <summary>
        /// 创建子账户（代理）。
        /// </summary>
        /// <param name="user">子账户名，仅允许字母、数字、下划线，长度 4~32</param>
        /// <param name="password">密码，至少 6 个字符且不能含中文</param>
        /// <param name="email">邮箱</param>
        /// <param name="nick">昵称</param>
        /// <param name="softwareIds">可管理的软件 ID 列表，<c>["*"]</c> 表示全部</param>
        /// <param name="permissionTypes">权限类型列表，<c>["*"]</c> 表示全部</param>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<bool>> CreateSubUserAsync(
            string user,
            string password,
            string? email = null,
            string? nick = null,
            IEnumerable<string>? softwareIds = null,
            IEnumerable<string>? permissionTypes = null,
            CancellationToken ct = default)
        {
            ValidateNewUserName(user);
            ValidatePassword(password);
            ValidatePermissionTypes(permissionTypes, nameof(permissionTypes));
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new
            {
                user,
                password,
                email,
                nick,
                softwareIds = softwareIds?.ToList(),
                permissionTypes = permissionTypes?.ToList()
            };

            AdminEnvelope envelope = await _transport.PostAsync("createSubUser", body, ct).ConfigureAwait(false);
            return MapBoolean(envelope);
        }

        /// <summary>
        /// 更新子账户（密码留空表示不修改）。
        /// </summary>
        /// <param name="user">子账户名</param>
        /// <param name="password">新密码，null 表示不修改</param>
        /// <param name="email">邮箱</param>
        /// <param name="nick">昵称</param>
        /// <param name="softwareIds">软件 ID 列表</param>
        /// <param name="permissionTypes">权限类型列表</param>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<bool>> UpdateSubUserAsync(
            string user,
            string? password = null,
            string? email = null,
            string? nick = null,
            IEnumerable<string>? softwareIds = null,
            IEnumerable<string>? permissionTypes = null,
            CancellationToken ct = default)
        {
            ValidateSubUserName(user);
            if (!string.IsNullOrEmpty(password) && (password.Length < 6 || ContainsChinese(password)))
            {
                throw new ArgumentException("密码至少 6 个字符且不能包含中文。", nameof(password));
            }

            ValidatePermissionTypes(permissionTypes, nameof(permissionTypes));
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new
            {
                user,
                password,
                email,
                nick,
                softwareIds = softwareIds?.ToList(),
                permissionTypes = permissionTypes?.ToList()
            };

            AdminEnvelope envelope = await _transport.PostAsync("updateSubUser", body, ct).ConfigureAwait(false);
            return MapBoolean(envelope);
        }

        /// <summary>
        /// 删除子账户。
        /// </summary>
        /// <param name="user">子账户名</param>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<bool>> DeleteSubUserAsync(
            string user,
            CancellationToken ct = default)
        {
            ValidateSubUserName(user);
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new { user };
            AdminEnvelope envelope = await _transport.PostAsync("deleteSubUser", body, ct).ConfigureAwait(false);
            return MapBoolean(envelope);
        }

        /// <summary>
        /// 分页查询子账户列表。
        /// </summary>
        /// <param name="pageNum">页码，从 1 开始</param>
        /// <param name="limit">每页条数，1~100</param>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<SubUserPageResult>> GetSubUserListAsync(
            int pageNum = 1,
            int limit = 20,
            CancellationToken ct = default)
        {
            NormalizePaging(ref pageNum, ref limit);
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new { page = new { pageNum, limit, count = 0 } };
            AdminEnvelope envelope = await _transport.PostAsync("subUserList", body, ct).ConfigureAwait(false);
            AdminPageResult<SubUserInfo> page = MapPage<SubUserInfo>(envelope);

            return new AdminApiResult<SubUserPageResult>
            {
                Success = envelope.Success,
                Code = envelope.Code,
                Message = envelope.Message,
                Data = envelope.Success
                    ? new SubUserPageResult
                    {
                        List = page.List,
                        Count = page.Count,
                        PageNum = page.PageNum,
                        Limit = page.Limit,
                        OnlineCount = envelope.Data?["onlineCount"]?.Value<int?>() ?? 0
                    }
                    : null
            };
        }

        /// <summary>
        /// 查询单个子账户详情（不含密码）。
        /// </summary>
        /// <param name="user">子账户名</param>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<SubUserInfo>> GetSubUserInfoAsync(
            string user,
            CancellationToken ct = default)
        {
            ValidateSubUserName(user);
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new { user };
            AdminEnvelope envelope = await _transport.PostAsync("getSubUserInfo", body, ct).ConfigureAwait(false);
            return MapObject<SubUserInfo>(envelope);
        }

        /// <summary>
        /// 整体替换子账户的权限（软件范围 + 权限类型）。
        /// </summary>
        /// <param name="subUserName">子账户名</param>
        /// <param name="softwareIds">软件 ID 列表，<c>["*"]</c> 表示全部</param>
        /// <param name="permissionTypes">权限类型列表，<c>["*"]</c> 表示全部</param>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<bool>> UpdateSubUserPermissionAsync(
            string subUserName,
            IEnumerable<string>? softwareIds = null,
            IEnumerable<string>? permissionTypes = null,
            CancellationToken ct = default)
        {
            ValidateSubUserName(subUserName);
            ValidatePermissionTypes(permissionTypes, nameof(permissionTypes));
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new
            {
                subUserName,
                softwareIds = softwareIds?.ToList(),
                permissionTypes = permissionTypes?.ToList()
            };

            AdminEnvelope envelope = await _transport.PostAsync("updateSubUserPermission", body, ct)
                .ConfigureAwait(false);
            return MapBoolean(envelope);
        }

        /// <summary>
        /// 追加子账户可管理的软件 ID。
        /// </summary>
        /// <param name="subUserName">子账户名</param>
        /// <param name="softwareIds">要追加的软件 ID 集合</param>
        /// <param name="ct">取消令牌</param>
        public Task<AdminApiResult<bool>> AddSubUserSoftwareIdsAsync(
            string subUserName,
            IEnumerable<string> softwareIds,
            CancellationToken ct = default)
        {
            return ChangeSubUserIdsAsync("addSubUserSoftwareIds", subUserName, "softwareIds", softwareIds, ct);
        }

        /// <summary>
        /// 移除子账户可管理的软件 ID。
        /// </summary>
        /// <param name="subUserName">子账户名</param>
        /// <param name="softwareIds">要移除的软件 ID 集合</param>
        /// <param name="ct">取消令牌</param>
        public Task<AdminApiResult<bool>> RemoveSubUserSoftwareIdsAsync(
            string subUserName,
            IEnumerable<string> softwareIds,
            CancellationToken ct = default)
        {
            return ChangeSubUserIdsAsync("removeSubUserSoftwareIds", subUserName, "softwareIds", softwareIds, ct);
        }

        /// <summary>
        /// 追加子账户的权限类型。
        /// </summary>
        /// <param name="subUserName">子账户名</param>
        /// <param name="permissionTypes">要追加的权限类型集合</param>
        /// <param name="ct">取消令牌</param>
        public Task<AdminApiResult<bool>> AddSubUserPermissionTypesAsync(
            string subUserName,
            IEnumerable<string> permissionTypes,
            CancellationToken ct = default)
        {
            return ChangeSubUserIdsAsync(
                "addSubUserPermissionTypes", subUserName, "permissionTypes", permissionTypes, ct);
        }

        /// <summary>
        /// 移除子账户的权限类型。
        /// </summary>
        /// <param name="subUserName">子账户名</param>
        /// <param name="permissionTypes">要移除的权限类型集合</param>
        /// <param name="ct">取消令牌</param>
        public Task<AdminApiResult<bool>> RemoveSubUserPermissionTypesAsync(
            string subUserName,
            IEnumerable<string> permissionTypes,
            CancellationToken ct = default)
        {
            return ChangeSubUserIdsAsync(
                "removeSubUserPermissionTypes", subUserName, "permissionTypes", permissionTypes, ct);
        }

        #endregion

        #region 云变量

        /// <summary>
        /// 获取云变量列表。服务端以 JSON 字符串存储，本方法已自动反序列化。
        /// </summary>
        /// <param name="ct">取消令牌</param>
        /// <returns>无数据时返回空列表</returns>
        public async Task<AdminApiResult<List<CloudVariable>>> GetCloudVariablesAsync(
            CancellationToken ct = default)
        {
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            AdminEnvelope envelope = await _transport.PostAsync("cloudVariablesList", null, ct).ConfigureAwait(false);

            List<CloudVariable> list = new();
            if (envelope.Success)
            {
                string? raw = envelope.Data?["variables"]?.Value<string>();
                if (!string.IsNullOrWhiteSpace(raw))
                {
                    try
                    {
                        list = JsonConvert.DeserializeObject<List<CloudVariable>>(raw, JsonSettings.Admin)
                               ?? new List<CloudVariable>();
                    }
                    catch (Exception ex)
                    {
                        throw new AdminApiException(
                            AdminApiErrorKind.Serialization,
                            "云变量数据解析失败。", "cloudVariablesList", null, null, ex);
                    }
                }
            }

            return new AdminApiResult<List<CloudVariable>>
            {
                Success = envelope.Success,
                Code = envelope.Code,
                Message = envelope.Message,
                Data = list
            };
        }

        /// <summary>
        /// 保存云变量（整体覆盖）。
        /// </summary>
        /// <param name="variables">云变量集合</param>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<bool>> SaveCloudVariablesAsync(
            IEnumerable<CloudVariable> variables,
            CancellationToken ct = default)
        {
            if (variables is null)
            {
                throw new ArgumentNullException(nameof(variables));
            }

            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            // 公开模型为 bool Enabled，服务端要求 "status":"y"/"n"，故先转请求载荷
            var body = new { variables = ModelMapper.ToPayloads(variables) };
            AdminEnvelope envelope = await _transport.PostAsync("saveCloudVariables", body, ct).ConfigureAwait(false);
            return MapBoolean(envelope);
        }

        /// <summary>
        /// 按软件实例读取云变量（实例维度）。
        /// <para>返回「该实例的变量 + 全局变量」，语义与终端 <c>/v3/getCloudVariables</c> 一致。</para>
        /// </summary>
        /// <param name="softwareId">软件实例 ID，不能为空</param>
        /// <param name="includeGlobal">是否包含 <see cref="CloudVariable.SoftwareId"/> 为空的全局变量，默认 true</param>
        /// <param name="onlyEnabled">是否只返回 <see cref="CloudVariable.Enabled"/> 为 true 的启用项，默认 false</param>
        /// <param name="ct">取消令牌</param>
        /// <remarks>服务端没有按实例查询的接口，本方法在整账号数据上做本地筛选，不产生额外请求。</remarks>
        public async Task<AdminApiResult<List<CloudVariable>>> GetCloudVariablesAsync(
            string softwareId,
            bool includeGlobal = true,
            bool onlyEnabled = false,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(softwareId))
            {
                throw new ArgumentException("软件实例 ID 不能为空。", nameof(softwareId));
            }

            AdminApiResult<List<CloudVariable>> all = await GetCloudVariablesAsync(ct).ConfigureAwait(false);
            if (!all.Success)
            {
                return all;
            }

            IEnumerable<CloudVariable> filtered = (all.Data ?? new List<CloudVariable>())
                .Where(v => (includeGlobal && string.IsNullOrEmpty(v.SoftwareId)) ||
                            string.Equals(v.SoftwareId, softwareId, StringComparison.Ordinal));

            if (onlyEnabled)
            {
                filtered = filtered.Where(v => v.Enabled);
            }

            return new AdminApiResult<List<CloudVariable>>
            {
                Success = true,
                Code = all.Code,
                Message = all.Message,
                Data = filtered.ToList(),
                RawData = all.RawData
            };
        }

        /// <summary>
        /// 按软件实例保存云变量（只替换该实例的变量，其余实例与全局变量原样保留）。
        /// </summary>
        /// <param name="softwareId">软件实例 ID，写入的每一项都会被强制归属到该实例</param>
        /// <param name="variables">该实例的完整变量列表（同名重复会抛异常）</param>
        /// <param name="ct">取消令牌</param>
        /// <remarks>
        /// 内部执行"读取整账号 → 剔除该实例旧项 → 追加新项 → 整体覆盖"，
        /// 读取失败时会直接取消写入，避免把不完整数据覆盖到服务端。
        /// </remarks>
        public async Task<AdminApiResult<bool>> SaveCloudVariablesAsync(
            string softwareId,
            IEnumerable<CloudVariable> variables,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(softwareId))
            {
                throw new ArgumentException("软件实例 ID 不能为空。", nameof(softwareId));
            }

            if (variables is null)
            {
                throw new ArgumentNullException(nameof(variables));
            }

            List<CloudVariable> target = variables.Select(v => new CloudVariable
            {
                Key = (v.Key ?? string.Empty).Trim(),
                Value = v.Value ?? string.Empty,
                Enabled = v.Enabled,
                SoftwareId = softwareId
            }).ToList();

            if (target.Any(v => v.Key.Length == 0))
            {
                throw new ArgumentException("云变量名称不能为空。", nameof(variables));
            }

            if (target.Select(v => v.Key).Distinct(StringComparer.Ordinal).Count() != target.Count)
            {
                throw new ArgumentException("同一软件实例下的云变量名称不能重复。", nameof(variables));
            }

            await EnsureSoftwareExistsAsync(softwareId, ct).ConfigureAwait(false);

            AdminApiResult<List<CloudVariable>> current = await GetCloudVariablesAsync(ct).ConfigureAwait(false);
            if (!current.Success)
            {
                return Failure<bool>(current, "读取现有云变量失败，已取消写入");
            }

            List<CloudVariable> merged = (current.Data ?? new List<CloudVariable>())
                .Where(v => !string.Equals(v.SoftwareId, softwareId, StringComparison.Ordinal))
                .ToList();
            merged.AddRange(target);

            AdminApiResult<bool> saved = await SaveCloudVariablesAsync(merged, ct).ConfigureAwait(false);
            if (!saved.Success || !_options.VerifyWriteOperations)
            {
                return saved;
            }

            AdminApiResult<List<CloudVariable>> after = await GetCloudVariablesAsync(ct).ConfigureAwait(false);
            bool matched = after.Success &&
                           ScopeMatches(after.Data ?? new List<CloudVariable>(), softwareId, target);

            return new AdminApiResult<bool>
            {
                Success = matched,
                Code = saved.Code,
                Message = matched ? saved.Message : "服务端返回成功，但复查发现该实例的云变量未按预期生效。",
                Data = matched,
                RawData = saved.RawData,
                Verified = true
            };
        }

        /// <summary>
        /// 按实例维度新增或更新单个云变量（不触及其它实例与全局变量）。
        /// </summary>
        /// <param name="key">变量名称</param>
        /// <param name="value">变量值</param>
        /// <param name="softwareId">软件实例 ID</param>
        /// <param name="enabled">是否启用，默认 true</param>
        /// <param name="ct">取消令牌</param>
        /// <remarks>仅匹配"同一实例 + 同名"的项；若不存在则新增该实例专属变量，不会改写同名全局变量。</remarks>
        public async Task<AdminApiResult<bool>> UpsertCloudVariableAsync(
            string key,
            string value,
            string softwareId,
            bool enabled = true,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("云变量名称不能为空。", nameof(key));
            }

            if (string.IsNullOrWhiteSpace(softwareId))
            {
                throw new ArgumentException("软件实例 ID 不能为空。", nameof(softwareId));
            }

            await EnsureSoftwareExistsAsync(softwareId, ct).ConfigureAwait(false);

            AdminApiResult<List<CloudVariable>> current = await GetCloudVariablesAsync(ct).ConfigureAwait(false);
            if (!current.Success)
            {
                return Failure<bool>(current, "读取现有云变量失败，已取消写入");
            }

            List<CloudVariable> all = current.Data ?? new List<CloudVariable>();
            string name = key.Trim();
            CloudVariable? exist = all.FirstOrDefault(v =>
                string.Equals(v.Key, name, StringComparison.Ordinal) &&
                string.Equals(v.SoftwareId, softwareId, StringComparison.Ordinal));

            if (exist is null)
            {
                all.Add(new CloudVariable
                {
                    Key = name,
                    Value = value ?? string.Empty,
                    Enabled = enabled,
                    SoftwareId = softwareId
                });
            }
            else
            {
                exist.Value = value ?? string.Empty;
                exist.Enabled = enabled;
            }

            AdminApiResult<bool> saved = await SaveCloudVariablesAsync(all, ct).ConfigureAwait(false);
            if (!saved.Success || !_options.VerifyWriteOperations)
            {
                return saved;
            }

            AdminApiResult<List<CloudVariable>> after = await GetCloudVariablesAsync(ct).ConfigureAwait(false);
            CloudVariable? got = after.Success
                ? (after.Data ?? new List<CloudVariable>()).FirstOrDefault(v =>
                    string.Equals(v.Key, name, StringComparison.Ordinal) &&
                    string.Equals(v.SoftwareId, softwareId, StringComparison.Ordinal))
                : null;

            bool matched = got is not null &&
                           string.Equals(got.Value, value ?? string.Empty, StringComparison.Ordinal);

            return new AdminApiResult<bool>
            {
                Success = matched,
                Code = saved.Code,
                Message = matched ? saved.Message : "服务端返回成功，但复查发现云变量未按预期写入。",
                Data = matched,
                RawData = saved.RawData,
                Verified = true
            };
        }

        /// <summary>
        /// 删除指定作用域下的单个云变量。
        /// </summary>
        /// <param name="key">变量名称</param>
        /// <param name="softwareId">软件实例 ID；留空表示删除全局变量</param>
        /// <param name="ct">取消令牌</param>
        /// <returns>变量不存在时返回业务失败（不抛异常）</returns>
        public async Task<AdminApiResult<bool>> DeleteCloudVariableAsync(
            string key,
            string softwareId = "",
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("云变量名称不能为空。", nameof(key));
            }

            string scope = softwareId ?? string.Empty;
            if (scope.Length > 0)
            {
                await EnsureSoftwareExistsAsync(scope, ct).ConfigureAwait(false);
            }

            AdminApiResult<List<CloudVariable>> current = await GetCloudVariablesAsync(ct).ConfigureAwait(false);
            if (!current.Success)
            {
                return Failure<bool>(current, "读取现有云变量失败，已取消写入");
            }

            List<CloudVariable> all = current.Data ?? new List<CloudVariable>();
            string name = key.Trim();
            int removed = all.RemoveAll(v => string.Equals(v.Key, name, StringComparison.Ordinal) &&
                                             string.Equals(v.SoftwareId ?? string.Empty, scope,
                                                 StringComparison.Ordinal));

            if (removed == 0)
            {
                return new AdminApiResult<bool>
                {
                    Success = false,
                    Code = current.Code,
                    Message = $"未找到云变量 {name}（作用域：{(scope.Length == 0 ? "全局" : scope)}）。"
                };
            }

            AdminApiResult<bool> saved = await SaveCloudVariablesAsync(all, ct).ConfigureAwait(false);
            if (!saved.Success || !_options.VerifyWriteOperations)
            {
                return saved;
            }

            AdminApiResult<List<CloudVariable>> after = await GetCloudVariablesAsync(ct).ConfigureAwait(false);
            bool gone = after.Success && !(after.Data ?? new List<CloudVariable>()).Any(v =>
                string.Equals(v.Key, name, StringComparison.Ordinal) &&
                string.Equals(v.SoftwareId ?? string.Empty, scope, StringComparison.Ordinal));

            return new AdminApiResult<bool>
            {
                Success = gone,
                Code = saved.Code,
                Message = gone ? saved.Message : "服务端返回成功，但复查发现云变量仍然存在。",
                Data = gone,
                RawData = saved.RawData,
                Verified = true
            };
        }

        /// <summary>
        /// 校验软件实例是否属于当前账号，不存在或无权限时抛出 <see cref="ArgumentException"/>。
        /// </summary>
        private async Task EnsureSoftwareExistsAsync(string softwareId, CancellationToken ct)
        {
            AdminApiResult<SoftwareInfo> check = await GetSoftwareAsync(softwareId, ct).ConfigureAwait(false);
            if (!check.Success || check.Data is null)
            {
                throw new ArgumentException(
                    $"软件实例 {softwareId} 不存在或不属于当前账号。", nameof(softwareId));
            }
        }

        /// <summary>
        /// 判断指定实例的变量集合是否与期望一致（按名称比较值与状态）。
        /// </summary>
        private static bool ScopeMatches(
            List<CloudVariable> all,
            string softwareId,
            List<CloudVariable> expected)
        {
            List<CloudVariable> actual = all
                .Where(v => string.Equals(v.SoftwareId, softwareId, StringComparison.Ordinal))
                .ToList();

            if (actual.Count != expected.Count)
            {
                return false;
            }

            Dictionary<string, CloudVariable> map = new(StringComparer.Ordinal);
            foreach (CloudVariable item in actual)
            {
                map[item.Key ?? string.Empty] = item;
            }

            foreach (CloudVariable exp in expected)
            {
                if (!map.TryGetValue(exp.Key, out CloudVariable? got))
                {
                    return false;
                }

                if (!string.Equals(got.Value, exp.Value, StringComparison.Ordinal) ||
                    got.Enabled != exp.Enabled)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 把读取失败的结果转换为写入失败的返回，避免覆盖服务端已有数据。
        /// </summary>
        private static AdminApiResult<T> Failure<T>(AdminApiResult<List<CloudVariable>> source, string prefix)
        {
            return new AdminApiResult<T>
            {
                Success = false,
                Code = source.Code,
                Message = $"{prefix}：{source.Message}"
            };
        }

        #endregion

        #region 黑白名单

        /// <summary>
        /// 获取黑白名单（服务端以 JSON 字符串存储，本方法已自动反序列化）。
        /// </summary>
        /// <param name="ct">取消令牌</param>
        /// <returns>无数据时返回空列表</returns>
        public async Task<AdminApiResult<List<BlackWhiteItem>>> GetBlackWhiteListAsync(
            CancellationToken ct = default)
        {
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            AdminEnvelope envelope = await _transport.PostAsync("blackWhiteList", null, ct).ConfigureAwait(false);

            List<BlackWhiteItem> list = new();
            if (envelope.Success && envelope.Data?["list"] is { Type: JTokenType.Array } token)
            {
                try
                {
                    list = token.ToObject<List<BlackWhiteItem>>(JsonSerializer.Create(JsonSettings.Admin))
                           ?? new List<BlackWhiteItem>();
                }
                catch (Exception ex)
                {
                    throw new AdminApiException(
                        AdminApiErrorKind.Serialization,
                        "黑白名单数据解析失败。", "blackWhiteList", null, null, ex);
                }
            }

            return new AdminApiResult<List<BlackWhiteItem>>
            {
                Success = envelope.Success,
                Code = envelope.Code,
                Message = envelope.Message,
                Data = list
            };
        }

        /// <summary>
        /// 保存黑白名单（整体覆盖）。
        /// </summary>
        /// <param name="list">黑白名单集合</param>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<bool>> SaveBlackWhiteListAsync(
            IEnumerable<BlackWhiteItem> list,
            CancellationToken ct = default)
        {
            if (list is null)
            {
                throw new ArgumentNullException(nameof(list));
            }

            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new { list = ModelMapper.ToPayloads(list) };
            AdminEnvelope envelope = await _transport.PostAsync("saveBlackWhiteList", body, ct).ConfigureAwait(false);
            return MapBoolean(envelope);
        }

        #endregion

        #region 客户

        /// <summary>
        /// 分页查询终端客户。
        /// </summary>
        /// <param name="email">邮箱（精确）</param>
        /// <param name="customerId">客户 ID（精确）</param>
        /// <param name="pageNum">页码，从 1 开始</param>
        /// <param name="limit">每页条数，1~100</param>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<AdminPageResult<CustomerInfo>>> GetCustomerListAsync(
            string? email = null,
            string? customerId = null,
            int pageNum = 1,
            int limit = 20,
            CancellationToken ct = default)
        {
            NormalizePaging(ref pageNum, ref limit);
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new
            {
                email,
                customerId,
                page = new { pageNum, limit, count = 0 }
            };

            AdminEnvelope envelope = await _transport.PostAsync("customerList", body, ct).ConfigureAwait(false);
            AdminPageResult<CustomerInfo> page = MapPage<CustomerInfo>(envelope);

            return new AdminApiResult<AdminPageResult<CustomerInfo>>
            {
                Success = envelope.Success,
                Code = envelope.Code,
                Message = envelope.Message,
                Data = envelope.Success ? page : null
            };
        }

        /// <summary>
        /// 删除终端客户。
        /// </summary>
        /// <param name="customerId">客户 ID</param>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<bool>> DeleteCustomerAsync(
            string customerId,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(customerId))
            {
                throw new ArgumentException("客户 ID 不能为空。", nameof(customerId));
            }

            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new { customerId };
            AdminEnvelope envelope = await _transport.PostAsync("delCustomer", body, ct).ConfigureAwait(false);
            AdminApiResult<bool> result = MapBoolean(envelope);

            if (!result.Success || !_options.VerifyWriteOperations)
            {
                return result;
            }

            AdminApiResult<AdminPageResult<CustomerInfo>> check =
                await GetCustomerListAsync(customerId: customerId, pageNum: 1, limit: 1, ct: ct)
                    .ConfigureAwait(false);
            bool gone = check.Success && (check.Data is null || check.Data.Count == 0);

            return new AdminApiResult<bool>
            {
                Success = gone,
                Code = result.Code,
                Message = gone ? result.Message : "服务端返回成功，但客户仍然存在（可能无删除权限）。",
                Data = gone,
                RawData = result.RawData,
                Verified = true
            };
        }

        #endregion

        #region 密码与安全

        /// <summary>
        /// 修改当前账号密码（主账户与子账户通用）。
        /// </summary>
        /// <param name="oldPassword">原密码明文</param>
        /// <param name="newPassword">新密码明文，至少 6 个字符且不能含中文</param>
        /// <param name="ct">取消令牌</param>
        /// <returns>服务端处理结果</returns>
        /// <exception cref="ArgumentException">原密码或新密码为空</exception>
        /// <remarks>
        /// 服务端改密后会作废该账号全部历史令牌，因此成功后 SDK 会立即执行本地
        /// <see cref="Logout()"/>（返回值仍反映服务端结果）。调用方需引导用户重新登录。
        /// </remarks>
        public async Task<AdminApiResult<bool>> ChangeMyPasswordAsync(
            string oldPassword,
            string newPassword,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(oldPassword))
            {
                throw new ArgumentException("原密码不能为空。", nameof(oldPassword));
            }

            if (string.IsNullOrWhiteSpace(newPassword))
            {
                throw new ArgumentException("新密码不能为空。", nameof(newPassword));
            }

            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);
            var body = new { oldPassword, newPassword };
            AdminEnvelope envelope = await _transport.PostAsync("changeMyPassword", body, ct)
                .ConfigureAwait(false);
            AdminApiResult<bool> result = MapBoolean(envelope);

            if (result.Success)
            {
                // 服务端已吊销全部令牌，本地状态必须同步清理
                Logout();
            }

            return result;
        }

        /// <summary>
        /// 申请找回密码（向邮箱发送重置验证码）。
        /// </summary>
        /// <param name="email">注册邮箱</param>
        /// <param name="ct">取消令牌</param>
        /// <returns>服务端统一返回成功，不泄露账号是否存在</returns>
        /// <remarks>本方法无需登录；无论邮箱是否存在，服务端与 SDK 都不会给出差异化的提示。</remarks>
        public async Task<AdminApiResult<bool>> ForgotPasswordAsync(
            string email,
            CancellationToken ct = default)
        {
            var body = new { email = email ?? string.Empty };
            AdminEnvelope envelope = await _transport.PostAsync("forgotPassword", body, ct)
                .ConfigureAwait(false);
            return MapBoolean(envelope);
        }

        /// <summary>
        /// 用重置验证码查询待重置账号信息（免登录）。
        /// </summary>
        /// <param name="code">邮件中的重置验证码</param>
        /// <param name="ct">取消令牌</param>
        /// <returns>账号、登录名与打码后的邮箱；验证码无效时 <c>Success = false</c></returns>
        /// <exception cref="ArgumentException"><paramref name="code"/> 为空</exception>
        public async Task<AdminApiResult<PasswordResetInfo>> GetPasswordResetInfoAsync(
            string code,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException("重置验证码不能为空。", nameof(code));
            }

            var body = new { code };
            AdminEnvelope envelope = await _transport.PostAsync("rePasswordInfo", body, ct)
                .ConfigureAwait(false);
            return MapObject<PasswordResetInfo>(envelope);
        }

        /// <summary>
        /// 用重置验证码重置密码（免登录）。
        /// </summary>
        /// <param name="code">邮件中的重置验证码</param>
        /// <param name="newPassword">新密码明文</param>
        /// <param name="ct">取消令牌</param>
        /// <returns>服务端处理结果；成功后验证码立即失效</returns>
        /// <exception cref="ArgumentException">验证码或新密码为空</exception>
        /// <remarks>服务端重置成功后会作废该账号全部历史令牌；若当前已登录，SDK 会同步执行本地 <see cref="Logout()"/>。</remarks>
        public async Task<AdminApiResult<bool>> ResetPasswordByCodeAsync(
            string code,
            string newPassword,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException("重置验证码不能为空。", nameof(code));
            }

            if (string.IsNullOrWhiteSpace(newPassword))
            {
                throw new ArgumentException("新密码不能为空。", nameof(newPassword));
            }

            // 服务端字段名为 password，此处不外泄给调用方
            var body = new { code, password = newPassword };
            AdminEnvelope envelope = await _transport.PostAsync("resetUserPassword", body, ct)
                .ConfigureAwait(false);
            AdminApiResult<bool> result = MapBoolean(envelope);

            if (result.Success && IsAuthenticated)
            {
                Logout();
            }

            return result;
        }

        /// <summary>
        /// 重置当前主账户的 openId（同时重新生成 accountToken）。
        /// </summary>
        /// <param name="ct">取消令牌</param>
        /// <returns>新生成的 openId（32 位大写十六进制）</returns>
        /// <remarks>
        /// <para><b>风险提示：openId 同时是实例报文的 AES 加密密钥。</b>重置后：</para>
        /// <list type="bullet">
        /// <item>所有终端已缓存的旧密文、云变量缓存立即失效，需要重新拉取；</item>
        /// <item>已分发的旧 openId 无法再解密，旧客户端必须更新密钥后才能继续通信；</item>
        /// <item>子账户调用会被服务端拒绝（仅主账户可用）。</item>
        /// </list>
        /// </remarks>
        public async Task<AdminApiResult<ResetOpenIdResult>> ResetOpenIdAsync(CancellationToken ct = default)
        {
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);
            AdminEnvelope envelope = await _transport.PostAsync("resetOpenId", null, ct)
                .ConfigureAwait(false);
            return MapObject<ResetOpenIdResult>(envelope);
        }

        /// <summary>
        /// 清除当前账号绑定的浏览器指纹（清除后指纹免密登录失效）。
        /// </summary>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<bool>> ClearFingerIdAsync(CancellationToken ct = default)
        {
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);
            AdminEnvelope envelope = await _transport.PostAsync("clearFingerId", null, ct)
                .ConfigureAwait(false);
            return MapBoolean(envelope);
        }

        #endregion

        #region 统计 / 消息 / 配置

        /// <summary>
        /// 获取数据总览（近 10 天访问趋势、各软件小时分布、激活数、本月访问量）。
        /// </summary>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<DataCountResult>> GetDataCountAsync(CancellationToken ct = default)
        {
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);
            AdminEnvelope envelope = await _transport.PostAsync("dataCount", null, ct).ConfigureAwait(false);
            return MapObject<DataCountResult>(envelope);
        }

        /// <summary>
        /// 分页查询操作日志。
        /// </summary>
        /// <param name="query">查询条件</param>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<AdminPageResult<EventLogItem>>> GetEventListAsync(
            EventLogQuery? query = null,
            CancellationToken ct = default)
        {
            query ??= new EventLogQuery();
            if (query.TimeRange is { Length: not 2 })
            {
                throw new ArgumentException("时间范围必须包含 2 个元素。", nameof(query));
            }

            int pageNum = query.PageNum;
            int limit = query.Limit;
            NormalizePaging(ref pageNum, ref limit);
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new
            {
                page = new { pageNum, limit, count = 0 },
                time = query.TimeRange,
                type = query.Type,
                keyword = query.Keyword
            };

            AdminEnvelope envelope = await _transport.PostAsync("message/event", body, ct).ConfigureAwait(false);
            AdminPageResult<EventLogItem> page = MapPage<EventLogItem>(envelope);

            return new AdminApiResult<AdminPageResult<EventLogItem>>
            {
                Success = envelope.Success,
                Code = envelope.Code,
                Message = envelope.Message,
                Data = envelope.Success ? page : null
            };
        }

        /// <summary>
        /// 获取全站最新留言（服务端固定返回最后 40 条，按时间正序）。
        /// </summary>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<List<ChatMessageItem>>> GetChatMessagesAsync(
            CancellationToken ct = default)
        {
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);
            AdminEnvelope envelope = await _transport.PostAsync("message/list", null, ct).ConfigureAwait(false);
            return MapList<ChatMessageItem>(envelope);
        }

        /// <summary>
        /// 发送一条留言。
        /// </summary>
        /// <param name="message">留言内容</param>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<bool>> SendChatMessageAsync(
            string message,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("留言内容不能为空。", nameof(message));
            }

            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new { message };
            AdminEnvelope envelope = await _transport.PostAsync("message/send", body, ct).ConfigureAwait(false);
            return MapBoolean(envelope);
        }

        /// <summary>
        /// 获取 GitCode 绑定配置。
        /// </summary>
        /// <param name="ct">取消令牌</param>
        /// <returns>未绑定过时返回空对象（各字段为 null）</returns>
        public async Task<AdminApiResult<UserConfigInfo>> GetUserConfigAsync(CancellationToken ct = default)
        {
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);
            AdminEnvelope envelope = await _transport.PostAsync("user-config", null, ct, idempotent: true)
                .ConfigureAwait(false);
            return MapObject<UserConfigInfo>(envelope);
        }

        /// <summary>
        /// 绑定 GitCode 仓库。
        /// </summary>
        /// <param name="projectUrl">仓库地址，形如 <c>https://gitcode.com/用户名/仓库名</c></param>
        /// <param name="token">GitCode 访问令牌</param>
        /// <param name="ct">取消令牌</param>
        /// <remarks>服务端按 <c>/</c> 拆分地址，取倒数两段作为用户名与仓库名，格式不符会解析失败。</remarks>
        public async Task<AdminApiResult<bool>> BindGitCodeAsync(
            string projectUrl,
            string token,
            CancellationToken ct = default)
        {
            string[] segments = projectUrl.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (string.IsNullOrWhiteSpace(projectUrl) || segments.Length < 2)
            {
                throw new ArgumentException(
                    "仓库地址格式不正确，应形如 https://gitcode.com/用户名/仓库名。", nameof(projectUrl));
            }

            if (string.IsNullOrWhiteSpace(token))
            {
                throw new ArgumentException("GitCode 访问令牌不能为空。", nameof(token));
            }

            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new { projectUrl, token };
            AdminEnvelope envelope = await _transport.PostAsync("bindGitCode", body, ct).ConfigureAwait(false);
            return MapBoolean(envelope);
        }

        #endregion

        #region 内部实现

        /// <summary>
        /// 子账户软件 ID / 权限类型增删的统一实现。
        /// </summary>
        /// <param name="endpoint">接口路径</param>
        /// <param name="subUserName">子账户名</param>
        /// <param name="fieldName">请求体字段名（<c>softwareIds</c> 或 <c>permissionTypes</c>）</param>
        /// <param name="values">ID 集合</param>
        /// <param name="ct">取消令牌</param>
        private async Task<AdminApiResult<bool>> ChangeSubUserIdsAsync(
            string endpoint,
            string subUserName,
            string fieldName,
            IEnumerable<string> values,
            CancellationToken ct)
        {
            ValidateSubUserName(subUserName);
            if (values is null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            List<string> ids = values
                .Where(v => !string.IsNullOrWhiteSpace(v))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (ids.Count == 0)
            {
                throw new ArgumentException("ID 列表不能为空。", nameof(values));
            }

            if (string.Equals(fieldName, "permissionTypes", StringComparison.Ordinal))
            {
                ValidatePermissionTypes(ids, nameof(values));
            }

            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = fieldName == "softwareIds"
                ? (object)new { subUserName, softwareIds = ids }
                : new { subUserName, permissionTypes = ids };

            AdminEnvelope envelope = await _transport.PostAsync(endpoint, body, ct).ConfigureAwait(false);
            return MapBoolean(envelope);
        }

        /// <summary>
        /// 校验已存在的子账户名（服务端只要求非空）。
        /// </summary>
        private static void ValidateSubUserName(string subUserName)
        {
            if (string.IsNullOrWhiteSpace(subUserName))
            {
                throw new ArgumentException("子账户名不能为空。", nameof(subUserName));
            }
        }

        /// <summary>
        /// 按权限目录校验权限键合法性（可通过 <see cref="AdminSdkOptions.ValidatePermissionKeys"/> 关闭）。
        /// </summary>
        /// <param name="permissionTypes">权限键集合，null 表示不修改</param>
        /// <param name="paramName">参数名</param>
        private void ValidatePermissionTypes(IEnumerable<string>? permissionTypes, string paramName)
        {
            if (!_options.ValidatePermissionKeys)
            {
                return;
            }

            AdminPermissionCatalog.EnsureKnownAll(permissionTypes, paramName);
        }

        #endregion
    }
}
