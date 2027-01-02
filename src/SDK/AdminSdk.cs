/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.SDK
 * 文件名：AdminSdk
 * 描述：2018K 后台管理 SDK 门面（会话 / 登录 / 持久化 / 心跳）
 *----------------------------------------------------------------*/

using HaiTang.Library.Api2018k.Internal.Json;
using HaiTang.Library.Api2018k.SDK.Internal;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HaiTang.Library.Api2018k.SDK
{
    /// <summary>
    /// 2018K 后台管理 SDK。
    /// <para>让开发者在客户端程序内直接完成后台操作，无需登录网页后台。</para>
    /// <para>所有业务方法返回 <see cref="AdminApiResult{T}"/>：业务失败不抛异常，
    /// 只有网络异常、超时、5xx、鉴权失败才抛出 <see cref="AdminApiException"/>。</para>
    /// </summary>
    /// <example>
    /// <code>
    /// using var sdk = new AdminSdk();
    /// var login = await sdk.LoginAsync("账号", "密码");
    /// if (!login.Success) { Console.WriteLine(login.Message); return; }
    /// var softs = await sdk.GetAllSoftwareAsync();
    /// </code>
    /// </example>
    public sealed partial class AdminSdk : IDisposable
    {
        private readonly AdminSdkOptions _options;
        private readonly AdminHttpTransport _transport;
        private readonly AdminSessionStore _sessionStore;
        private readonly SemaphoreSlim _reauthLock = new(1, 1);
        private readonly object _stateLock = new();

        private string? _token;
        private string? _currentUserName;
        private PersistedSession? _credential;
        private AdminPermissions? _permissions;

        /// <summary>服务端下发的权限目录缓存（首次拉取成功后复用）。</summary>
        private PermissionCatalogSnapshot? _permissionCatalog;
        private bool _restoreAttempted;
        private bool _disposed;

        private CancellationTokenSource? _heartbeatCts;
        private Task? _heartbeatTask;

        /// <summary>
        /// 使用默认配置初始化 SDK。
        /// </summary>
        public AdminSdk() : this(new AdminSdkOptions())
        {
        }

        /// <summary>
        /// 使用指定配置初始化 SDK。
        /// </summary>
        /// <param name="options">SDK 配置</param>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> 为 null</exception>
        public AdminSdk(AdminSdkOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _transport = new AdminHttpTransport(_options, () => Volatile.Read(ref _token), TrySilentReloginAsync);
            _sessionStore = new AdminSessionStore(_options.SessionFilePath);
        }

        /// <summary>
        /// 当前 SDK 配置。
        /// </summary>
        public AdminSdkOptions Options => _options;

        /// <summary>
        /// 当前是否持有有效登录令牌（仅表示本地有 token，不代表服务端一定认可）。
        /// </summary>
        public bool IsAuthenticated
        {
            get
            {
                lock (_stateLock)
                {
                    return !string.IsNullOrEmpty(_token);
                }
            }
        }

        /// <summary>
        /// 当前登录账号名，未登录时为 null。
        /// </summary>
        public string? CurrentUserName
        {
            get
            {
                lock (_stateLock)
                {
                    return _currentUserName;
                }
            }
        }

        /// <summary>
        /// 当前账号权限快照（登录、会话恢复或调用权限接口后更新）；未登录时为 null。
        /// <para>只读本地缓存，不发网络请求。</para>
        /// </summary>
        public AdminPermissions? Permissions => Volatile.Read(ref _permissions);

        /// <summary>
        /// 是否可管理指定软件（基于本地权限快照，不发请求）；未登录或无快照时返回 false。
        /// </summary>
        /// <param name="softwareId">软件 ID</param>
        public bool CanManageSoftware(string softwareId)
            => Permissions?.CanManageSoftware(softwareId) ?? false;

        /// <summary>
        /// 是否具备指定权限类型（基于本地权限快照，不发请求）；未登录或无快照时返回 false。
        /// </summary>
        /// <param name="permissionType">权限类型，如 <c>softCreate</c>、<c>authCreate</c></param>
        public bool HasPermission(string permissionType)
            => Permissions?.HasPermission(permissionType) ?? false;

        /// <summary>
        /// 软件范围与权限类型是否同时满足（基于本地权限快照，不发请求）。
        /// </summary>
        /// <param name="softwareId">软件 ID</param>
        /// <param name="permissionType">权限类型</param>
        public bool Can(string softwareId, string permissionType)
            => Permissions?.Can(softwareId, permissionType) ?? false;

        #region 登录 / 登出

        /// <summary>
        /// 主账户账号密码登录。
        /// </summary>
        /// <param name="user">主账户账号</param>
        /// <param name="password">密码明文（服务端负责 MD5 校验）</param>
        /// <param name="ct">取消令牌</param>
        /// <returns>登录结果，包含 token、是否子账户、权限信息</returns>
        /// <remarks>
        /// 本方法只走服务端主账户分支，请求体不携带子账户标识。
        /// 子账户请用 <see cref="LoginWithAgentKeyAsync"/>（需先由主账户通过
        /// <see cref="GetAgentKeyAsync"/> 生成专属链接标识）。
        /// </remarks>
        public Task<AdminApiResult<AdminLoginResult>> LoginAsync(
            string user,
            string password,
            CancellationToken ct = default)
        {
            ValidateUser(user);
            ValidatePassword(password);
            return LoginCoreAsync(user, password, agentKey: null, ct);
        }

        /// <summary>
        /// 子账户登录（专属链接标识方式）。
        /// </summary>
        /// <param name="user">子账户名</param>
        /// <param name="password">密码明文（服务端负责 MD5 校验）</param>
        /// <param name="agentKey">子账户专属登录标识，由主账户 <see cref="GetAgentKeyAsync"/> 生成</param>
        /// <param name="ct">取消令牌</param>
        /// <returns>登录结果，<c>Data.IsAgent</c> 为 true 且 <c>Data.ParentId</c> 为所属主账户</returns>
        /// <exception cref="ArgumentException">账号、密码或 <paramref name="agentKey"/> 为空</exception>
        /// <remarks>服务端按 <paramref name="agentKey"/> 定位主账户，因此子账户重名不再产生歧义。</remarks>
        public Task<AdminApiResult<AdminLoginResult>> LoginWithAgentKeyAsync(
            string user,
            string password,
            string agentKey,
            CancellationToken ct = default)
        {
            ValidateUser(user);
            ValidatePassword(password);
            if (string.IsNullOrWhiteSpace(agentKey))
            {
                throw new ArgumentException("子账户登录标识不能为空。", nameof(agentKey));
            }

            return LoginCoreAsync(user, password, agentKey, ct);
        }

        /// <summary>
        /// 已废弃的 <c>parentId</c> 登录方式，编译期即报错。
        /// </summary>
        /// <param name="user">子账户名</param>
        /// <param name="password">密码明文</param>
        /// <param name="parentId">所属主账户名</param>
        /// <param name="ct">取消令牌</param>
        /// <returns>永不返回，直接抛出异常</returns>
        /// <exception cref="NotSupportedException">任何调用都会抛出</exception>
        [Obsolete("子账户登录已改为专属链接方式。请用 GetAgentKeyAsync 取 agentKey，再调用 LoginWithAgentKeyAsync。", true)]
        public Task<AdminApiResult<AdminLoginResult>> LoginAsync(
            string user,
            string password,
            string? parentId,
            CancellationToken ct = default)
        {
            throw new NotSupportedException(
                "已废弃的 parentId 登录方式。子账户请改用 LoginWithAgentKeyAsync，agentKey 由主账户调用 GetAgentKeyAsync 获取。");
        }

        /// <summary>
        /// 指纹免密登录（仅主账户，且该设备此前登录过）。
        /// </summary>
        /// <param name="fingerId">设备指纹</param>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<AdminLoginResult>> LoginByFingerAsync(
            string fingerId,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(fingerId))
            {
                throw new ArgumentException("指纹标识不能为空。", nameof(fingerId));
            }

            var body = new { fingerId };
            AdminEnvelope envelope = await _transport.PostAsync("fingerLogin", body, ct).ConfigureAwait(false);
            AdminApiResult<AdminLoginResult> result = MapObject<AdminLoginResult>(envelope);

            if (envelope.Success && result.Data is not null && !string.IsNullOrEmpty(result.Data.Token))
            {
                ApplyLogin(result.Data, password: null);
            }

            return result;
        }

        /// <summary>
        /// 注册新账号。
        /// </summary>
        /// <param name="user">账号，仅允许字母、数字、下划线，长度 4~32</param>
        /// <param name="password">密码，至少 6 个字符且不能含中文</param>
        /// <param name="email">邮箱</param>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<bool>> RegisterAsync(
            string user,
            string password,
            string email,
            CancellationToken ct = default)
        {
            ValidateNewUserName(user);
            ValidatePassword(password);
            if (string.IsNullOrWhiteSpace(email))
            {
                throw new ArgumentException("邮箱不能为空。", nameof(email));
            }

            var body = new { user, password, email, inteCode = string.Empty, fingerId = string.Empty };
            AdminEnvelope envelope = await _transport.PostAsync("register", body, ct).ConfigureAwait(false);
            return MapBoolean(envelope);
        }

        /// <summary>
        /// 尝试用本地持久化会话恢复登录状态。
        /// <para>token 有效时直接恢复；token 过期且保存了密码时自动静默重登。</para>
        /// </summary>
        /// <param name="ct">取消令牌</param>
        /// <returns>恢复成功返回 true</returns>
        public async Task<bool> TryRestoreSessionAsync(CancellationToken ct = default)
        {
            if (IsAuthenticated)
            {
                return true;
            }

            AdminApiResult<MyPermissions> result = await RestoreSessionCoreAsync(ct).ConfigureAwait(false);
            return result.Success;
        }

        /// <summary>
        /// 尝试恢复本地会话，并同时返回该账号的权限信息。
        /// <para>与 <see cref="TryRestoreSessionAsync"/> 的区别：失败时返回 <c>Success=false</c> 与原因，而不是仅返回 false。</para>
        /// </summary>
        /// <param name="ct">取消令牌</param>
        /// <returns>恢复成功时 <c>Success=true</c> 且 <c>Data</c> 为该账号权限</returns>
        public async Task<AdminApiResult<MyPermissions>> TryRestoreSessionWithPermissionsAsync(
            CancellationToken ct = default)
        {
            if (IsAuthenticated)
            {
                return await GetMyPermissionsCoreAsync(ct).ConfigureAwait(false);
            }

            return await RestoreSessionCoreAsync(ct).ConfigureAwait(false);
        }

        /// <summary>
        /// 会话恢复核心实现：读本地会话 → 校验 token → 落地状态与权限缓存。
        /// </summary>
        private async Task<AdminApiResult<MyPermissions>> RestoreSessionCoreAsync(CancellationToken ct)
        {
            _restoreAttempted = true;

            if (!_options.PersistSession)
            {
                return Failure<MyPermissions>("未启用会话持久化（PersistSession = false）。");
            }

            PersistedSession? session = _sessionStore.Load();
            if (session is null || string.IsNullOrEmpty(session.Token))
            {
                return Failure<MyPermissions>("没有可恢复的本地会话。");
            }

            if (!string.Equals(session.BaseUrl, _options.BaseUrl, StringComparison.OrdinalIgnoreCase))
            {
                // 服务端地址变了，旧会话不再适用
                _sessionStore.Clear();
                return Failure<MyPermissions>("服务端地址已变更，本地会话已清除。");
            }

            lock (_stateLock)
            {
                _token = session.Token;
                _currentUserName = session.User;
            }
            Volatile.Write(ref _credential, session);

            try
            {
                // getMyPermissions 的成功与否即代表 token 是否仍有效，同时顺带填充权限缓存
                AdminApiResult<MyPermissions> check = await GetMyPermissionsCoreAsync(ct).ConfigureAwait(false);
                if (check.Success)
                {
                    StartHeartbeat();
                    Log.Info($"AdminSdk 已恢复本地会话：{session.User}");
                    return check;
                }

                Logout();
                return check;
            }
            catch (AdminApiException ex) when (ex.Kind == AdminApiErrorKind.Unauthorized)
            {
                Log.Warn("AdminSdk 本地会话已失效。");
                Logout();
                return Failure<MyPermissions>("本地会话已失效，请重新登录。");
            }
            catch (Exception ex)
            {
                Log.Warn($"AdminSdk 恢复会话失败：{ex.Message}");
                Logout();
                return Failure<MyPermissions>($"恢复会话失败：{ex.Message}");
            }
        }

        /// <summary>
        /// 注销登录：先请求服务端吊销 token，再清理本地状态。
        /// <para>服务端调用失败（网络/超时/服务端异常）时仍会完成本地清理，
        /// 此时返回值 <c>Success = false</c> 并在 <c>Message</c> 说明原因。</para>
        /// </summary>
        /// <param name="ct">取消令牌</param>
        /// <remarks>需要吊销服务端 token（例如改密后、共用设备）时请用本方法；
        /// 仅清理本地状态用 <see cref="Logout()"/>。</remarks>
        public async Task<AdminApiResult<bool>> LogoutAsync(CancellationToken ct = default)
        {
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);

            AdminApiResult<bool> result;
            try
            {
                AdminEnvelope envelope = await _transport.PostAsync("logout", null, ct).ConfigureAwait(false);
                result = MapBoolean(envelope);
            }
            catch (AdminApiException ex)
            {
                Log.Warn($"AdminSdk 注销失败：{ex.Message}");
                result = Failure<bool>($"服务端注销失败（{ex.Message}），本地登录状态已清理。");
            }
            catch (Exception ex)
            {
                Log.Warn($"AdminSdk 注销失败：{ex.Message}");
                result = Failure<bool>($"服务端注销失败（{ex.Message}），本地登录状态已清理。");
            }

            Logout();
            return result;
        }

        /// <summary>
        /// 仅清理本地登录状态（内存令牌、会话文件、心跳、权限缓存）。
        /// <para>不会通知服务端，服务端 token 仍有效直至过期（或改密后由服务端撤销）。
        /// 需要真正吊销 token 请使用 <see cref="LogoutAsync"/>。</para>
        /// </summary>
        public void Logout()
        {
            lock (_stateLock)
            {
                _token = null;
                _currentUserName = null;
            }
            Volatile.Write(ref _credential, null);
            Volatile.Write(ref _permissions, null);
            _permissionCatalog = null;
            StopHeartbeat();

            if (_options.PersistSession)
            {
                _sessionStore.Clear();
            }

            Log.Info("AdminSdk 已退出登录。");
        }

        #endregion

        #region 子账户专属登录链接

        /// <summary>
        /// 解析子账户专属登录链接的入口信息（免登录）。
        /// </summary>
        /// <param name="agentKey">专属登录标识（由主账户 <see cref="GetAgentKeyAsync"/> 生成）</param>
        /// <param name="ct">取消令牌</param>
        /// <returns>主账户昵称、打码后的登录名与子账户数量；标识无效时 <c>Success = false</c></returns>
        /// <exception cref="ArgumentException"><paramref name="agentKey"/> 为空</exception>
        /// <remarks>本方法不要求已登录，供子账户在登录页展示"归属于哪个主账户"。</remarks>
        public async Task<AdminApiResult<AgentEntryInfo>> GetAgentEntryAsync(
            string agentKey,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(agentKey))
            {
                throw new ArgumentException("子账户登录标识不能为空。", nameof(agentKey));
            }

            var body = new { k = agentKey };
            AdminEnvelope envelope = await _transport.PostAsync("agentEntry", body, ct).ConfigureAwait(false);
            return MapObject<AgentEntryInfo>(envelope);
        }

        /// <summary>
        /// 获取当前主账户的子账户专属登录标识（不存在时由服务端自动生成）。
        /// </summary>
        /// <param name="ct">取消令牌</param>
        /// <returns>32 位十六进制标识；子账户调用会被服务端拒绝</returns>
        /// <remarks>该标识可长期复用，子账户登录链接形如 <c>账号 + agentKey + 密码</c>。</remarks>
        public async Task<AdminApiResult<string>> GetAgentKeyAsync(CancellationToken ct = default)
        {
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);
            AdminEnvelope envelope = await _transport.PostAsync("agentKey", null, ct).ConfigureAwait(false);
            return MapAgentKey(envelope);
        }

        /// <summary>
        /// 重置子账户专属登录标识。
        /// </summary>
        /// <param name="ct">取消令牌</param>
        /// <returns>新生成的 32 位十六进制标识</returns>
        /// <remarks>重置后旧标识立即失效，已分发的子账户登录链接需重新生成。</remarks>
        public async Task<AdminApiResult<string>> ResetAgentKeyAsync(CancellationToken ct = default)
        {
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);
            AdminEnvelope envelope = await _transport.PostAsync("agentKeyReset", null, ct).ConfigureAwait(false);
            return MapAgentKey(envelope);
        }

        #endregion

        #region 账号信息

        /// <summary>
        /// 获取当前登录账号信息。
        /// </summary>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<AdminUserInfo>> GetCurrentUserAsync(CancellationToken ct = default)
        {
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);
            AdminEnvelope envelope = await _transport.PostAsync("user", null, ct).ConfigureAwait(false);
            return MapObject<AdminUserInfo>(envelope);
        }

        /// <summary>
        /// 修改当前账号资料（只更新传入的非空字段）。
        /// </summary>
        /// <param name="nick">昵称</param>
        /// <param name="email">邮箱</param>
        /// <param name="qq">QQ</param>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<bool>> UpdateUserInfoAsync(
            string? nick = null,
            string? email = null,
            string? qq = null,
            CancellationToken ct = default)
        {
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);
            var body = new { nick, email, qq };
            AdminEnvelope envelope = await _transport.PostAsync("updateUserInfo", body, ct).ConfigureAwait(false);
            return MapBoolean(envelope);
        }

        /// <summary>
        /// 获取当前登录者的权限概览（主账户返回 <c>["*"]</c>）。
        /// </summary>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<MyPermissions>> GetMyPermissionsAsync(CancellationToken ct = default)
        {
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);
            return await GetMyPermissionsCoreAsync(ct).ConfigureAwait(false);
        }

        /// <summary>
        /// 获取当前登录者的权限详情（子账户含 softwareIds / permissionTypes）。
        /// </summary>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<UserPermissions>> GetUserPermissionsAsync(
            CancellationToken ct = default)
        {
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);
            AdminEnvelope envelope = await _transport.PostAsync("getUserPermissions", null, ct)
                .ConfigureAwait(false);
            AdminApiResult<UserPermissions> result = MapObject<UserPermissions>(envelope);

            if (result.Success && result.Data is not null)
            {
                Volatile.Write(ref _permissions, AdminPermissions.FromUserPermissions(result.Data));
            }

            return result;
        }

        /// <summary>
        /// 获取服务端权限目录快照（<c>/adm/permissionCatalog</c>）。
        /// <para>首次成功后按版本缓存，<paramref name="forceRefresh"/> 可强制刷新。</para>
        /// <para>服务端不可达时回退到本地镜像（<see cref="AdminPermissionCatalog.Groups"/>），
        /// 此时 <c>Success = false</c>、<c>Message</c> 说明原因、<c>Data.IsFromServer = false</c>，
        /// 但 <c>Data</c> 仍可直接用于渲染权限树。</para>
        /// </summary>
        /// <param name="forceRefresh">是否跳过缓存强制拉取</param>
        /// <param name="ct">取消令牌</param>
        /// <returns>权限目录快照（4 组 / 11 项 + 查看规则 + 菜单规则）</returns>
        public async Task<AdminApiResult<PermissionCatalogSnapshot>> GetPermissionCatalogAsync(
            bool forceRefresh = false,
            CancellationToken ct = default)
        {
            if (!forceRefresh && _permissionCatalog is { } cached)
            {
                return new AdminApiResult<PermissionCatalogSnapshot>
                {
                    Success = true,
                    Code = 200,
                    Message = "来自本地缓存。",
                    Data = cached
                };
            }

            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);
            AdminEnvelope envelope = await _transport.PostAsync("permissionCatalog", null, ct)
                .ConfigureAwait(false);
            AdminApiResult<PermissionCatalogSnapshot> result = MapObject<PermissionCatalogSnapshot>(envelope);

            if (result.Success && result.Data is { } snapshot && snapshot.Groups.Count > 0)
            {
                snapshot.IsFromServer = true;
                Volatile.Write(ref _permissionCatalog, snapshot);
                return result;
            }

            string reason = string.IsNullOrWhiteSpace(result.Message)
                ? "服务端未返回权限目录。"
                : result.Message;

            return new AdminApiResult<PermissionCatalogSnapshot>
            {
                Success = false,
                Code = result.Code,
                Message = $"{reason}已回退到本地镜像（版本 {AdminPermissionCatalog.MirrorVersion}）。",
                Data = AdminPermissionCatalog.CreateMirrorSnapshot(isFromServer: false)
            };
        }

        #endregion

        #region 心跳

        /// <summary>
        /// 立即发送一次心跳，刷新服务端在线状态。
        /// </summary>
        /// <param name="ct">取消令牌</param>
        public async Task<AdminApiResult<bool>> HeartbeatAsync(CancellationToken ct = default)
        {
            await EnsureAuthenticatedAsync(ct).ConfigureAwait(false);
            AdminEnvelope envelope = await _transport
                .PostAsync("heartbeat", null, ct, idempotent: true)
                .ConfigureAwait(false);
            return MapBoolean(envelope);
        }

        /// <summary>
        /// 启动后台心跳保活。登录成功时自动启动，重复调用不会创建多个循环。
        /// </summary>
        /// <param name="interval">心跳间隔，null 使用 <see cref="AdminSdkOptions.HeartbeatInterval"/></param>
        public void StartHeartbeat(TimeSpan? interval = null)
        {
            TimeSpan span = interval ?? _options.HeartbeatInterval;
            if (span <= TimeSpan.Zero)
            {
                return;
            }

            lock (_stateLock)
            {
                if (_disposed || _heartbeatTask is { IsCompleted: false })
                {
                    return;
                }

                _heartbeatCts?.Dispose();
                _heartbeatCts = new CancellationTokenSource();
                CancellationToken token = _heartbeatCts.Token;
                _heartbeatTask = Task.Run(() => HeartbeatLoopAsync(span, token), token);
            }
        }

        /// <summary>
        /// 停止后台心跳保活。
        /// </summary>
        public void StopHeartbeat()
        {
            CancellationTokenSource? cts;
            lock (_stateLock)
            {
                cts = _heartbeatCts;
                _heartbeatCts = null;
            }

            if (cts is null)
            {
                return;
            }

            try
            {
                cts.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // 已释放，忽略
            }
            finally
            {
                cts.Dispose();
            }
        }

        /// <summary>
        /// 心跳循环：先立即发一次，之后按固定间隔发送。
        /// </summary>
        private async Task HeartbeatLoopAsync(TimeSpan interval, CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    if (IsAuthenticated)
                    {
                        try
                        {
                            await _transport.PostAsync("heartbeat", null, ct, idempotent: true)
                                .ConfigureAwait(false);
                        }
                        catch (OperationCanceledException) when (ct.IsCancellationRequested)
                        {
                            break;
                        }
                        catch (Exception ex)
                        {
                            Log.Warn($"AdminSdk 心跳失败：{ex.Message}");
                        }
                    }

                    await Task.Delay(interval, ct).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                // 正常停止
            }
        }

        #endregion

        #region 内部实现

        /// <summary>
        /// 登录核心实现（不重复做参数校验）。
        /// </summary>
        /// <param name="user">账号</param>
        /// <param name="password">密码明文</param>
        /// <param name="agentKey">子账户专属登录标识；主账户传 null</param>
        /// <param name="ct">取消令牌</param>
        private async Task<AdminApiResult<AdminLoginResult>> LoginCoreAsync(
            string user,
            string password,
            string? agentKey,
            CancellationToken ct)
        {
            var body = string.IsNullOrWhiteSpace(agentKey)
                ? (object)new { user, password, fingerId = string.Empty }
                : new { user, password, k = agentKey, fingerId = string.Empty };
            AdminEnvelope envelope = await _transport.PostAsync("login", body, ct).ConfigureAwait(false);
            AdminApiResult<AdminLoginResult> result = MapObject<AdminLoginResult>(envelope);

            if (envelope.Success && result.Data is not null && !string.IsNullOrEmpty(result.Data.Token))
            {
                ApplyLogin(result.Data, password, agentKey);
            }

            return result;
        }

        /// <summary>
        /// 登录成功后的状态落地：写内存、保存会话、启动心跳。
        /// </summary>
        /// <param name="login">登录结果</param>
        /// <param name="password">密码明文（仅在启用密码持久化时保存）</param>
        /// <param name="agentKey">子账户登录标识（用于静默重登）</param>
        private void ApplyLogin(AdminLoginResult login, string? password, string? agentKey = null)
        {
            lock (_stateLock)
            {
                _token = login.Token;
                _currentUserName = login.User;
            }

            string? savedPassword = _options.PersistPassword ? password : null;
            var session = new PersistedSession
            {
                User = login.User,
                ParentId = login.ParentId,
                AgentKey = agentKey,
                Password = savedPassword,
                Token = login.Token,
                SavedAtUtc = DateTime.UtcNow,
                BaseUrl = _options.BaseUrl
            };
            Volatile.Write(ref _credential, session);

            // 登录响应已含权限信息，直接落缓存，避免登录后再发一次权限请求
            Volatile.Write(ref _permissions, AdminPermissions.FromLogin(login));

            if (_options.PersistSession)
            {
                _sessionStore.Save(session);
            }

            StartHeartbeat();
            Log.Info($"AdminSdk 登录成功：{login.User}（子账户={login.IsSubUser}）");
        }

        /// <summary>
        /// 传输层收到 401 时回调：用本地凭据静默重登一次。
        /// </summary>
        /// <param name="ct">取消令牌</param>
        private async Task<bool> TrySilentReloginAsync(CancellationToken ct)
        {
            PersistedSession? credential = Volatile.Read(ref _credential);
            if (credential is null || string.IsNullOrEmpty(credential.Password))
            {
                return false;
            }

            string failedToken = Volatile.Read(ref _token) ?? string.Empty;

            await _reauthLock.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                // 已有其它请求完成重登，直接复用新 token
                if (!string.Equals(Volatile.Read(ref _token), failedToken, StringComparison.Ordinal))
                {
                    return IsAuthenticated;
                }

                AdminApiResult<AdminLoginResult> relogin =
                    await LoginCoreAsync(credential.User, credential.Password, credential.AgentKey, ct)
                        .ConfigureAwait(false);

                if (relogin.Success)
                {
                    Log.Info("AdminSdk 已静默重登成功。");
                    return true;
                }

                Log.Warn($"AdminSdk 静默重登失败：{relogin.Message}");
                return false;
            }
            catch (Exception ex)
            {
                Log.Warn($"AdminSdk 静默重登异常：{ex.Message}");
                return false;
            }
            finally
            {
                _reauthLock.Release();
            }
        }

        /// <summary>
        /// 权限校验用的核心实现（不带"是否已登录"前置判断）。
        /// </summary>
        private async Task<AdminApiResult<MyPermissions>> GetMyPermissionsCoreAsync(CancellationToken ct)
        {
            AdminEnvelope envelope = await _transport.PostAsync("getMyPermissions", null, ct).ConfigureAwait(false);
            AdminApiResult<MyPermissions> result = MapObject<MyPermissions>(envelope);

            if (result.Success && result.Data is not null)
            {
                Volatile.Write(
                    ref _permissions,
                    AdminPermissions.FromMyPermissions(
                        CurrentUserName ?? string.Empty,
                        result.Data));
            }

            return result;
        }

        /// <summary>
        /// 确保已登录；未登录时按需尝试恢复本地会话。
        /// </summary>
        private async Task EnsureAuthenticatedAsync(CancellationToken ct)
        {
            if (IsAuthenticated)
            {
                return;
            }

            if (_options.AutoRestoreSession && !_restoreAttempted)
            {
                await TryRestoreSessionAsync(ct).ConfigureAwait(false);
                if (IsAuthenticated)
                {
                    return;
                }
            }

            throw new AdminApiException(
                AdminApiErrorKind.Unauthorized,
                "尚未登录，请先调用 LoginAsync 或 TryRestoreSessionAsync。",
                "auth");
        }

        /// <summary>
        /// 构造业务失败结果（不抛异常）。
        /// </summary>
        /// <param name="message">失败原因</param>
        private static AdminApiResult<T> Failure<T>(string message) => new()
        {
            Success = false,
            Code = 0,
            Message = message,
            Data = default,
            RawData = null
        };

        /// <summary>
        /// 把信封映射为数组型结果（服务端直接返回 <c>data: [...]</c>）。
        /// </summary>
        private static AdminApiResult<List<T>> MapList<T>(AdminEnvelope envelope) where T : class
        {
            List<T>? data = null;
            if (envelope.Success && envelope.Data is { Type: JTokenType.Array })
            {
                try
                {
                    data = envelope.Data.ToObject<List<T>>(JsonSerializer.Create(JsonSettings.Admin));
                }
                catch (Exception ex)
                {
                    throw new AdminApiException(
                        AdminApiErrorKind.Serialization, "列表数据转换失败。", null, null, null, ex);
                }
            }

            return new AdminApiResult<List<T>>
            {
                Success = envelope.Success,
                Code = envelope.Code,
                Message = envelope.Message,
                Data = data,
                RawData = null
            };
        }

        /// <summary>
        /// 把信封映射为分页结构（服务端分页格式为 <c>data: { page: {...}, list: [...] }</c>）。
        /// </summary>
        private static AdminPageResult<T> MapPage<T>(AdminEnvelope envelope) where T : class
        {
            List<T> list = new();
            JToken? listToken = envelope.Data?["list"];
            if (listToken is { Type: JTokenType.Array })
            {
                try
                {
                    list = listToken.ToObject<List<T>>(JsonSerializer.Create(JsonSettings.Admin)) ?? new List<T>();
                }
                catch (Exception ex)
                {
                    throw new AdminApiException(
                        AdminApiErrorKind.Serialization, "列表数据转换失败。", null, null, null, ex);
                }
            }

            JToken? pageToken = envelope.Data?["page"];
            return new AdminPageResult<T>
            {
                List = list,
                Count = pageToken?["count"]?.Value<int?>() ?? list.Count,
                PageNum = pageToken?["pageNum"]?.Value<int?>() ?? 1,
                Limit = pageToken?["limit"]?.Value<int?>() ?? list.Count
            };
        }

        /// <summary>
        /// 规范化分页参数（页码从 1 开始，每页 1~200 条，与服务端上限一致）。
        /// </summary>
        private static void NormalizePaging(ref int pageNum, ref int limit)
        {
            if (pageNum < 1)
            {
                pageNum = 1;
            }

            if (limit < 1)
            {
                limit = 20;
            }
            else if (limit > 200)
            {
                Log.Warn($"AdminSdk 每页条数 {limit} 超过上限，已截断为 200。");
                limit = 200;
            }
        }

        /// <summary>
        /// 把信封映射为子账户登录标识结果（<c>data.agentKey</c>）。
        /// </summary>
        /// <param name="envelope">服务端信封</param>
        private static AdminApiResult<string> MapAgentKey(AdminEnvelope envelope)
        {
            string? agentKey = envelope.Data?["agentKey"]?.Value<string>();
            if (envelope.Success && string.IsNullOrWhiteSpace(agentKey))
            {
                return Failure<string>("服务端未返回子账户登录标识。");
            }

            return new AdminApiResult<string>
            {
                Success = envelope.Success,
                Code = envelope.Code,
                Message = envelope.Message,
                Data = agentKey,
                RawData = ToRawData(envelope.Data)
            };
        }

        /// <summary>
        /// 把信封映射为对象型结果。
        /// </summary>
        private static AdminApiResult<T> MapObject<T>(AdminEnvelope envelope) where T : class
        {
            T? data = null;
            if (envelope.Success && envelope.Data is { Type: not JTokenType.Null })
            {
                try
                {
                    data = envelope.Data.ToObject<T>(JsonSerializer.Create(JsonSettings.Admin));
                }
                catch (Exception ex)
                {
                    throw new AdminApiException(
                        AdminApiErrorKind.Serialization, "响应数据转换失败。", null, null, null, ex);
                }
            }

            return new AdminApiResult<T>
            {
                Success = envelope.Success,
                Code = envelope.Code,
                Message = envelope.Message,
                Data = data,
                RawData = ToRawData(envelope.Data)
            };
        }

        /// <summary>
        /// 把信封映射为布尔结果（服务端写操作无业务数据，data 常为时间字符串）。
        /// </summary>
        private static AdminApiResult<bool> MapBoolean(AdminEnvelope envelope)
        {
            return new AdminApiResult<bool>
            {
                Success = envelope.Success,
                Code = envelope.Code,
                Message = envelope.Message,
                Data = envelope.Success,
                RawData = ToRawData(envelope.Data)
            };
        }

        /// <summary>
        /// 提取服务端原始 data 的文本形态，便于调用方排查。
        /// </summary>
        private static string? ToRawData(JToken? token)
        {
            return token switch
            {
                null => null,
                JValue { Type: JTokenType.String } value => value.Value<string>(),
                _ => token.ToString(Formatting.None)
            };
        }

        /// <summary>
        /// 校验账号格式（与服务端 checkUserString 保持一致：至少 4 位、不能含中文）。
        /// </summary>
        private static void ValidateUser(string user)
        {
            if (string.IsNullOrWhiteSpace(user) || user.Length < 4 || ContainsChinese(user))
            {
                throw new ArgumentException("账号不能为空、至少 4 个字符且不能包含中文。", nameof(user));
            }
        }

        /// <summary>
        /// 校验新建账号的用户名（与服务端 checkUserName 保持一致）。
        /// 仅允许字母、数字、下划线，长度 4~32；该规则同时排除 # 与 @，
        /// 保证新账号不会与「子账号#主账号」的登录分隔符冲突。
        /// 注意：仅用于注册与创建子账号，登录沿用 <see cref="ValidateUser"/>，以兼容存量特殊字符账号。
        /// </summary>
        private static void ValidateNewUserName(string user)
        {
            if (string.IsNullOrWhiteSpace(user) || user.Length < 4 || user.Length > 32)
            {
                throw new ArgumentException("用户名长度必须为 4~32 个字符。", nameof(user));
            }

            foreach (char c in user)
            {
                bool allowed = (c >= 'a' && c <= 'z')
                    || (c >= 'A' && c <= 'Z')
                    || (c >= '0' && c <= '9')
                    || c == '_';
                if (!allowed)
                {
                    throw new ArgumentException("用户名只能包含字母、数字、下划线。", nameof(user));
                }
            }
        }

        /// <summary>
        /// 校验密码格式（与服务端 checkUserString 保持一致：至少 6 位、不能含中文）。
        /// </summary>
        private static void ValidatePassword(string password)
        {
            if (string.IsNullOrEmpty(password) || password.Length < 6 || ContainsChinese(password))
            {
                throw new ArgumentException("密码不能为空、至少 6 个字符且不能包含中文。", nameof(password));
            }
        }

        /// <summary>
        /// 是否包含中日韩汉字。
        /// </summary>
        private static bool ContainsChinese(string text)
        {
            foreach (char c in text)
            {
                if (c is >= '\u4E00' and <= '\u9FA5')
                {
                    return true;
                }
            }

            return false;
        }

        #endregion

        /// <summary>
        /// 释放 SDK 资源（停止心跳、释放内部同步对象）。
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            StopHeartbeat();
            Volatile.Write(ref _permissions, null);
            _reauthLock.Dispose();
        }
    }
}
