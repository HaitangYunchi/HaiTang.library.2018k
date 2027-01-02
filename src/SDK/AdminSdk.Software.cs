/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.SDK
 * 文件名：AdminSdk.Software
 * 描述：软件实例管理（列表 / 查询 / 新增 / 修改 / 删除 / 访问统计 / 上传）
 *----------------------------------------------------------------*/

using HaiTang.Library.Api2018k.Internal.Json;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HaiTang.Library.Api2018k.SDK
{
    /// <summary>
    /// AdminSdk 软件实例管理部分。
    /// </summary>
    public sealed partial class AdminSdk
    {
        /// <summary>
        /// 分页查询软件实例。
        /// </summary>
        /// <param name="keyword">软件名称关键字（模糊匹配），null 表示不筛选</param>
        /// <param name="softwareId">软件实例 ID（精确匹配），null 表示不筛选</param>
        /// <param name="pageNum">页码，从 1 开始</param>
        /// <param name="limit">每页条数，1~100</param>
        /// <param name="ct">取消令牌</param>
        /// <returns>分页结果，<see cref="SoftwarePageResult.CanUpload"/> 表示是否具备上传权限</returns>
        public async Task<AdminApiResult<SoftwarePageResult>> GetSoftwareListAsync(
            string? keyword = null,
            string? softwareId = null,
            int pageNum = 1,
            int limit = 20,
            CancellationToken ct = default)
        {
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);
            NormalizePaging(ref pageNum, ref limit);

            var body = new
            {
                page = new { pageNum, limit, count = 0 },
                softwareName = keyword,
                softwareId
            };

            AdminEnvelope envelope = await _transport.PostAsync("softwareList", body, ct).ConfigureAwait(false);
            AdminPageResult<SoftwareInfo> page = MapPage<SoftwareInfo>(envelope);
            string? hasUpload = envelope.Data?["has_upload"]?.Value<string>();

            return new AdminApiResult<SoftwarePageResult>
            {
                Success = envelope.Success,
                Code = envelope.Code,
                Message = envelope.Message,
                Data = envelope.Success
                    ? new SoftwarePageResult
                    {
                        List = page.List,
                        Count = page.Count,
                        PageNum = page.PageNum,
                        Limit = page.Limit,
                        CanUpload = string.Equals(hasUpload, "y", StringComparison.OrdinalIgnoreCase)
                    }
                    : null
            };
        }

        /// <summary>
        /// 获取当前账号下的全部软件实例（服务端一次返回数组，不分页）。
        /// </summary>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<List<SoftwareInfo>>> GetAllSoftwareAsync(CancellationToken ct = default)
        {
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);
            AdminEnvelope envelope = await _transport.PostAsync("softwareSelect", null, ct).ConfigureAwait(false);
            return MapList<SoftwareInfo>(envelope);
        }

        /// <summary>
        /// 按软件实例 ID 精确查询单个软件。
        /// </summary>
        /// <param name="softwareId">软件实例 ID</param>
        /// <param name="ct">取消令牌</param>
        /// <returns><see cref="AdminApiResult{T}.Data"/> 为 null 表示该 ID 不存在</returns>
        public async Task<AdminApiResult<SoftwareInfo>> GetSoftwareAsync(
            string softwareId,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(softwareId))
            {
                throw new ArgumentException("软件实例 ID 不能为空。", nameof(softwareId));
            }

            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new
            {
                page = new { pageNum = 1, limit = 1, count = 0 },
                softwareName = (string?)null,
                softwareId
            };

            AdminEnvelope envelope = await _transport.PostAsync("softwareList", body, ct).ConfigureAwait(false);
            AdminPageResult<SoftwareInfo> page = MapPage<SoftwareInfo>(envelope);

            return new AdminApiResult<SoftwareInfo>
            {
                Success = envelope.Success,
                Code = envelope.Code,
                Message = envelope.Message,
                Data = page.List.FirstOrDefault()
            };
        }

        /// <summary>
        /// 创建软件实例。
        /// </summary>
        /// <param name="name">软件名称，不能为空且不能包含 <c>|</c></param>
        /// <param name="version">初始版本号，不能为空且不能包含 <c>|</c></param>
        /// <param name="ct">取消令牌</param>
        /// <remarks>服务端要求用户的权限集合中包含 <c>softCreate</c>，否则返回业务失败。</remarks>
        public async Task<AdminApiResult<bool>> CreateSoftwareAsync(
            string name,
            string version,
            CancellationToken ct = default)
        {
            ValidateSoftwareField(name, nameof(name), "软件名称");
            ValidateSoftwareField(version, nameof(version), "版本号");
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            // 服务端读取的是小写字段 name / version，大小写必须严格一致
            var body = new { name, version };
            AdminEnvelope envelope = await _transport.PostAsync("createSoftware", body, ct).ConfigureAwait(false);
            return MapBoolean(envelope);
        }

        /// <summary>
        /// 修改软件信息。
        /// </summary>
        /// <param name="info">软件信息，<see cref="SoftwareInfo.SoftwareId"/> 必填</param>
        /// <param name="ct">取消令牌</param>
        /// <remarks>
        /// 服务端会整字段覆盖，未赋值的字段将被清空。建议先 <see cref="GetSoftwareAsync"/>
        /// 取回完整对象，修改需要的字段后再提交。
        /// </remarks>
        public async Task<AdminApiResult<bool>> UpdateSoftwareAsync(
            SoftwareInfo info,
            CancellationToken ct = default)
        {
            if (info is null)
            {
                throw new ArgumentNullException(nameof(info));
            }

            if (string.IsNullOrWhiteSpace(info.SoftwareId))
            {
                throw new ArgumentException("软件实例 ID 不能为空。", nameof(info));
            }

            ValidateSoftwareField(info.Name, nameof(info), "软件名称");
            ValidateSoftwareField(info.Version, nameof(info), "版本号");
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new
            {
                softwareId = info.SoftwareId,
                name = info.Name,
                version = info.Version,
                lowVersion = info.LowVersion,
                force = info.Force,
                remark = info.Remark,
                url = info.Url,
                notice = info.Notice,
                md5 = info.Md5
            };

            AdminEnvelope envelope = await _transport.PostAsync("updateSoftware", body, ct).ConfigureAwait(false);
            AdminApiResult<bool> result = MapBoolean(envelope);

            return await VerifyUpdateAsync(info, result, ct).ConfigureAwait(false);
        }

        /// <summary>
        /// 删除软件实例。
        /// </summary>
        /// <param name="softwareId">软件实例 ID</param>
        /// <param name="ct">取消令牌</param>
        /// <remarks>
        /// 服务端删除接口的 <c>success</c> 恒为 true（即使 ID 不存在），
        /// 开启 <see cref="AdminSdkOptions.VerifyWriteOperations"/> 后会复查是否真的删除成功。
        /// </remarks>
        public async Task<AdminApiResult<bool>> DeleteSoftwareAsync(
            string softwareId,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(softwareId))
            {
                throw new ArgumentException("软件实例 ID 不能为空。", nameof(softwareId));
            }

            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new { softwareId };
            AdminEnvelope envelope = await _transport.PostAsync("delSoftware", body, ct).ConfigureAwait(false);
            AdminApiResult<bool> result = MapBoolean(envelope);

            if (!result.Success || !_options.VerifyWriteOperations)
            {
                return result;
            }

            AdminApiResult<SoftwareInfo> check = await GetSoftwareAsync(softwareId, ct).ConfigureAwait(false);
            bool gone = check.Success && check.Data is null;

            return new AdminApiResult<bool>
            {
                Success = gone,
                Code = result.Code,
                Message = gone ? result.Message : "服务端返回成功，但软件仍然存在（可能无删除权限）。",
                Data = gone,
                RawData = result.RawData,
                Verified = true
            };
        }

        /// <summary>
        /// 获取单个软件的访问统计。
        /// </summary>
        /// <param name="softwareId">软件实例 ID</param>
        /// <param name="ct">取消令牌</param>
        /// <returns><see cref="AdminApiResult{T}.Data"/> 为 null 表示暂无统计数据</returns>
        public async Task<AdminApiResult<VisitStatistic>> GetSoftwareVisitAsync(
            string softwareId,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(softwareId))
            {
                throw new ArgumentException("软件实例 ID 不能为空。", nameof(softwareId));
            }

            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            var body = new { softwareId };
            AdminEnvelope envelope = await _transport.PostAsync("softwareVisit", body, ct).ConfigureAwait(false);
            AdminApiResult<List<VisitStatistic>> list = MapList<VisitStatistic>(envelope);

            return new AdminApiResult<VisitStatistic>
            {
                Success = envelope.Success,
                Code = envelope.Code,
                Message = envelope.Message,
                Data = list.Data?.FirstOrDefault()
            };
        }

        /// <summary>
        /// 上传软件安装包到 GitCode 仓库，并返回可下载地址。
        /// </summary>
        /// <param name="filePath">本地安装包绝对路径</param>
        /// <param name="ct">取消令牌</param>
        /// <remarks>
        /// 服务端会再校验一次 <c>has_upload</c>（注册时间需超过 3 天），且必须先绑定 GitCode 仓库。
        /// 本方法会先查 <c>user-config</c>，未绑定令牌时直接返回业务失败，不发起上传。
        /// </remarks>
        public async Task<AdminApiResult<UploadResult>> UploadSoftwareFileAsync(
            string filePath,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("文件路径不能为空。", nameof(filePath));
            }

            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            AdminEnvelope configEnvelope = await _transport
                .PostAsync("user-config", null, ct, idempotent: true)
                .ConfigureAwait(false);
            UserConfigInfo? config = configEnvelope.Data?
                .ToObject<UserConfigInfo>(JsonSerializer.Create(JsonSettings.Admin));

            if (string.IsNullOrEmpty(config?.GitcodeToken))
            {
                return new AdminApiResult<UploadResult>
                {
                    Success = false,
                    Code = configEnvelope.Code,
                    Message = "未绑定 GitCode，请先调用 BindGitCodeAsync 绑定仓库与访问令牌。"
                };
            }

            AdminEnvelope envelope = await _transport.PostFileAsync("uploadSoft", filePath, ct)
                .ConfigureAwait(false);
            AdminApiResult<UploadResult> result = MapObject<UploadResult>(envelope);

            if (!envelope.Success)
            {
                return new AdminApiResult<UploadResult>
                {
                    Success = false,
                    Code = envelope.Code,
                    Message = string.IsNullOrEmpty(envelope.Message)
                        ? "上传失败，请检查 GitCode 配置与账号上传权限。"
                        : envelope.Message,
                    RawData = result.RawData
                };
            }

            return result;
        }

        /// <summary>
        /// 修改后的二次复查：确认服务端数据已按预期变化。
        /// </summary>
        private async Task<AdminApiResult<bool>> VerifyUpdateAsync(
            SoftwareInfo info,
            AdminApiResult<bool> result,
            CancellationToken ct)
        {
            if (!result.Success || !_options.VerifyWriteOperations)
            {
                return result;
            }

            AdminApiResult<SoftwareInfo> check = await GetSoftwareAsync(info.SoftwareId, ct).ConfigureAwait(false);
            bool matched = check.Success && check.Data is not null &&
                           string.Equals(check.Data.Name, info.Name, StringComparison.Ordinal) &&
                           string.Equals(check.Data.Version, info.Version, StringComparison.Ordinal);

            return new AdminApiResult<bool>
            {
                Success = matched,
                Code = result.Code,
                Message = matched ? result.Message : "服务端返回成功，但复查发现数据未生效。",
                Data = matched,
                RawData = result.RawData,
                Verified = true
            };
        }

        /// <summary>
        /// 校验软件名称/版本号（非空且不含服务端分隔符 <c>|</c>）。
        /// </summary>
        private static void ValidateSoftwareField(string? value, string parameterName, string displayName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException($"{displayName}不能为空。", parameterName);
            }

            if (value.Contains('|'))
            {
                throw new ArgumentException($"{displayName}不能包含字符 |。", parameterName);
            }
        }
    }
}
