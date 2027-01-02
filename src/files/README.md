# HaiTangYunchi.library.2018k API 调用手册

> **当前版本：2.0.0（破坏性版本，无兼容层）**
>
> `/v3` 与 `/adm` 接口已全部重写，1.x 的调用代码无法原样编译通过，升级前请先阅读《2.0.0 破坏性变更》。
>
> 接口覆盖：`/v3` 15/15、`/adm` 57/57，合计 72/72。

## 概述

HaiTang.library.2018k.Update 类提供了与 [2018k](http://www.2018k.cn) API 接口的完整封装，包括软件更新、用户管理、卡密验证、云变量操作等功能。本库支持多 API 地址故障转移、健康检测和加密通信。

除面向终端用户的 `Update` 类外，本库还提供面向开发者的 **后台管理 SDK `AdminSdk`**，可在客户端程序内直接操作后台（实例、卡密、子账户、云变量、黑白名单等），无需登录网页后台，详见下文《后台管理 SDK（AdminSdk）》。

更新安全模式

软件ID和开发者密钥**始终以 `SecureString` 形式存储**，仅在 DLL 内部转换过程中产生一个短暂的 `char[]`（生命周期极短，且在使用后立即清空）。

**没有任何托管字符串**（如 `System.String`）长期驻留内存，因此常规内存抓取工具（Cheat Engine、DNSpy）无法捕获明文。

软件ID和开发者KEY可以通过 **SecureString**  进行安全加密存储。    

```c#
using HaiTang.Library.Api2018k;
var secureId = Tools.CreateSecureString("软件ID");	// 每个字符存储在非托管内存中
Tools.SetSoftwareId(secureId);
// 内部通过 Marshal.SecureStringToGlobalAllocUnicode 获取非托管指针，复制到 char[] 缓冲区
var secureKey = Tools.CreateSecureString("开发者密钥");
Tools.SetDeveloperKey(secureKey);
```

- **开发者模式**:

  - 当开发者调用  `Constants.DEVELOPMENT_MODE=true`  时，即进入  **开发者模式** ，默认 `false` 状态
  - 在  **开发者模式**  下，所有调试地址，都将从  ` Constants.DEVELOPMENT_API_URL`   获取,此模式仅供  **API Server 服务端开发调试** 
  - 默认开发者  `ApiUrl` 为  `127.0.0.1`
  - 开发者也可以直接给  `Constants.DEVELOPMENT_API_URL` 赋值：` Constants.DEVELOPMENT_API_URL = "http://api.localhost.com";`
  
  ​                 

## 2.0.0 破坏性变更

| # | 变更项 | 说明 |
|---|--------|------|
| 1 | `/v3` 5 个方法替换 | `ActivationKey`→`ActivateAsync`、`CreateNetworkAuthentication`→`CreateAuthCardAsync`、`ReplaceBind`→`ReplaceBindAsync`、`CustomerRegister`→`RegisterCustomerAsync`、`Recharge`→`RechargeAsync`，统一返回 `V3Result<T>`；业务失败用 `Code` 1001~1016 表示，**不抛异常** |
| 2 | 新增 `/v3` 接口 | `GetAuthCardInfoAsync`（卡密详情）、`CheckLoginAsync`（登录态校验）；新增 `ServerTimeOffset` 服务器时间校准，修复本机时钟偏差导致的 10~20 秒时效校验失败 |
| 3 | `/v3` 有效期拆分 | `GetNumberOfDays` 不再降级（返回 `int`），新增 `GetNumberOfHours` / `GetNumberOfMinutes`（返回 `int`） |
| 4 | `/adm` 子账户登录 | 改为 agentKey 专属链接：`LoginAsync(user, password)` 仅主账户，子账户用 `LoginWithAgentKeyAsync(user, password, agentKey)`；旧 `LoginAsync(user, password, parentId, ct)` 重载已 `[Obsolete(..., true)]` 编译期禁用，`parentId` 与 `主账户#子账户` 拼接方式已废弃 |
| 5 | `/adm` 权限目录 | 改为服务端真源：`GetPermissionCatalogAsync()` 返回 `PermissionCatalogSnapshot`，**4 组 11 项**，`IsFromServer` 标记数据来源（`false` 表示服务端不可达、已回退本地镜像）；查看类改为"已分配任意实例即可查看"（`CanViewSoftwareList`） |
| 6 | `/adm` 新增接口 | `GetAgentEntryAsync` / `GetAgentKeyAsync` / `ResetAgentKeyAsync`；密码与安全 6 个接口（改密、找回、重置信息、重置密码、重置 openId、清除指纹）；`LogoutAsync`（服务端吊销 token） |
| 7 | 公开模型类型规范化 | 数字一律 `int` / `long`（可空 `int?` / `long?`），布尔一律 `true` / `false`，不再出现 `"y"` / `"n"` 与数字字符串：`UserInfo.License`→`HasLicense`、`AuthCardInfo.Status`→`IsActivated`、`AuthCardInfo.EndTime`→`EndTimeMs`（`long?`）、`CloudVariable.Status`→`Enabled`、`BlackWhiteItem.Type`→`BlackWhiteType` 枚举、`VisitPoint.Hours` 改为 `int` |
| 8 | 分页上限 | 100 → 200（`limit` 超过 200 自动截断并记录警告） |

## 快速开始

### **初始化**

#### **软件实例初始化**

```c#
using HaiTang.Library.Api2018k;
Update update = new();  // 实例化更新对象
var (isValid,softwareInfo) = await update.InitializationAsync("软件ID", "开发者密钥", "可选机器码");
// 如果设置了软件ID和开发者密钥的 SecureString 处理的话，可以直接使用 await update.InitializationAsync();
// 保留传参是要兼容旧接口。
```

- **参数**:
  - `ID`: 程序实例ID
  - `key`: 开发者密钥
  - `Code`: 机器码（可选，为空时自动获取）
- **返回值**: `(success.Mysoft)` - bool实例状态，Mysoft软件信息

#### **用户初始化**

```c#
var userInfo = await update.InitializationUserAsync( "邮箱", "密码","软件ID", "开发者密钥");
```

- email：邮箱
- password：密码
- `ID`: 程序实例ID
- `key`: 开发者密钥

## 软件实例方法

### 1. 检测软件实例状态

```c#
bool isValid = await update.GetSoftCheck();
```

- **返回值**: `bool` - 实例是否有效，已经合并到**InitializationAsyncvar();** 
- `var (isValid,_) = await update.InitializationAsync("软件ID", "开发者密钥", "可选机器码");`

### 2. 获取软件信息

#### 初始化后直接调用（没有缓存）

```c#
using HaiTang.Library.Api2018k;
Update update = new();  // 实例化更新对象
var softwareInfo = await update.InitializationAsync("软件ID", "开发者密钥", "可选机器码");

string softwareId = softwareInfo.softwareId;        	// 实例ID
string version = softwareInfo.versionNumber;       	// 版本号
string name = softwareInfo.softwareName;            	// 软件名称
string updateInfo = softwareInfo.versionInformation; 	// 更新内容
string notice = softwareInfo.notice;                	// 公告
string downloadLink = softwareInfo.downloadLink;    	// 下载链接
int visits = softwareInfo.numberOfVisits;        	// 访问量
bool isItEffective = softwareInfo.isItEffective ;       // 是否激活
long expirationDate = softwareInfo.expirationDate;	// 过期时间戳(毫秒)
```

#### 方法获取特定信息（带有缓存的获取信息）

```c#
var allInfo = await update.GetSoftAll();			// 返回格式化的JSON
string softwareId = await update.GetSoftwareID();        	// 实例ID
string version = await update.GetVersionNumber();       	// 版本号
string name = await update.GetSoftwareName();            	// 软件名称
string updateInfo = await update.GetVersionInformation();       // 更新内容
string notice = await update.GetNotice();                       // 公告
string downloadLink = await update.GetDownloadLink();    	// 下载链接
string visits = await update.GetNumberOfVisits();        	// 访问量
string minVersion = await update.GetMiniVersion();       	// 最低版本
```

### 3. 卡密相关操作

#### 检查卡密状态

```c#
bool isValid = await update.GetIsItEffective();
```

- **返回值**: `bool` - 卡密是否有效

#### 获取卡密信息

```c#
string expireDate = await update.GetExpirationDate();    // 过期时间戳
string remarks = await update.GetRemarks();              // 备注
int days = await update.GetNumberOfDays();               // 有效期天数（2.0.0 起不再降级）
int hours = await update.GetNumberOfHours();             // 有效期小时数（2.0.0 新增）
int minutes = await update.GetNumberOfMinutes();         // 有效期分钟数（2.0.0 新增）
string authId = await update.GetNetworkVerificationId(); // 卡密ID
```

#### 激活卡密

```c#
V3Result<string> activated = await update.ActivateAsync("卡密ID");
if (!activated.Success)
{
    // 业务失败以错误码返回，不抛异常（1001~1016，如 1013 已使用、1014 卡密异常）
    Console.WriteLine($"{activated.Code} {activated.Message}");
}
```

- **参数**: `authId` - 卡密ID（自动绑定当前机器码）
- **返回值**: `V3Result<string>` - `Success` 成功标志；`Code` 为 0（成功）/ 1001~1016（服务端业务错误）/ -1（SDK 侧网络、超时、解密失败）；`Message` 为中文提示
- 1.x 的 `ActivationKey` 已移除，请改用 `ActivateAsync`

#### 创建卡密

```c#
// day / hour / minute 全为空表示永久卡；成功时 Data.AuthId 为新卡密编号
V3Result<V3CreateAuthResult> created = await update.CreateAuthCardAsync(
    day: 30,
    remark: "测试卡密",
    bindCount: 2);
if (created.Success)
{
    Console.WriteLine($"新卡密：{created.Data!.AuthId}");
}
```

- **参数**:
  - `day`: 有效期天数（可空）
  - `hour`: 有效期小时数（可空）
  - `minute`: 有效期分钟数（可空）
  - `remark`: 卡密备注
  - `bindCount`: 换绑次数（可空，`null` 表示不限次）
- **返回值**: `V3Result<V3CreateAuthResult>`
- 软件实例由初始化上下文（软件ID + 开发者密钥）确定；请求时间戳使用 `ServerTimeOffset` 校准，超出服务端允许的 20 秒偏差返回 1016
- 1.x 的 `CreateNetworkAuthentication` 已移除，请改用 `CreateAuthCardAsync`

#### 解绑/换绑

```c#
V3Result<string> replaced = await update.ReplaceBindAsync("卡密ID", "新机器码"); // 传 null 表示仅解绑
```

- **参数**:
  - `authId`: 卡密ID
  - `machineCode`: 新机器码（`null` 则仅解绑）
- **返回值**: `V3Result<string>` - 失败时 `Code` 为 1015（已达最大换绑次数）、1011（卡密不存在）等
- 1.x 的 `ReplaceBind` 已移除，请改用 `ReplaceBindAsync`

#### 查询卡密详情（2.0.0 新增）

```c#
V3Result<V3AuthCardInfo> cardInfo = await update.GetAuthCardInfoAsync("卡密ID");
// 无需登录、无需激活即可查询；永久卡 Data.ExpireAt 为 null
```

#### 校验登录态（2.0.0 新增）

```c#
V3Result<V3LoginState> state = await update.CheckLoginAsync(refreshToken);
// state.Data.IsValid 表示登录态是否仍然有效；失效时 Success = false，Message = "登录状态已过期"
```

### 4. 云变量操作

#### 数据格式

服务端解密后的原始数据是 JSON 数组，每个元素包含 4 个字段：

```json
[
  {
    "key": "VersionNumber",
    "value": "1.0.0",
    "status": "y",
    "softwareId": "134A845E..."
  }
]
```

SDK 的 `GetCloudVarArray()` 会将其扁平化为 `{ "VersionNumber": "1.0.0" }` 格式。

> 2.0.0 起公开模型不再暴露 `"y"` / `"n"` 原始字符串：`status` 统一归一为 `bool Enabled`（`CloudVariable.Enabled`），上述 JSON 只存在于 internal 传输层。

#### 获取云变量

```c#
string value = await update.GetCloudVariables("变量名");
```

- **参数**: `VarName` - 云端变量名称
- **返回值**: `string` - 变量值

#### 获取所有云变量（返回 JSON 对象）

```c#
string jsonAll = await update.GetCloudVarArray();
// 返回格式: {"key1":"value1","key2":"value2"}
```

#### 设置/更新云变量

```c#
var (success, message) = await update.updateCloudVariables("变量名", "新值");
```

- **参数**:
  - `VarKey`: 变量名
  - `Value`: 变量值
- **返回值**: `(bool, string)` - (成功标志, 消息)

### 5. 其他操作

#### 发送消息

```c#
string response = await update.MessageSend("需要发送的消息");
// 返回服务器响应JSON 无实际意义
```

#### 检查强制更新

```c#
bool forceUpdate = await update.GetMandatoryUpdate();
```

#### 获取服务器时间戳

```c#
long timestamp = await update.GetTimeStamp();

// 服务器时间校准（2.0.0 新增）：本机时钟偏差会自动补偿到 /v3 的时效校验中
TimeSpan offset = Update.ServerTimeOffset;
```

#### 获取剩余使用时间

```c#
long remainingTime = await update.GetRemainingUsageTime();
```

- **返回值**:
  - `-1`: 永久
  - `0`: 已过期
  - `1`: 未注册
  - 其他: 剩余时间戳（毫秒）

#### 黑白名单验证

**白名单验证**

```c#
var (success, message) = await update.GetWhiteList("input");
```

- **参数**:
  - `input`:待检测文本
- **返回值**:`bool` `string`
  - `true`: 数据库中存在
  - `false`:数据库中不存在
  - `message`: 返回消息文本

**黑名单验证**

```c#
var (success, message) = await update.GetBlackList("input");
```

- **参数**:
  - `input`:待检测文本
- **返回值**:`bool` `string`
  - `true`: 数据库中存在
  - `false`:据库中不存在
  - `message`: 返回消息文本

## 用户管理方法

### 1. 用户注册

```c#
V3Result<bool> register = await update.RegisterCustomerAsync("email", "password", "nickName", "avatarUrl", "captcha");
if (!register.Success)
{
    Console.WriteLine(register.Message); // 如"该邮箱已被注册"
}
```

- **参数**:
  - `email`: 邮箱
  - `password`: 密码
  - `nickName`: 昵称（可选）
  - `avatarUrl`: 头像URL（可选）
  - `captcha`: 验证码（可选）
- **返回值**: `V3Result<bool>` - `Success` 为注册结果，失败时 `Message` 为服务端中文原因
- 1.x 的 `CustomerRegister` 已移除，请改用 `RegisterCustomerAsync`

### 2. 获取用户信息

#### 获取全部用户信息

```c#
var userInfoJson = await update.GetUserInfo();
// 返回格式化的JSON字符串
```

#### 获取特定用户信息

```c#
string userId = await update.GetUserId();          // 用户ID
string avatar = await update.GetUserAvatar();      // 用户头像
string nickname = await update.GetUserNickname();  // 用户昵称
string email = await update.GetUserEmail();        // 用户邮箱
int balance = await update.GetUserBalance();       // 账户余额/时长（2.0.0 起为 int）
bool license = await update.GetUserLicense();      // 是否授权（对应 UserInfo.HasLicense）
string loginTime = await update.GetUserTimeCrypt();// 登录时间戳
```

### 3. 卡密充值

```c#
V3Result<V3RechargeResult> recharge = await update.RechargeAsync("卡密ID");
// 为当前已登录客户续期，Data.Success 为服务端处理结果
```

- 1.x 的 `Recharge` 已移除，请改用 `RechargeAsync`

## 后台管理 SDK（AdminSdk）

`AdminSdk` 用于在客户端程序内直接操作 2018k 后台，开发者**无需登录网页后台**即可完成软件实例、卡密、子账户、云变量、黑白名单、客户、统计、消息、GitCode 配置等管理操作。

命名空间：`HaiTang.Library.Api2018k.SDK`

### 1. 与 Update 类的区别

| 项目 | `Update` | `AdminSdk` |
|---|---|---|
| 使用者 | 终端用户 / 授权校验 | 开发者（账号登录） |
| 接口前缀 | `/{版本}/` 公开接口 | `/adm/` 后台接口 |
| 鉴权方式 | 软件ID + 开发者密钥 | 账号密码登录 + `token`（子账户用 `agentKey` 专属链接登录） |
| 典型用途 | 更新、卡密激活、云变量读取 | 建实例、批量建卡、分配子账户 |

### 2. 快速开始

```c#
using HaiTang.Library.Api2018k.SDK;

// 建议用 using 包裹，Dispose 时会自动停止心跳
using var sdk = new AdminSdk(new AdminSdkOptions
{
    HeartbeatInterval = TimeSpan.FromMinutes(5), // 默认 5 分钟
    PersistSession = true,                        // DPAPI 加密落盘，下次免登录
    PersistPassword = true,                       // 保存密码，token 过期自动静默重登
    VerifyWriteOperations = true,                 // 写操作二次复查
    AutoRestoreSession = true                     // 惰性自动恢复本地会话
});

// 有本地会话时直接恢复；否则账号密码登录
if (!await sdk.TryRestoreSessionAsync())
{
    var login = await sdk.LoginAsync("你的账号", "你的密码");
    if (!login.Success)
    {
        Console.WriteLine($"登录失败：{login.Message}");
        return;
    }

    Console.WriteLine($"登录成功：{sdk.CurrentUserName}，子账户={login.Data!.IsSubUser}");
}

// 登录成功后心跳已自动启动，也可手动发一次
await sdk.HeartbeatAsync();
```

登录约束（SDK 与服务端一致）：账号至少 4 个字符、密码至少 6 个字符，均不能包含中文。

#### 子账户登录（agentKey 方式，2.0.0）

```c#
// 主账户登录
var login = await sdk.LoginAsync("mainUser", "password");
// 主账户获取子账户专属链接标识
var key = await sdk.GetAgentKeyAsync();
// 子账户登录（agentKey 由主账户分发）
var agentLogin = await sdk.LoginWithAgentKeyAsync("agentUser", "password", key.Data!);
```

- 旧的 `LoginAsync(user, password, parentId, ct)` 重载已 `[Obsolete(..., true)]` 编译期禁用，调用会直接编译失败；`parentId` 与 `主账户#子账户` 拼接方式已废弃。
- `agentKey` 可用 `ResetAgentKeyAsync()` 重新生成（旧标识立即失效），也可用 `GetAgentEntryAsync(key)` 反查归属主账户。

### 3. 返回值与异常模型

所有方法返回 `AdminApiResult<T>`，**业务失败不抛异常**：

```c#
public sealed class AdminApiResult<T>
{
    public bool Success { get; }    // 服务端 success
    public int Code { get; }        // /adm 接口当前恒为 0
    public string Message { get; }  // 失败时是服务端中文提示
    public T? Data { get; }         // 业务数据
    public string? RawData { get; } // 服务端原始 data 文本
    public bool Verified { get; }   // 写操作是否已二次复查
}
```

分页接口返回 `AdminPageResult<T>`（`List` / `Count` / `PageNum` / `Limit` / `TotalPages`），`Limit` 上限为 200（超出自动截断）。

`Update` 的 `/v3` 方法 2.0.0 起统一返回 `V3Result<T>`（`Success` / `Code` / `Message` / `Data` / `RawData`），业务失败同样不抛异常，以 `Code` 1001~1016 标识，`Code = -1` 表示 SDK 侧失败。

只有以下情况才抛出 `AdminApiException`：

| `Kind` | 触发场景 |
|---|---|
| `Network` | DNS 失败、连接被拒 |
| `Timeout` | 超过 `Timeout`（默认 30 秒） |
| `Unauthorized` | token 失效且静默重登失败、未登录调用业务方法 |
| `Server` | HTTP 5xx |
| `Serialization` | 响应无法解析 |
| `InvalidArgument` | 文件不存在等传输层参数问题 |

参数本身非法（ID 为空、数量越界、名称含 `|` 等）抛 `ArgumentException`，请求不会发出。

```c#
try
{
    var page = await sdk.GetSoftwareListAsync(pageNum: 1, limit: 20);
    if (!page.Success)
    {
        Console.WriteLine($"业务失败：{page.Message}");
    }
}
catch (AdminApiException ex) when (ex.Kind == AdminApiErrorKind.Unauthorized)
{
    // token 与密码都失效，需要重新输入账号密码
    Console.WriteLine($"需要重新登录：{ex.Message}");
}
catch (AdminApiException ex)
{
    Log.Error(ex, $"后台接口异常（{ex.Kind}，{ex.Endpoint}）");
}
```

### 4. 配置项（AdminSdkOptions）

| 属性 | 默认值 | 说明 |
|---|---|---|
| `BaseUrl` | `Constants.AdminBaseUrl` | 后台接口基地址 |
| `Timeout` | 30 秒 | 单次请求超时 |
| `HeartbeatInterval` | 5 分钟 | 心跳间隔；服务端在线键 TTL 为 300 秒，建议 4 分钟 |
| `PersistSession` | `true` | 是否 DPAPI 加密落盘 |
| `PersistPassword` | `true` | 是否连密码一起保存（决定能否静默重登） |
| `SessionFilePath` | `%LOCALAPPDATA%\HaiTang\AdminSdk\session.bin` | 会话文件路径 |
| `RetryCount` | 2 | 仅幂等查询接口的重试次数，写操作永不重试 |
| `VerifyWriteOperations` | `false` | 写操作后复查数据是否真正变化 |
| `ResponseEncryptionKey` | `null` | 服务端响应加密密钥（当前服务端未启用） |
| `AutoRestoreSession` | `false` | 首次业务调用时自动尝试恢复本地会话 |

### 5. 会话与账号

```c#
var me = await sdk.GetCurrentUserAsync();                    // 当前账号信息
var perm = await sdk.GetMyPermissionsAsync();                // 权限概览（主账户为 ["*"]），同时刷新缓存
var detail = await sdk.GetUserPermissionsAsync();            // 权限详情

// 权限缓存：登录 / 会话恢复 / 上述两接口后自动更新，可免网络判断
AdminPermissions? snap = sdk.Permissions;
bool canManageSoft = sdk.CanManageSoftware("your_software_id");
bool canCreateCard = sdk.HasPermission("authCreate");
bool allowed = sdk.Can("your_software_id", "authCreate");

// 恢复会话并顺带拿到权限（失败时 Success=false 并带原因）
var restored = await sdk.TryRestoreSessionWithPermissionsAsync();

// 权限目录：服务端为唯一真源（4 组 11 项 + 菜单规则）
var catalog = await sdk.GetPermissionCatalogAsync();
Console.WriteLine($"目录版本 {catalog.Data?.Version}，来源服务端={catalog.Data?.IsFromServer}");
foreach (var p in catalog.Data?.Items ?? new List<PermissionItem>())
    Console.WriteLine($"{p.Key} - {p.Title}（服务端强校验={p.IsEnforcedByServer}）");

// 查看类：已分配任意实例即可查看（不再单独设查看权限点）
bool canViewList = sdk.Permissions?.CanViewSoftwareList ?? false;

await sdk.UpdateUserInfoAsync(nick: "新昵称", email: "a@b.com", qq: "10000");

var finger = await sdk.LoginByFingerAsync("设备指纹");           // 指纹免密登录
await sdk.RegisterAsync("newuser", "123456", "new@b.com");        // 注册账号

sdk.StartHeartbeat(TimeSpan.FromMinutes(4));  // 手动启停（登录时已自动启动）
sdk.StopHeartbeat();
sdk.Logout();                                  // 仅清内存会话 + 删除本地会话文件

await sdk.LogoutAsync();                       // 2.0.0 新增：通知服务端吊销 token

// 子账户专属登录标识三件套（2.0.0 新增）
var agentKey = await sdk.GetAgentKeyAsync();                 // 获取本账户的 agentKey
var entry = await sdk.GetAgentEntryAsync(agentKey.Data!);    // 按 agentKey 反查归属主账户
var reset = await sdk.ResetAgentKeyAsync();                  // 重新生成，旧 key 立即失效

// 密码与安全 6 个接口（2.0.0 新增）
await sdk.ChangeMyPasswordAsync("旧密码", "新密码");          // 成功后服务端作废全部令牌，SDK 同步本地注销
await sdk.ForgotPasswordAsync("注册邮箱");                    // 发送重置验证码
var resetInfo = await sdk.GetPasswordResetInfoAsync("验证码"); // 查看待重置账号信息
await sdk.ResetPasswordByCodeAsync("验证码", "新密码");        // 用验证码重置密码
await sdk.ResetOpenIdAsync();                                 // 重置开发者 openId
await sdk.ClearFingerIdAsync();                               // 清除指纹，取消免密登录
```

### 6. 软件实例

```c#
// 分页查询
var page = await sdk.GetSoftwareListAsync(keyword: "助手", pageNum: 1, limit: 20);
if (page.Success && page.Data is { } p)
{
    Console.WriteLine($"共 {p.Count} 个，可上传={p.CanUpload}");
    foreach (var s in p.List)
    {
        Console.WriteLine($"{s.Name} v{s.Version}，访问 {s.Visit} 次");
    }
}

var all = await sdk.GetAllSoftwareAsync();                 // 全部实例（不分页）
var one = await sdk.GetSoftwareAsync("软件实例ID");          // 精确查询，Data 为 null 表示不存在

await sdk.CreateSoftwareAsync("我的软件", "1.0.0");          // 需 softCreate 权限

// 修改前先取回完整对象（服务端为整字段覆盖）
var info = (await sdk.GetSoftwareAsync("软件实例ID")).Data!;
info.Version = "1.0.1";
info.Remark = "修复若干问题";
info.LowVersion = "1.0.0";
info.Force = true;
await sdk.UpdateSoftwareAsync(info);

var visit = await sdk.GetSoftwareVisitAsync("软件实例ID");    // 按小时访问分布
var upload = await sdk.UploadSoftwareFileAsync(@"D:\setup.exe"); // 需先绑定 GitCode

await sdk.DeleteSoftwareAsync("软件实例ID");
```

`UpdateSoftwareAsync` 会提交全部字段，未赋值的字段会被清空，务必先查再改。

`UploadSoftwareFileAsync` 上传前会检查 `user-config` 是否已有 `gitcodeToken`，未绑定直接返回业务失败；服务端还要求账号注册满 3 天。

### 7. 卡密

```c#
// 批量创建：Day/Hour/Minute 全为 0 表示永久卡，Count 上限 100
var created = await sdk.CreateAuthCardsAsync(new CreateAuthCardOptions
{
    SoftwareId = "软件实例ID",
    Day = 30,
    Count = 10,
    Remark = "活动赠送",
    BindCount = 2
});
foreach (var authId in created.Data ?? new List<string>())
{
    Console.WriteLine($"已创建：{authId}");
}

// 分页查询
var cards = await sdk.GetAuthCardListAsync(new AuthCardQuery
{
    SoftwareId = "软件实例ID",
    Status = true,          // true=已激活，false=未激活，null=全部
    PageNum = 1,
    Limit = 20
});

// 只查已过期卡密
var expired = await sdk.GetAuthCardListAsync(new AuthCardQuery { QueryExpired = true });

// 按分配状态 / 子账户筛选（仅主账户有效）
var assigned = await sdk.GetAuthCardListAsync(new AuthCardQuery
{
    AssignStatus = true,
    Agent = "子账户名"
});

// 导出全部（不分页，注意内存）
var export = await sdk.ExportAuthCardsAsync(new AuthCardQuery { SoftwareId = "软件实例ID" });

await sdk.UpdateAuthCardRemarkAsync("卡密ID", "已作废");
await sdk.UpdateAuthCardBindCountAsync("卡密ID", 3);         // null 表示不限制
await sdk.CommitUnbindAsync("卡密ID");                        // 清空机器码
await sdk.CommitUnbindAsync("卡密ID", "新机器码");             // 换绑
await sdk.AssignAuthCardsToSubUserAsync(new[] { "卡密ID" }, "子账户名");

await sdk.DeleteAuthCardAsync("卡密ID");
await sdk.BatchDeleteAuthCardsAsync(new[] { "卡密ID1", "卡密ID2" });
```

说明：

- `AuthCardInfo.SoftwareId` 取自服务端 AUTH 集合的 `privateKey` 字段
- 到期时间为 `EndTimeMs`（`long?`，2.0.0 由 `EndTime` 更名）；为 `null` 或 0 表示永久卡或尚未激活，是否已激活看 `IsActivated`（原 `Status`）；`IsPermanent` / `IsExpired` / `Remaining` 为本地计算属性
- 导出接口只支持按 `day`、布尔状态、备注、卡密号、机器码过滤；小时/分钟与"仅已过期"条件会被忽略
- 分页 `Limit` 上限为 200（超出自动截断）

### 8. 子账户（代理）

```c#
// 创建：softwareIds / permissionTypes 传 ["*"] 表示全部权限
await sdk.CreateSubUserAsync(
    "agent01", "123456",
    email: "agent01@b.com",
    nick: "代理一号",
    softwareIds: new[] { "*" },
    permissionTypes: new[] { "authCreate", "authList" });

await sdk.UpdateSubUserAsync("agent01", nick: "代理一号（改）"); // 密码留空表示不修改

// 整体替换权限
await sdk.UpdateSubUserPermissionAsync("agent01",
    softwareIds: new[] { "软件实例ID" },
    permissionTypes: new[] { "*" });

// 增量增删
await sdk.AddSubUserSoftwareIdsAsync("agent01", new[] { "新软件ID" });
await sdk.RemoveSubUserSoftwareIdsAsync("agent01", new[] { "旧软件ID" });
await sdk.AddSubUserPermissionTypesAsync("agent01", new[] { "authDelete" });
await sdk.RemoveSubUserPermissionTypesAsync("agent01", new[] { "authCreate" });

var list = await sdk.GetSubUserListAsync(pageNum: 1, limit: 20);
Console.WriteLine($"子账户 {list.Data?.Count} 个，在线 {list.Data?.OnlineCount} 个");

var detail = await sdk.GetSubUserInfoAsync("agent01");
await sdk.DeleteSubUserAsync("agent01");
```

### 9. 云变量与黑白名单

```c#
// 云变量：整体覆盖写入（Enabled 对应服务端 status，2.0.0 起不再用 "y"/"n" 字符串）
var vars = await sdk.GetCloudVariablesAsync();
foreach (var v in vars.Data ?? new List<CloudVariable>())
{
    Console.WriteLine($"{v.Key} = {v.Value}（启用={v.Enabled}）");
}

await sdk.SaveCloudVariablesAsync(new[]
{
    new CloudVariable { Key = "VersionNumber", Value = "1.0.1", Enabled = true, SoftwareId = "" },
    new CloudVariable { Key = "Notice", Value = "今晚 23:00 维护", Enabled = true, SoftwareId = "" }
});

// 黑白名单：Type 为 BlackWhiteType 枚举（White / Black），softwareId 留空表示全部软件
var bw = await sdk.GetBlackWhiteListAsync();
await sdk.SaveBlackWhiteListAsync(new[]
{
    new BlackWhiteItem { Type = BlackWhiteType.White, Value = "内部测试机机器码", Remark = "测试机", SoftwareId = "" },
    new BlackWhiteItem { Type = BlackWhiteType.Black, Value = "异常机器码", Remark = "封禁", SoftwareId = "" }
});
```

### 10. 客户、统计、消息与 GitCode

```c#
// 客户
var customers = await sdk.GetCustomerListAsync(email: "user@b.com", pageNum: 1, limit: 20);
await sdk.DeleteCustomerAsync("客户ID");

// 数据总览
var count = await sdk.GetDataCountAsync();
Console.WriteLine($"激活数 {count.Data?.ActivationCount}，本月访问 {count.Data?.MonthCount}");

// 操作日志（time 必须是 2 个元素才会生效）
var events = await sdk.GetEventListAsync(new EventLogQuery
{
    Type = "system",
    Keyword = "卡密",
    TimeRange = new[] { "2026-12-01 00:00:00", "2026-12-28 23:59:59" },
    PageNum = 1,
    Limit = 20
});

// 留言板（服务端固定返回最新 40 条）
var msgs = await sdk.GetChatMessagesAsync();
await sdk.SendChatMessageAsync("今晚 23:00 停机维护，请提前保存");

// GitCode 绑定（上传安装包前必须先绑定）
var config = await sdk.GetUserConfigAsync();
if (string.IsNullOrEmpty(config.Data?.GitcodeToken))
{
    await sdk.BindGitCodeAsync("https://gitcode.com/用户名/仓库名", "访问令牌");
}
```

### 11. 完整示例：批量建卡并分配

```c#
using HaiTang.Library.Api2018k.SDK;

using var sdk = new AdminSdk(new AdminSdkOptions
{
    PersistSession = true,
    PersistPassword = true,
    AutoRestoreSession = true
});

if (!await sdk.TryRestoreSessionAsync())
{
    var login = await sdk.LoginAsync("账号", "密码");
    if (!login.Success)
    {
        Console.WriteLine(login.Message);
        return;
    }
}

// 1. 找到目标软件
var soft = await sdk.GetSoftwareAsync("软件实例ID");
if (soft.Data is null)
{
    Console.WriteLine("软件实例不存在");
    return;
}

// 2. 建 50 张 30 天卡，可换绑 2 次
var created = await sdk.CreateAuthCardsAsync(new CreateAuthCardOptions
{
    SoftwareId = soft.Data.SoftwareId,
    Day = 30,
    Count = 50,
    Remark = "渠道A",
    BindCount = 2
});

if (!created.Success || created.Data is null)
{
    Console.WriteLine($"建卡失败：{created.Message}");
    return;
}

// 3. 分配给子账户
var assign = await sdk.AssignAuthCardsToSubUserAsync(created.Data, "agent01");
Console.WriteLine(assign.Success ? assign.Data : assign.Message);
```

### 12. 注意事项

1. **业务失败不等于异常**：先判断 `Success`，再取 `Data`；`Message` 是服务端中文提示
2. **写操作可能"假成功"**：服务端删除/更新类接口的 `success` 恒为 true，建议开启 `VerifyWriteOperations`，并检查 `Verified`
3. **心跳间隔**：服务端在线状态键过期时间为 300 秒，5 分钟处于临界，建议 `HeartbeatInterval = 4 分钟`
4. **注销**：`Logout()` 只清本地会话与文件；需要服务端立即吊销 token 请用 2.0.0 新增的 `LogoutAsync()`
5. **会话文件含密码**：由 DPAPI 以当前用户身份加密，换 Windows 用户或换机器后无法解密，会退化为需重新登录
6. **子账户权限受限**：子账户调用主账户专属接口会被服务端拒绝，SDK 原样透传中文提示
7. **上传限制**：`UploadSoftwareFileAsync` 需要已绑定 GitCode，且服务端要求账号注册满 3 天
8. **不要在 UI 线程阻塞**：所有方法均为异步，请 `await` 或放到后台任务中

## 工具方法

### 1.常用方法

```c#
Tools.GetMachineCodeEx();  				// 获取机器码
Tools.GenerateRandomString(int length,int type);	// 生成随机字符
Tools.GenerateSalt(int length = 64);  			// 生成随机盐值，默认为64字节
Tools.Sha256(string input);				// 生成SHA256哈希值
Tools.Sha512(string input);				// 生成SHA512哈希值
Tools.upgrade(string downloadLink);		        // 启动更新程序
```

### 2.程序更新

```c#
Tools.upgrade(string downloadLink);	// 启动更新程序
```

### 3.AES加密 自动IV

```c#
Tools.Encrypt(string plainText,string key);	// AES加密
Tools.Decrypt(string cipherText, string key);	// AES解密
```

### 4.AES加密 自动IV带盐值和密码

```c#
Tools.Encrypt(string plainText, string password, string salt);	// AES加密
Tools.Decrypt(string cipherText, string password, string salt);	// AES解密
```

### 5.服务端AES加解密

```c#
Tools.ServerEncrypt(object data, string key);	// 2018k服务端AES加密
Tools.ServerDecrypt(string encryptedData, string key);	// 2018k服务端AES解密
```

- **参数**:
  - `data`: json对象
  - `key`: 开发者OpenId
  - `encryptedData`: 服务端传回加密字符串

- **返回值**: `string` 字符串格式

### 5.生成 RSA2 密钥对（同时返回 PEM 和 XML 格式）

```c#
Tools.GenerateRsa2KeyPair(int keySize = 2048);	// 默认长度2048
```

- **参数**:
  - `keySize`: 密钥长度（密钥长度必须在512~16384之间）

```c#
try
{
    // 生成默认长度（2048位）的RSA2密钥对
    Rsa2KeyPair keyPair = Tools.GenerateRsa2KeyPair();
    
    // 使用生成的密钥对
    Console.WriteLine("公钥（PEM格式）：");
    Console.WriteLine(keyPair.PublicKeyPem);
    
    Console.WriteLine("\n私钥（PEM格式）：");
    Console.WriteLine(keyPair.PrivateKeyPem);
    
    Console.WriteLine("\n公钥（XML格式）：");
    Console.WriteLine(keyPair.PublicKeyXml);
    
    Console.WriteLine("\n私钥（XML格式）：");
    Console.WriteLine(keyPair.PrivateKeyXml);
    
    Console.WriteLine($"\n密钥长度：{keyPair.KeySize} 位");
}
catch (ArgumentException ex)
{
    Console.WriteLine($"参数错误：{ex.Message}");
}
```

### 6.生成 RSA2 密钥对 (仅返回 PEM 格式的字符串元组)

```c#
Tools.GenerateRsa2PemKeys(out string privateKeyPem, out string publicKeyPem, int keySize = 2048);	// 默认长度2048
```

- **参数**:
  - `privateKeyPem`: 要输出的私钥变量
  - `publicKeyPem`: 要输出的公钥变量
  - `keySize`: 密钥长度

```c#
try
{
    //  默认密钥长度（2048位）
    Tools.GenerateRsa2PemKeys(out string privateKeyPem, out string publicKeyPem);
    
    Console.WriteLine("公钥（PEM格式）：");
    Console.WriteLine(publicKeyPem);
    Console.WriteLine($"公钥长度：{publicKeyPem.Length} 字符");
    
    Console.WriteLine("\n私钥（PEM格式）：");
    Console.WriteLine(privateKeyPem);
    Console.WriteLine($"私钥长度：{privateKeyPem.Length} 字符");
}
catch (ArgumentException ex)
{
    Console.WriteLine($"参数错误：{ex.Message}");
}
```

### 7. 生成 RSA2 密钥对 (仅返回 XML 格式的字符串元组)

```c#
Tools.GenerateRsa2XmlKeys(out string privateKeyXml, out string publicKeyXml, int keySize = 2048);	// 默认长度2048
```

- **参数**:
  - `privateKeyXml`: 要输出的私钥变量
  - `publicKeyXml`: 要输出的公钥变量
  - `keySize`: 密钥长度

```c#
try
{
    // 使用默认密钥长度（2048位）
    Tools.GenerateRsa2XmlKeys(out string privateKeyXml, out string publicKeyXml);
    
    Console.WriteLine("公钥（XML格式）：");
    Console.WriteLine(publicKeyXml);
    Console.WriteLine($"公钥长度：{publicKeyXml.Length} 字符");
    
    Console.WriteLine("\n私钥（XML格式）：");
    Console.WriteLine(privateKeyXml);
    Console.WriteLine($"私钥长度：{privateKeyXml.Length} 字符");
}
catch (ArgumentException ex)
{
    Console.WriteLine($"参数错误：{ex.Message}");
}

```



### Log日志类方法

Log 类是一个静态日志工具类，提供按天分割的日志文件记录功能。日志文件默认存储在应用程序根目录下的 `Logs` 文件夹中

#### 日志格式

```c#
{时间戳} [{日志级别}] {类名}.{方法名} - {消息内容} {异常信息}
示例：2025-12-01 15:02:46.1234 [INFO] OrderService.ProcessOrder - 开始处理订单 #1001
```

#### 类方法

##### `Debug(string message)`

**描述**
记录 Debug 级别的日志消息，通常用于开发阶段的调试信息记录。

**参数**

- `message` (string): 要记录的调试信息

**调用示例**

```c#
// 记录调试信息
Log.Debug("开始处理用户请求，参数: {param}");
Log.Debug("缓存命中率: {rate}%");
Log.Debug("内存使用情况: {used}/{total} MB");
```

**输出示例**

```tex
2025-12-01 15:02:46.1234 [DEBUG] UserController.GetUser - 开始处理用户请求，参数: 2345
2025-12-01 15:02:47.2345 [DEBUG] CacheManager.GetData - 缓存命中率: 85.5%
2025-12-01 15:02:48.3456 [DEBUG] MemoryMonitor.Check - 内存使用情况: 512/1024 MB
```

##### `Info(string message)`

**描述**
记录 Info 级别的日志消息，用于记录应用程序的正常运行状态信息。

**参数**

- `message` (string): 要记录的一般信息

**调用示例**

```c#
// 记录应用程序状态信息
Log.Info("应用程序启动成功");
Log.Info("用户 'admin' 登录系统");
Log.Info("数据库连接池初始化完成，连接数: {count}");
Log.Info("定时任务执行完成，耗时: {elapsed}ms");
```

**输出示例**

```tex
2025-12-01 15:02:46.1234 [INFO] Program.Main - 应用程序启动成功
2025-12-01 15:02:47.2345 [INFO] AuthService.Login - 用户 'admin' 登录系统
2025-12-01 15:02:48.3456 [INFO] DatabasePool.Initialize - 数据库连接池初始化完成，连接数: 20
2025-12-01 15:02:49.4567 [INFO] Scheduler.Execute - 定时任务执行完成，耗时: 1250ms
```

##### `Warn(string message)`

**描述**
记录 Warn 级别的日志消息，用于记录可能需要关注的潜在问题或异常情况。

**参数**

- `message` (string): 要记录的警告信息

**调用示例**

```c#
// 记录警告信息
Log.Warn("数据库连接池使用率过高: {percentage}%");
Log.Warn("API响应时间超过阈值: {time}ms (阈值: {threshold}ms)");
Log.Warn("配置文件 {file} 不存在，使用默认配置");
Log.Warn("磁盘空间不足，剩余: {freeSpace}GB");
```

**输出示例**

```tex
2025-12-01 15:02:46.1234 [WARN] DatabasePool.Monitor - 数据库连接池使用率过高: 85%
2025-12-01 15:02:47.2345 [WARN] ApiMonitor.CheckResponse - API响应时间超过阈值: 1200ms (阈值: 1000ms)
2025-12-01 15:02:48.3456 [WARN] ConfigManager.Load - 配置文件 appsettings.custom.json 不存在，使用默认配置
2025-12-01 15:02:49.4567 [WARN] DiskMonitor.Check - 磁盘空间不足，剩余: 2.5GB
```

##### `Error(string message)`

**描述**
记录 Error 级别的日志消息，用于记录不影响应用程序继续运行的错误。

**参数**

- `message` (string): 要记录的错误信息

**调用示例**

```c#
// 记录错误信息（无异常）
Log.Error("文件上传失败：文件大小超过限制");
Log.Error("用户权限验证失败，用户ID: {userId}");
Log.Error("API请求失败，HTTP状态码: {statusCode}");
Log.Error("数据验证失败，字段 '{field}' 格式错误");
```

**输出示例**

```tex
2025-12-01 15:02:46.1234 [ERROR] FileService.Upload - 文件上传失败：文件大小超过限制
2025-12-01 15:02:47.2345 [ERROR] AuthService.CheckPermission - 用户权限验证失败，用户ID: 12345
2025-12-01 15:02:48.3456 [ERROR] ApiClient.Request - API请求失败，HTTP状态码: 404
2025-12-01 15:02:49.4567 [ERROR] Validator.Validate - 数据验证失败，字段 'email' 格式错误
```

##### `Error(Exception ex, string message)`

**描述**
记录 Error 级别的日志消息，包含异常详细信息，用于记录包含异常详细信息的错误。

**参数**

- `ex` (Exception): 相关的异常对象
- `message` (string): 要记录的错误描述信息

**调用示例**

```c#
try
{
    // 可能抛出异常的代码
    var result = ProcessData(input);
}
catch (ArgumentNullException ex)
{
    Log.Error(ex, "数据处理失败：输入参数为空");
}
catch (FormatException ex)
{
    Log.Error(ex, "数据格式转换失败");
}
catch (IOException ex)
{
    Log.Error(ex, "文件读写操作失败");
}
catch (Exception ex)
{
    Log.Error(ex, "处理过程中发生未知错误");
}
```

**输出示例**

```tex
2025-12-01 15:02:46.1234 [ERROR] DataProcessor.Process - 数据处理失败：输入参数为空 
System.ArgumentNullException: 值不能为 null。
参数名: input
   在 DataProcessor.ValidateInput(String input) 位置 DataProcessor.cs:行号 42
   在 DataProcessor.Process(String input) 位置 DataProcessor.cs:行号 25

2025-12-01 15:02:47.2345 [ERROR] Converter.ConvertToInt - 数据格式转换失败 
System.FormatException: 输入字符串的格式不正确。
   在 System.Number.StringToNumber(String str, NumberStyles options, NumberBuffer& number, NumberFormatInfo info, Boolean parseDecimal)
   在 Converter.ConvertToInt(String value) 位置 Converter.cs:行号 18

2025-12-01 15:02:48.3456 [ERROR] FileService.ReadFile - 文件读写操作失败 
System.IO.IOException: 文件 'C:\data\config.json' 正由另一进程使用，因此该进程无法访问此文件。
   在 System.IO.FileStream.ValidateFileHandle(SafeFileHandle fileHandle)
   在 FileService.ReadFile(String path) 位置 FileService.cs:行号 33
```

##### `Fatal(string message)`

**描述**
记录 Fatal 级别的日志消息，用于记录导致应用程序无法继续运行的严重错误。

**参数**

- `message` (string): 要记录的严重错误信息

**调用示例**

```c#
// 记录致命错误
Log.Fatal("数据库连接完全失败，应用程序无法启动");
Log.Fatal("关键配置文件缺失，系统无法运行");
Log.Fatal("系统内存耗尽，应用程序即将崩溃");
Log.Fatal("未处理的异常导致应用程序终止");
```

**输出示例**

```tex
2025-12-01 15:02:46.1234 [FATAL] Program.Main - 数据库连接完全失败，应用程序无法启动
2025-12-01 15:02:47.2345 [FATAL] ConfigManager.Initialize - 关键配置文件缺失，系统无法运行
2025-12-01 15:02:48.3456 [FATAL] MemoryManager.Allocate - 系统内存耗尽，应用程序即将崩溃
2025-12-01 15:02:49.4567 [FATAL] GlobalExceptionHandler.Handle - 未处理的异常导致应用程序终止
```

#### 全局捕获异常

对于没捕获的异常记录，我们可以试着在全局异常捕获中记录未处理的异常，方便以后在日志中查看未知异常

##### 1. 控制台应用程序

```c#
using System;
using System.Threading.Tasks;
using HaiTang.Library.Api2018k;

class Program
{
    static void Main(string[] args)
    {
        try
        {
            // 设置全局异常处理
            AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
            {
                var exception = e.ExceptionObject as Exception;
                if (exception != null)
                {
                    Log.Fatal($"未处理的应用程序域异常，应用程序将{(e.IsTerminating ? "终止" : "继续")}");
                    Log.Error(exception, "异常详情");
                }
                
                Console.WriteLine("发生严重错误，请查看日志文件。");
            };

            // 处理异步任务异常
            TaskScheduler.UnobservedTaskException += (sender, e) =>
            {
                e.SetObserved(); // 避免进程崩溃
                Log.Error(e.Exception, "未观察到的异步任务异常");
            };

            Log.Info("控制台应用程序启动");
            
            // 模拟业务逻辑
            RunApplication();
            
            Log.Info("应用程序正常结束");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "主线程异常");
            Console.WriteLine($"应用程序异常：{ex.Message}");
        }
    }

    static void RunApplication()
    {
        // 正常业务代码
        Log.Debug("执行业务逻辑");
        
        // 模拟一个会抛出异常的操作
        Console.WriteLine("请输入一个数字进行测试：");
        var input = Console.ReadLine();
        
        // 触发一个异常（会被全局异常处理器捕获）
        Task.Run(() =>
        {
            throw new InvalidOperationException("后台任务中的异常");
        });

        // 主线程中故意抛出异常
        if (string.IsNullOrEmpty(input))
        {
            throw new ArgumentNullException(nameof(input), "输入不能为空");
        }
    }
}
```

##### 2. WinForms 应用程序

```c#
using System;
using System.Windows.Forms;
using HaiTang.Library.Api2018k;

namespace WinFormsApp
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            // 设置UI线程异常处理
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (sender, e) =>
            {
                Log.Error(e.Exception, "UI线程未处理异常");
                MessageBox.Show($"发生错误：{e.Exception.Message}\n\n详细信息已记录到日志。",
                    "系统错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };

            // 设置非UI线程异常处理
            AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
            {
                var exception = e.ExceptionObject as Exception;
                if (exception != null)
                {
                    Log.Fatal($"非UI线程未处理异常，应用程序将{(e.IsTerminating ? "终止" : "继续")}");
                    Log.Error(exception, "异常详情");
                }
            };

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            
            Log.Info("WinForms应用程序启动");
            Application.Run(new MainForm());
            Log.Info("WinForms应用程序结束");
        }
    }

    public partial class MainForm : Form
    {
        public MainForm()
        {
            InitializeComponent();
            
            // 添加一个会抛出异常的按钮
            var btnThrow = new Button
            {
                Text = "点击抛出异常",
                Location = new System.Drawing.Point(20, 20),
                Size = new System.Drawing.Size(150, 30)
            };
            
            btnThrow.Click += (sender, e) =>
            {
                try
                {
                    throw new InvalidOperationException("按钮点击触发的异常");
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "按钮点击异常");
                    MessageBox.Show($"操作失败：{ex.Message}");
                }
            };
            
            this.Controls.Add(btnThrow);
        }
    }
}
```

##### 3. WPF 应用程序

```xaml
<!-- App.xaml -->
<Application x:Class="WpfApp.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             Startup="Application_Startup"
             DispatcherUnhandledException="Application_DispatcherUnhandledException"
             Exit="Application_Exit">
</Application>
```

```c#
using System;
using System.Windows;
using System.Windows.Threading;
using HaiTang.Library.Api2018k;

namespace WpfApp
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            
            // 应用程序域异常处理
            AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
            {
                var exception = args.ExceptionObject as Exception;
                if (exception != null)
                {
                    Log.Fatal($"应用程序域未处理异常，应用程序将{(args.IsTerminating ? "终止" : "继续")}");
                    Log.Error(exception, "异常详情");
                }
            };

            // 异步任务异常处理
            TaskScheduler.UnobservedTaskException += (sender, args) =>
            {
                args.SetObserved();
                Log.Error(args.Exception, "未观察到的异步任务异常");
            };

            Log.Info("WPF应用程序启动");
            
            // 创建主窗口
            var mainWindow = new MainWindow();
            mainWindow.Show();
        }

        private void Application_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            e.Handled = true; // 阻止应用程序崩溃
            
            Log.Error(e.Exception, "UI线程未处理异常");
            
            var result = MessageBox.Show(
                $"发生错误：{e.Exception.Message}\n\n是否继续运行应用程序？",
                "应用程序错误",
                MessageBoxButton.YesNo,
                MessageBoxImage.Error);
            
            if (result == MessageBoxResult.No)
            {
                Shutdown(1);
            }
        }

        private void Application_Exit(object sender, ExitEventArgs e)
        {
            Log.Info("WPF应用程序退出");
        }
    }

    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            Log.Info("主窗口初始化完成");
            
            // 添加抛出异常的按钮
            var btnThrow = new System.Windows.Controls.Button
            {
                Content = "点击抛出异常",
                Width = 150,
                Height = 30,
                Margin = new Thickness(20)
            };
            
            btnThrow.Click += (sender, e) =>
            {
                try
                {
                    throw new InvalidOperationException("WPF按钮点击异常");
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "按钮点击异常");
                    MessageBox.Show($"操作失败：{ex.Message}", "错误", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            };
            
            this.Content = btnThrow;
        }
    }
}
```

## 缓存机制

### 软件信息缓存

- 缓存时间: 5分钟
- 相关方法:
  - `GetCachedSoftwareInfo()`: 获取缓存
  - `SetCachedSoftwareInfo()`: 设置缓存
  - `IsCacheValid()`: 检查缓存有效性
  - `ClearStaticCache()`: 清除缓存

### 用户信息缓存

- 缓存时间: 5分钟
- 相关方法:
  - `GetCachedUserInfo()`: 获取缓存
  - `SetCachedUserInfo()`: 设置缓存
  - `IsUserCacheValid()`: 检查缓存有效性
  - `ClearUserCache()`: 清除缓存

## 故障转移机制

### 健康检测

- 自动检测 API 地址健康状态
- 5分钟缓存检测结果
- 支持多个备用地址自动切换

### 网络检查

- 自动检测网络连接状态
- 网络不可用时返回 NULL;

## 注意事项

1. **初始化顺序**: 调用具体方法前需要先调用对应的初始化方法
2. **异步操作**: 所有API调用都是异步的，需要使用 `await`
3. **错误处理**: 建议对每个API调用进行异常捕获
4. **网络状态**: 在网络不稳定时可能有重试机制
5. **缓存**: 注意缓存可能导致数据不是实时最新的
6. **线程安全**: 大多数方法是线程安全的，但建议避免并发初始化

## 示例代码

### 完整软件验证流程

```c#
using HaiTang.Library.Api2018k;
Update update = new();  // 实例化更新对象

// 1. 初始化并检查软件状态
var softwareInfo = await update.InitializationAsync("your_software_id", "your_developer_key");
if (softwareInfo == null)
{
    Console.WriteLine("软件初始化失败");
    return;
}

// 2. 检查卡密状态
if (await update.GetIsItEffective())
{
    Console.WriteLine("卡密有效");
    
    // 3. 获取软件信息
    string version = await update.GetVersionNumber();
    string notice = await update.GetNotice();
    
    // 4. 检查是否需要更新
    if (await update.GetMandatoryUpdate())
    {
        string downloadLink = await update.GetDownloadLink();
        Tools.upgrade(downloadLink);
        // 退出当前应用程序
		Application.Exit();
    }
}
else
{
    Console.WriteLine("卡密无效或已过期");
}
```

### 用户登录和充值

```c#
// 1. 用户初始化
var userInfo = await update.InitializationUserAsync("software_id", "developer_key", "email", "password");

// 2. 获取用户信息
string nickname = await update.GetUserNickname();
string balance = await update.GetUserBalance();

// 3. 卡密充值
V3Result<V3RechargeResult> rechargeResult = await update.RechargeAsync("card_id");
```

这个调用手册涵盖了 HaiTang.Library.Api2018k.Update 类的主要公开 API 方法，包括参数说明、返回值说明和使用示例。使用时请根据实际需求选择合适的API方法。