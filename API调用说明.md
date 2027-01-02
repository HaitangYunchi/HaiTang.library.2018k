# HaiTang.Library.2018k API 调用说明

## 概述

本文档详细介绍 HaiTang.Library.2018k 类库的 API 使用方法，包含代码示例和调用示例。

---

## 目录

1. [命名空间](#1-命名空间)
2. [核心类说明](#2-核心类说明)
3. [软件管理 API](#3-软件管理-api)
4. [用户管理 API](#4-用户管理-api)
5. [卡密验证 API](#5-卡密验证-api)
6. [云变量 API](#6-云变量-api)
7. [黑白名单 API](#7-黑白名单-api)
8. [工具类 API](#8-工具类-api)
9. [配置说明](#9-配置说明)
10. [完整示例](#10-完整示例)
11. [注意事项](#11-注意事项)
12. [后台管理 SDK（AdminSdk）](#12-后台管理-sdkadminsdk)
13. [Bilibili 服务（扫码登录与用户信息）](#13-bilibili-服务扫码登录与用户信息)

---

## 1. 命名空间

```csharp
using HaiTang.Library.Api2018k;
using HaiTang.Library.Api2018k.Models;
using HaiTang.Library.Api2018k.SDK;      // 后台管理 SDK（第 12 章）
using HaiTang.Library.Api2018k.Bilibili; // Bilibili 服务（第 13 章）
```

---

## 2. 核心类说明

| 类名 | 说明 |
|------|------|
| `Update` | 主 API 类，提供软件更新、用户管理、卡密验证等功能，实现 `IDisposable` |
| `Tools` | 静态工具类：机器码、AES/RSA 加解密、哈希、随机字符串、密钥/盐值生成、SecureString 凭据 |
| `Constants` | 全局配置与常量：API 地址、开发模式、邮箱/密码（`SecureString`）等 |
| `Mysoft` | 软件信息模型 |
| `UserInfo` | 用户信息模型 |
| `Tools.Rsa2KeyPair` | RSA2 密钥对（PEM / XML 四种形式） |
| `AdminSdk` / `AdminSdkOptions` / `AdminApiResult<T>` | 后台管理 SDK，详见第 12 章 |
| `BilibiliCookieService` / `BilibiliUserService` | Bilibili 扫码登录与用户信息查询，详见第 13 章 |

---

## 3. 软件管理 API

### 3.1 初始化软件实例

**方法签名**:
```csharp
public async Task<(bool Success, Mysoft? config)> InitializationAsync(
    string? ID = null, 
    string? key = null, 
    string? Code = null
)
```

**参数说明**:
| 参数 | 类型 | 必填 | 说明 |
|------|------|:---:|------|
| `ID` | `string` | 否 | 软件ID |
| `key` | `string` | 否 | 开发者密钥 |
| `Code` | `string` | 否 | 机器码（自动获取） |

**返回值**:
- `Success`: 是否初始化成功
- `config`: 软件配置信息

**示例**:
```csharp
using (var update = new Update())
{
    var (success, config) = await update.InitializationAsync(
        ID: "your_software_id",
        key: "your_developer_key"
    );
    
    if (success)
    {
        Console.WriteLine($"软件名称: {config.softwareName}");
        Console.WriteLine($"版本号: {config.versionNumber}");
    }
    else
    {
        Console.WriteLine("初始化失败");
    }
}
```

### 3.2 获取软件信息

#### 3.2.1 读取方法一览

> 除 `GetRemainingUsageTime` 外，所有读取方法内部都会调用一次 `InitializationAsync()`，其结果带 5 分钟缓存。

| 方法 | 返回 | 说明 |
|------|------|------|
| `GetSoftAll()` | `Mysoft` | 获取全部软件配置 |
| `GetSoftCheck()` | `bool` | **已过时**（合并进 `InitializationAsync`），仅产生编译警告 |
| `GetSoftwareID()` | `string` | 软件ID |
| `GetSoftwareName()` | `string` | 软件名称 |
| `GetVersionNumber()` | `string` | 最新版本号 |
| `GetVersionInformation()` | `string` | 版本更新说明 |
| `GetMiniVersion()` | `string` | 最低允许版本 |
| `GetNotice()` | `string` | 公告 |
| `GetDownloadLink()` | `string` | 下载地址 |
| `GetNumberOfVisits()` | `string` | 访问次数 |
| `GetIsItEffective()` | `bool` | 授权是否有效 |
| `GetExpirationDate()` | `string` | 到期时间 |
| `GetRemarks()` | `string` | 备注 |
| `GetNumberOfDays()` | `int` | 可用天数（只取 `numberOfDays`，**不再按"天 > 小时 > 分钟"降级**；10 小时卡返回 0） |
| `GetNumberOfHours()` | `int` | 可用小时数（只取 `numberOfHours`，0 表示未按小时设置） |
| `GetNumberOfMinutes()` | `int` | 可用分钟数（只取 `numberOfMinutes`，0 表示未按分钟设置） |
| `GetMandatoryUpdate()` | `bool` | 是否强制更新 |
| `GetSoftwareMd5()` | `string` | 软件文件 MD5 |
| `GetNetworkVerificationId()` | `string` | 网络验证ID |
| `GetTimeStamp()` | `long` | 服务端时间戳 |
| `GetNetworkCode()` | `string` | 网络验证码 |
| `GetRemainingUsageTime()` | `long` | 剩余使用时间，见 3.2.2 |

```csharp
string version = await update.GetVersionNumber();
bool effective = await update.GetIsItEffective();
int days = await update.GetNumberOfDays();     // 只取 numberOfDays
int hours = await update.GetNumberOfHours();   // 只取 numberOfHours
int minutes = await update.GetNumberOfMinutes(); // 只取 numberOfMinutes
string md5 = await update.GetSoftwareMd5();
```

> 三个方法返回类型均为 `Task<int>`，彼此独立、互不降级：拿到"10 小时"卡密时 `GetNumberOfDays()` 为 0，请改用 `GetNumberOfHours()`。

#### 3.2.2 获取剩余使用时间

```csharp
long remainingTime = await update.GetRemainingUsageTime();
// 返回值说明:
// -1: 永久有效
//  0: 已过期
//  1: 未激活 / 初始化失败
// >0: 剩余毫秒数
```

> 该方法内部会重新执行一次初始化，高频轮询请自行缓存结果。

#### 3.2.3 服务器时间校准

```csharp
public static TimeSpan ServerTimeOffset { get; private set; } = TimeSpan.Zero;
```

| 项 | 说明 |
|------|------|
| 含义 | 服务器时间校准偏移量（`服务端时间 - 本机 UTC 时间`） |
| 采样来源 | `obtainSoftware` 返回的 `timeStamp`，保留最近 **3 次**采样，取**中位数** |
| 未采样时 | `TimeSpan.Zero`，即回退本机 UTC 时间 |
| 用途 | 创建卡密等带时效校验的请求使用 `本机 UTC + ServerTimeOffset` 作为请求时间戳，规避本机时钟偏差导致的"请求数据已经过期"（`1016`） |

> 该属性由库内部自动维护，业务代码只读；`InitializationAsync()` 成功执行后即会产生采样值。

---

## 4. 用户管理 API

### 4.1 用户注册

**方法签名**:
```csharp
public async Task<V3Result<bool>> RegisterCustomerAsync(
    string email,
    string password,
    string? nickName = null,
    string? avatarUrl = null,
    string? captcha = null,
    CancellationToken ct = default
)
```

**参数说明**:
| 参数 | 类型 | 必填 | 说明 |
|------|------|:---:|------|
| `email` | `string` | 是 | 注册邮箱；为空抛 `ArgumentException` |
| `password` | `string` | 是 | 登录密码；为空抛 `ArgumentException` |
| `nickName` | `string?` | 否 | 昵称 |
| `avatarUrl` | `string?` | 否 | 头像地址 |
| `captcha` | `string?` | 否 | 验证码（服务端启用校验时必填） |

**返回值**：`V3Result<bool>`，`Success = true` 即注册成功；失败时 `Message` 为服务端中文原因（如"该邮箱已被注册"），**不抛异常**。

**示例**:
```csharp
V3Result<bool> registered = await update.RegisterCustomerAsync(
    email: "user@example.com",
    password: "password123",
    nickName: "用户名"
);

if (!registered.Success)
{
    Console.WriteLine($"注册失败（{registered.Code}）：{registered.Message}");
}
```

> 旧的 `CustomerRegister(...)`（返回 `Task<bool>`）已在 2.0.0 删除，**无兼容层**，请改用 `RegisterCustomerAsync(...)`。

### 4.2 用户登录

**方法签名**:
```csharp
public async Task<UserInfo> InitializationUserAsync(
    string email, 
    string password,
    string? ID = null, 
    string? key = null
)
```

**示例**:
```csharp
UserInfo userInfo = await update.InitializationUserAsync(
    email: "user@example.com",
    password: "password123",
    ID: "your_software_id",
    key: "your_developer_key"
);

if (!string.IsNullOrEmpty(userInfo.Email))
{
    Console.WriteLine($"用户ID: {userInfo.CustomerId}");
    Console.WriteLine($"余额: {userInfo.Balance}");
}
```

### 4.3 获取用户信息

#### 4.3.1 获取用户ID
```csharp
string userId = await update.GetUserId();
```

#### 4.3.2 获取用户昵称
```csharp
string nickname = await update.GetUserNickname();
```

#### 4.3.3 获取用户余额
```csharp
int balance = await update.GetUserBalance();
```

#### 4.3.4 获取许可证状态
```csharp
bool hasLicense = await update.GetUserLicense();
```

#### 4.3.5 获取完整用户信息
```csharp
UserInfo user = await update.GetUserInfo();
```

#### 4.3.6 获取头像 / 邮箱
```csharp
string avatar = await update.GetUserAvatar();
string email = await update.GetUserEmail();
```

#### 4.3.7 获取时间凭证
```csharp
string timeCrypt = await update.GetUserTimeCrypt();
```

### 4.4 用户充值

**方法签名**:
```csharp
public async Task<V3Result<V3RechargeResult>> RechargeAsync(
    string authId,
    CancellationToken ct = default
)
```

**参数说明**:
| 参数 | 类型 | 必填 | 说明 |
|------|------|:---:|------|
| `authId` | `string` | 是 | 卡密编号；为空抛 `ArgumentException` |
| `ct` | `CancellationToken` | 否 | 取消令牌 |

**返回值**：`V3Result<V3RechargeResult>`，`V3RechargeResult` 字段：

| 字段 | 类型 | 说明 |
|------|------|------|
| `Success` | `bool` | 服务端是否处理成功 |
| `Message` | `string` | 服务端提示信息 |

**示例**:
```csharp
V3Result<V3RechargeResult> recharge = await update.RechargeAsync("AUTH_CODE_123");
if (recharge.Success && recharge.Data is { Success: true } data)
{
    Console.WriteLine($"充值成功：{data.Message}");
}
else
{
    Console.WriteLine($"充值失败（{recharge.Code}）：{recharge.Message}");
}
```

> 充值对象为**当前登录客户**（内部用 `GetUserId()` 取客户 ID），请先调用 `InitializationUserAsync(...)` 完成用户登录。
> 旧的 `Recharge(...)`（返回 `Task<string>`）已在 2.0.0 删除，**无兼容层**。

---

## 5. 卡密验证 API

> **2.0.0 破坏性变更**：`/v3` 卡密相关接口已全部重写。旧的 `ActivationKey`、`CreateNetworkAuthentication`、`ReplaceBind` 三个方法**已删除，无兼容层**；`CreateNetworkAuthentication` 的 `bindCount` 参数由 `string?` 改为 `int?`。

#### 统一返回模型 `V3Result<T>`

命名空间 `HaiTang.Library.Api2018k.Models`，所有 `/v3` 请求统一用它承载结果：

| 成员 | 类型 | 说明 |
|------|------|------|
| `Success` | `bool` | 服务端是否返回成功 |
| `Code` | `int` | `0` 成功；`1001`~`1016` 为服务端业务错误码；`-1` 表示 SDK 侧失败（网络、超时、解密失败） |
| `Message` | `string` | 提示文案，业务失败时为服务端中文原因 |
| `Data` | `T?` | 业务数据，失败时多为 `null` |
| `RawData` | `string` | 服务端原始响应文本，便于排查（`[JsonIgnore]`，**不参与序列化**） |

- 静态构造：`V3Result<T>.Ok(T data, string message = "请求成功", int code = 0)`、`V3Result<T>.Fail(int code, string? message = null)`（`message` 传 `null` 时自动取 `V3ErrorCode` 内置文案）。
- **业务失败不抛异常**：失败一律通过 `Success` / `Code` / `Message` 返回，调用方按 `Code` 判断；只有参数为空（如 `authId` 为空白）才抛 `ArgumentException`。

#### 错误码表

| 错误码 | 文案 |
|-------:|------|
| 1001 | softwareId 为空 |
| 1002 | softwareId 不存在 |
| 1003 | 权限不足 |
| 1004 | 数据格式错误 |
| 1005 | 业务流程错误 |
| 1006 | 机器码不能为空 |
| 1007 | 创建卡密:卡密信息不能为空 |
| 1008 | 创建卡密异常:不是一个正确的JSON |
| 1009 | 解绑异常:卡密不存在 |
| 1010 | 解绑异常:机器编号不能为空 |
| 1011 | 卡密编号不存在 |
| 1012 | 机器编号不能为空 |
| 1013 | 失败,卡密已经使用过了 |
| 1014 | 卡密异常 |
| 1015 | 卡密异常 |
| 1016 | 创建失败:请求数据已经过期 |

> `V3ErrorCode.GetDescription(int code)` 可取任意错误码的中文文案（`0` 返回"请求成功"，未收录的码返回"未知错误（码）"）。文案可能随服务端版本微调，**对外判断请以 `Code` 为准**；`-1` 无对应文案，表示 SDK 侧网络/超时/解密失败。

### 5.1 激活卡密

**方法签名**:
```csharp
public async Task<V3Result<string>> ActivateAsync(
    string authId,
    CancellationToken ct = default
)
```

**参数说明**:
| 参数 | 类型 | 必填 | 说明 |
|------|------|:---:|------|
| `authId` | `string` | 是 | 卡密编号；为空抛 `ArgumentException` |
| `ct` | `CancellationToken` | 否 | 取消令牌 |

**返回值**：`V3Result<string>`，成功时 `Success = true`；失败时 `Code` 为业务错误码（如 `1011` 卡密编号不存在、`1013` 卡密已使用、`1014` 卡密异常）。

> 激活绑定的是 `Constants.LOCAL_MACHINE_CODE`，`InitializationAsync()` 会自动写入本机机器码，无需手动传机器码。

**示例**:
```csharp
V3Result<string> activated = await update.ActivateAsync("YOUR_AUTH_ID");
if (activated.Success)
{
    Console.WriteLine("激活成功");
}
else
{
    Console.WriteLine($"激活失败（{activated.Code}）：{activated.Message}");
}
```

### 5.2 解绑 / 换绑

**方法签名**:
```csharp
public async Task<V3Result<string>> ReplaceBindAsync(
    string authId,
    string? machineCode = null,
    CancellationToken ct = default
)
```

**参数说明**:
| 参数 | 类型 | 必填 | 说明 |
|------|------|:---:|------|
| `authId` | `string` | 是 | 卡密编号；为空抛 `ArgumentException` |
| `machineCode` | `string?` | 否 | 目标机器码；传 `null` 表示**仅解绑**（清空绑定） |
| `ct` | `CancellationToken` | 否 | 取消令牌 |

**返回值**：`V3Result<string>`，失败时 `Code` 常见 `1009` 解绑异常:卡密不存在、`1010` 解绑异常:机器编号不能为空、`1011` 卡密编号不存在、`1015` 卡密异常（含超过最大换绑次数）。

**示例**:
```csharp
// 仅解绑
V3Result<string> unbind = await update.ReplaceBindAsync("AUTH_ID");

// 换绑到新机器
V3Result<string> rebind = await update.ReplaceBindAsync("AUTH_ID", "NEW_MACHINE_CODE");
```

### 5.3 创建卡密

**方法签名**:
```csharp
public async Task<V3Result<V3CreateAuthResult>> CreateAuthCardAsync(
    int? day = null,
    int? hour = null,
    int? minute = null,
    string? remark = null,
    int? bindCount = null,
    CancellationToken ct = default
)
```

**参数说明**:
| 参数 | 类型 | 必填 | 说明 |
|------|------|:---:|------|
| `day` | `int?` | 否 | 有效天数，`null` 表示不按天限制 |
| `hour` | `int?` | 否 | 有效小时数，`null` 表示不按小时限制 |
| `minute` | `int?` | 否 | 有效分钟数，`null` 表示不按分钟限制 |
| `remark` | `string?` | 否 | 备注 |
| `bindCount` | `int?` | 否 | 最大换绑次数，`null` 表示不限次（**类型已由 `string?` 改为 `int?`**） |
| `ct` | `CancellationToken` | 否 | 取消令牌 |

**返回值**：`V3Result<V3CreateAuthResult>`，成功时 `Data.AuthId` 为新卡密编号；失败时 `Code` 为业务错误码（`1007` 卡密信息不能为空、`1016` 请求数据已经过期等）。服务端未返回编号时 `Code = 1004`、`Message = "服务端未返回卡密编号。"`。

> 请求时间戳使用**服务器校准时间**（`Update.ServerTimeOffset`，见 3.2.3），服务端允许 20 秒偏差，因此本机时钟不准也不会误报"请求数据已经过期"。

**示例**:
```csharp
V3Result<V3CreateAuthResult> created = await update.CreateAuthCardAsync(
    day: 30,
    remark: "测试授权",
    bindCount: 3
);

if (created.Success)
{
    Console.WriteLine($"新卡密：{created.Data!.AuthId}");
}
else
{
    Console.WriteLine($"创建失败（{created.Code}）：{created.Message}");
}
```

### 5.4 发送留言

**方法签名**:
```csharp
public async Task<string> MessageSend(string message)
```

**示例**:
```csharp
string result = await update.MessageSend("程序启动失败，请协助排查");
```

### 5.5 查询卡密详情

**方法签名**:
```csharp
public async Task<V3Result<V3AuthCardInfo>> GetAuthCardInfoAsync(
    string authId,
    CancellationToken ct = default
)
```

**参数说明**:
| 参数 | 类型 | 必填 | 说明 |
|------|------|:---:|------|
| `authId` | `string` | 是 | 卡密编号；为空抛 `ArgumentException` |
| `ct` | `CancellationToken` | 否 | 取消令牌 |

`V3AuthCardInfo` 字段：

| 字段 | 类型 | 说明 |
|------|------|------|
| `AuthId` | `string` | 卡密编号 |
| `SoftwareId` | `string` | 所属实例 ID |
| `MachineCode` | `string` | 已绑定的机器码；**未绑定为空字符串** |
| `IsActivated` | `bool` | 是否已激活（已绑定机器码） |
| `IsPermanent` | `bool` | 是否不限时卡（天/时/分均为 0） |
| `Day` | `int` | 有效天数 |
| `Hour` | `int` | 有效小时数 |
| `Minute` | `int` | 有效分钟数 |
| `CreateTime` | `string` | 创建时间，格式 `yyyy-MM-dd HH:mm:ss` |
| `ExpireAt` | `long?` | 到期时间戳（毫秒）；**永久卡与未激活卡为 `null`** |
| `ServerTime` | `long` | 服务端当前时间戳（毫秒） |

**示例**:
```csharp
V3Result<V3AuthCardInfo> info = await update.GetAuthCardInfoAsync("AUTH_ID");
if (info.Success && info.Data is { } card)
{
    Console.WriteLine($"实例={card.SoftwareId} 已激活={card.IsActivated} 永久={card.IsPermanent}");
    Console.WriteLine($"时长={card.Day}天{card.Hour}时{card.Minute}分 创建={card.CreateTime}");

    if (card.ExpireAt is long expireMs)
    {
        DateTimeOffset expire = DateTimeOffset.FromUnixTimeMilliseconds(expireMs).ToLocalTime();
        Console.WriteLine($"到期：{expire:yyyy-MM-dd HH:mm:ss}（服务端时间 {card.ServerTime}）");
    }
}
```

> 明细格式异常时 SDK 返回 `Code = 1004`、`Message = "卡密详情格式错误。"` 或 `"卡密详情为空。"`，同样不抛异常。

### 5.6 校验登录态

**方法签名**:
```csharp
public async Task<V3Result<V3LoginState>> CheckLoginAsync(
    string refreshToken,
    CancellationToken ct = default
)
```

**参数说明**:
| 参数 | 类型 | 必填 | 说明 |
|------|------|:---:|------|
| `refreshToken` | `string` | 是 | 登录接口返回的**加密**刷新令牌（SDK 自动解密），也可直接传**已解密的明文**；为空抛 `ArgumentException` |
| `ct` | `CancellationToken` | 否 | 取消令牌 |

`V3LoginState` 字段：

| 字段 | 类型 | 说明 |
|------|------|------|
| `SoftwareId` | `string` | 实例 ID |
| `Email` | `string` | 客户邮箱 |
| `IsApi` | `bool` | 签发该登录态时是否使用 API 加密格式 |
| `IsValid` | `bool` | 登录态是否仍然有效 |

- 有效：`Success = true` 且 `Data.IsValid = true`；
- 失效：`Success = false`、`Message = "登录状态已过期"`（服务端返回了其它原因时以服务端文案为准）。

**示例**:
```csharp
// refreshToken 可以是登录接口返回的加密值，也可以是已解密的明文
V3Result<V3LoginState> state = await update.CheckLoginAsync(refreshTokenFromLogin);
if (state.Success && state.Data is { IsValid: true } login)
{
    Console.WriteLine($"登录态有效：{login.Email}（实例 {login.SoftwareId}）");
}
else
{
    Console.WriteLine($"登录态失效：{state.Message}");
    // 引导用户重新登录
}
```

---

## 6. 云变量 API

### 数据格式说明

服务端返回的加密数据经 `Tools.ServerDecrypt` 解密后是一个 JSON 数组，每个元素包含 **4 个字段**：

```json
[
  {
    "key": "变量名称",
    "value": "变量值",
    "status": "y",
    "softwareId": "所属实例ID"
  }
]
```

| 字段 | 说明 |
|------|------|
| `key` | 变量名称 |
| `value` | 变量值 |
| `status` | 状态标识（`"y"` = 启用） |
| `softwareId` | 所属软件实例 ID |

SDK 的 `GetCloudVarArray()` 会将其扁平化为键值对对象返回。

### 6.1 获取单个云变量

**方法签名**:
```csharp
public async Task<string> GetCloudVariables(string VarName)
```

**示例**:
```csharp
string value = await update.GetCloudVariables("MyVariable");
```

### 6.2 获取所有云变量

**方法签名**:
```csharp
public async Task<string> GetCloudVarArray()
```

**返回格式**（扁平化 key-value 对象）:
```json
{
  "VersionNumber": "1.0.0",
  "ApiUrl": "https://api.example.com",
  "IsAvailable": "true"
}
```

**示例**:
```csharp
string jsonResult = await update.GetCloudVarArray();
Console.WriteLine(jsonResult);
```

### 6.3 更新云变量

**方法签名**:
```csharp
public async Task<(bool success, string message)> updateCloudVariables(string VarKey, string Value)
```

**示例**:
```csharp
var (success, message) = await update.updateCloudVariables(
    VarKey: "MyVariable",
    Value: "new_value"
);
```

---

## 7. 黑白名单 API

### 7.1 检查白名单

**方法签名**:
```csharp
public async Task<(bool Success, string Message)> GetWhiteList(string input)
```

**示例**:
```csharp
var (success, message) = await update.GetWhiteList("192.168.1.100");
if (success)
{
    Console.WriteLine(message); // "已在白名单中找到 192.168.1.100"
}
```

### 7.2 检查黑名单

**方法签名**:
```csharp
public async Task<(bool Success, string Message)> GetBlackList(string input)
```

**示例**:
```csharp
var (success, message) = await update.GetBlackList("bad_user@example.com");
```

---

## 8. 工具类 API

### 8.1 获取机器码

```csharp
// 推荐：SHA-512 摘要，128 位十六进制字符串
string machineCode = Tools.GetMachineCodeEx();
```

> `Tools.GetMachineCode()` 已标记 `[Obsolete(..., true)]`，**编译期即报错**，请勿使用。

### 8.2 密钥与盐值生成

```csharp
// AES-256 密钥：32 字节 → 64 位大写十六进制，可直接用于 8.3 的各加密方法
string aesKey = Tools.GenerateAesKey();

// 随机盐值：length 为字节数，默认 64，输出 Base64
string salt = Tools.GenerateSalt();        // 64 字节
string shortSalt = Tools.GenerateSalt(16); // 16 字节
```

| 方法 | 输出 | 说明 |
|------|------|------|
| `GenerateAesKey()` | 64 位大写十六进制 | 固定 AES-256；使用 `RandomNumberGenerator`；自动排除全 0、全 FF、单字节重复等弱密钥；返回值为托管明文，勿写日志/源码 |
| `GenerateSalt(int length = 64)` | Base64 字符串 | `length` 为**字节数**，`≤ 0` 抛 `ArgumentOutOfRangeException`；使用 `RandomNumberGenerator` |

### 8.3 AES 加密解密

三种模式，`key` 一律为**十六进制字符串**（AES-256 即 64 位，可直接用 `Tools.GenerateAesKey()`）。

| 模式 | 方法 | IV | 说明 |
|------|------|----|------|
| 简单模式 | `Encrypt(plainText, key)` / `Decrypt(cipherText, key)` | 随机，写入密文前 16 字节 | 输出 Base64；解密时自动取回 IV，安全性最好 |
| 密码 + 盐 | `Encrypt(plainText, password, salt)` / `Decrypt(...)` | 由密码与盐派生 | 与 OpenSSL `enc -aes-256-cbc` 格式互通 |
| 服务端模式 | `ServerEncrypt(object data, string key)` / `ServerDecrypt(encryptedData, key)` | **全零 IV（固定）** | 与服务端既有协议互通；相同明文产生相同密文，不适合需要语义安全的场景 |

```csharp
string key = Tools.GenerateAesKey();

// 简单模式
string cipher = Tools.Encrypt("plain text", key);
string plain = Tools.Decrypt(cipher, key);

// 密码 + 盐
string c2 = Tools.Encrypt("plain text", "password", "salt");
string p2 = Tools.Decrypt(c2, "password", "salt");

// 服务端模式（data 会被序列化为 JSON 后再加密）
string c3 = Tools.ServerEncrypt(new { key = "value" }, key);
string p3 = Tools.ServerDecrypt(c3, key);
```

> `ServerDecrypt` 解密失败时**不抛异常**，而是返回异常信息文本；`ServerDecrypt` 同时兼容 `Salted__` 开头的 OpenSSL 密文。

### 8.4 哈希与固定盐

```csharp
string sha256 = Tools.Sha256("input string");  // 大写十六进制
string sha512 = Tools.Sha512("input string");  // 大写十六进制
string fixedSalt = Tools.GetFixedSalt();       // 由数学常量派生的固定盐，64 位十六进制
```

> `Sha256` / `Sha512` 传入空字符串会抛 `ArgumentNullException`。

### 8.5 生成随机字符串

```csharp
string mixed    = Tools.GenerateRandomString(16);          // 字母 + 数字（默认）
string letters  = Tools.GenerateRandomString(16, type: 1); // 仅字母
string digits   = Tools.GenerateRandomString(16, type: 2); // 仅数字
string upper    = Tools.GenerateRandomString(16, type: 3); // 仅大写字母
string upperNum = Tools.GenerateRandomString(16, type: 4); // 大写字母 + 数字
```

| `type` | 字符集 |
|--------|--------|
| 0（默认） | `a-z` + `A-Z` + `1-9`，排除易混字符（`i l o I O 0`） |
| 1 | 字母（排除 `i l o I O`） |
| 2 | 数字 `1-9`（无 `0`） |
| 3 | 大写字母（排除 `I O`） |
| 4 | 大写字母 + 数字 |

> ⚠️ 该方法基于共享 `Random`（PRNG），**不是密码学安全**，不要用于密钥、卡密、令牌；需要安全随机请改用 `GenerateAesKey()` / `GenerateSalt()`。返回长度恒等于 `length`。

### 8.6 RSA2 密钥生成

```csharp
// 直接获取密钥对对象（PEM + XML 四种形式）
Tools.Rsa2KeyPair pair = Tools.GenerateRsa2KeyPair(2048);
Console.WriteLine(pair.PublicKeyPem);
Console.WriteLine(pair.PrivateKeyPem);

// 分别输出 PEM / XML
Tools.GenerateRsa2PemKeys(out string privatePem, out string publicPem, 2048);
Tools.GenerateRsa2XmlKeys(out string privateXml, out string publicXml, 2048);

// 保存到文件
Tools.SaveRsa2PemToFile("private.pem", "public.pem");
Tools.SaveRsa2XmlToFile("private.xml", "public.xml");
```

| 成员 | 说明 |
|------|------|
| `GenerateRsa2KeyPair(int keySize = 2048)` | 返回 `Rsa2KeyPair`（`PublicKeyPem` / `PrivateKeyPem` / `PublicKeyXml` / `PrivateKeyXml`） |
| `GenerateRsa2PemKeys(out, out, int)` | 仅输出 PEM |
| `GenerateRsa2XmlKeys(out, out, int)` | 仅输出 XML |
| `SaveRsa2PemToFile(...)` / `SaveRsa2XmlToFile(...)` | 写入文件 |

### 8.7 敏感凭据设置（SecureString）

软件ID与开发者密钥以 `SecureString` 保存，读取时通过 `ExecuteWithXxx` 在委托内短暂使用，避免明文长期驻留。

```csharp
// 分别设置（内部为「新建只读实例 + 原子替换」，可反复调用，不会因只读而失败）
Tools.SetSoftwareId(Tools.CreateSecureString("软件ID"));
Tools.SetDeveloperKey(Tools.CreateSecureString("开发者密钥"));

// 一次性设置：ID 与密钥在同一把锁内整体替换，推荐用于「切换软件/账号」
Tools.SetCredentials(
    Tools.CreateSecureString("软件ID"),
    Tools.CreateSecureString("开发者密钥"));

// 读取：明文仅在委托执行期间有效，非托管缓冲区会被清零
string id = Tools.ExecuteWithSoftwareId(v => v);
var (id2, key) = Tools.ExecuteWithBoth((a, b) => (a, b));
```

| 方法 | 说明 |
|------|------|
| `SetSoftwareId(SecureString)` | 只替换软件ID |
| `SetDeveloperKey(SecureString)` | 只替换开发者密钥 |
| `SetCredentials(SecureString softwareId, SecureString developerKey)` | 同时替换两者；并发读取不会出现「新ID + 旧密钥」的跨批次组合 |
| `CreateSecureString(string)` | 便捷地把普通字符串转为只读 `SecureString`（注意：入参字符串本身是托管明文） |

> 每次设置都会新建只读实例并释放旧实例，因此可反复调用；读取侧（`ExecuteWithSoftwareId` / `ExecuteWithDeveloperKey` / `ExecuteWithBoth` / `ExecuteWithMachineCodeSalt`）内部在锁内完成取数，不会读到半截值。

### 8.8 其他工具

```csharp
// 宽松布尔解析：支持 true/1/yes/y/on/enabled/是/✓ 等
if (Tools.ToBoolean("yes", out bool flag))
{
    Console.WriteLine(flag); // True
}

// 启动升级程序：调用程序目录下的 upgrade.exe 下载并替换主程序
Tools.upgrade("https://example.com/app.zip");
```

| 方法 | 说明 |
|------|------|
| `ToBoolean(string value, out bool result)` | 返回**是否识别成功**；识别成功时 `result` 为解析值。空串或无法识别时返回 `false` |
| `upgrade(string downloadUrl)` | 需程序目录存在 `upgrade.exe`，否则静默返回；启动失败抛 `Exception` |
| `GetFixedSalt()` | 返回固定盐值（SHA-256 十六进制），用于机器码等需要稳定输入的场景 |

---

## 9. 配置说明

### 9.1 开发模式

```csharp
// 启用开发模式
Constants.DEVELOPMENT_MODE = true;

// 设置开发环境API地址
Constants.DEVELOPMENT_API_URL = "http://127.0.0.1:3000";
```

> 默认开发地址为 `http://127.0.0.1:3000`。开发模式下 `Constants.CurrentApiUrl` 指向该地址，`Constants.AdminBaseUrl` 为其下 `.../adm/`。部署前请按实际后端端口调整。

### 9.2 静态方法操作缓存

```csharp
// 获取缓存的软件信息
Mysoft cached = Update.GetCachedSoftwareInfo();

// 检查缓存是否有效
bool isValid = Update.IsCacheValid();

// 清除缓存
Update.ClearStaticCache();

// 获取缓存的用户信息
UserInfo userCached = Update.GetCachedUserInfo();

// 检查用户缓存是否有效
bool userCacheValid = Update.IsUserCacheValid();

// 清除用户缓存
Update.ClearUserCache();

// 补充：直接写入缓存（一般由库内部调用，测试/离线场景可用）
Update.SetCachedSoftwareInfo(true, mysoft);
Update.SetCachedUserInfo(userInfo);
```

### 9.3 常量与全局状态

| 成员 | 类型 | 说明 |
|------|------|------|
| `Constants.DEVELOPMENT_MODE` | `bool` | `true` 时指向本地开发服务器 |
| `Constants.DEVELOPMENT_API_URL` | `string` | 本地开发地址，默认 `http://127.0.0.1:3000` |
| `Constants.CurrentApiUrl` | `string` | 当前生效的 API 根地址（随开发模式切换） |
| `Constants.AdminBaseUrl` | `string` | 后台管理接口基地址（`AdminSdk` 默认使用） |
| `Constants.ApiAddressList` | `string[]` | 生产环境 API 地址列表，用于故障转移 |
| `Constants.EMAIL` / `Constants.PASSWORD` | `string` | 账号凭据（内部以 `SecureString` 存储，读取走 `ExecuteWithEmail` / `ExecuteWithPassword`） |
| `Constants.CHECK` | `bool` | 是否已通过校验的全局标记 |
| `Constants.LOCAL_MACHINE_CODE` | `string` | 本机机器码缓存 |
| `Constants.softwareInfo` | `Mysoft` | 全局软件信息缓存 |

---

## 10. 完整示例

### 示例 1: 软件更新检查

```csharp
using (var update = new Update())
{
    // 初始化
    var (success, config) = await update.InitializationAsync(
        ID: "YOUR_SOFTWARE_ID",
        key: "YOUR_DEVELOPER_KEY"
    );
    
    if (!success)
    {
        Console.WriteLine("初始化失败");
        return;
    }
    
    // 检查版本
    string currentVersion = "1.0.0";
    string latestVersion = await update.GetVersionNumber();
    
    if (new Version(latestVersion) > new Version(currentVersion))
    {
        Console.WriteLine($"发现新版本: {latestVersion}");
        
        // 检查是否强制更新
        bool mandatory = await update.GetMandatoryUpdate();
        if (mandatory)
        {
            Console.WriteLine("强制更新，正在下载...");
            string downloadUrl = await update.GetDownloadLink();
            // 执行下载逻辑
        }
    }
    
    // 获取公告
    string notice = await update.GetNotice();
    if (!string.IsNullOrEmpty(notice))
    {
        Console.WriteLine($"公告: {notice}");
    }
}
```

### 示例 2: 用户登录与充值

```csharp
using (var update = new Update())
{
    // 用户登录
    UserInfo user = await update.InitializationUserAsync(
        email: "user@example.com",
        password: "password123",
        ID: "YOUR_SOFTWARE_ID",
        key: "YOUR_DEVELOPER_KEY"
    );
    
    if (string.IsNullOrEmpty(user.Email))
    {
        Console.WriteLine("登录失败");
        return;
    }
    
    Console.WriteLine($"欢迎, {user.Nickname}");
    Console.WriteLine($"余额: {user.Balance}");
    
    // 使用卡密充值
    V3Result<V3RechargeResult> recharge = await update.RechargeAsync("AUTH_CODE_123");
    Console.WriteLine(recharge.Success ? recharge.Data!.Message : recharge.Message);
}
```

### 示例 3: 云变量操作

```csharp
using (var update = new Update())
{
    await update.InitializationAsync("YOUR_SOFTWARE_ID", "YOUR_DEVELOPER_KEY");
    
    // 获取所有云变量
    string allVars = await update.GetCloudVarArray();
    Console.WriteLine("所有云变量:");
    Console.WriteLine(allVars);
    
    // 获取单个变量
    string apiUrl = await update.GetCloudVariables("ApiUrl");
    Console.WriteLine($"ApiUrl: {apiUrl}");
    
    // 更新变量
    var (success, message) = await update.updateCloudVariables("ApiUrl", "https://new.api.com");
    if (success)
    {
        Console.WriteLine("更新成功");
    }
}
```

---

## 11. 注意事项

1. **资源释放**: `Update` 类实现了 `IDisposable` 接口，建议使用 `using` 语句确保资源正确释放。

2. **敏感信息**: 用户邮箱和密码使用 `SecureString` 存储，内存中自动加密。

3. **API 故障转移**: 类库自动实现多 API 地址故障转移，无需手动处理。

4. **缓存机制**: 软件信息和用户信息默认缓存 5 分钟，可通过静态方法手动清除。

5. **开发模式**: 设置 `Constants.DEVELOPMENT_MODE = true` 可使用本地开发服务器。

6. **密钥管理**: `Tools.GenerateAesKey()` 返回的是托管字符串明文，请勿写日志、硬编码或提交到仓库；需要持久化时建议用 DPAPI（`ProtectedData`）加密或放入安全存储。

7. **加密模式选择**: `ServerEncrypt` 使用**全零 IV**（与服务端既有协议一致），相同明文会得到相同密文；对安全性要求高的本地数据请使用 `Encrypt(plainText, key)`（随机 IV）。

8. **随机字符串不可用于凭据**: `Tools.GenerateRandomString` 基于 PRNG，仅供展示/占位使用；密钥、卡密、令牌请用 `GenerateAesKey()` / `GenerateSalt()`。

9. **机器码方法**: `Tools.GetMachineCode()` 已被标记为编译期禁用（`[Obsolete(..., true)]`），请统一使用 `GetMachineCodeEx()`。

---

## 12. 后台管理 SDK（AdminSdk）

`AdminSdk` 是面向**软件作者/代理商**的后台管理封装，可在自己的客户端或工具程序内直接完成软件、卡密、子账户、云变量等管理操作，无需登录网页后台。

### 12.1 命名空间与核心类

```csharp
using HaiTang.Library.Api2018k.SDK;
```

| 类/类型 | 说明 |
|---------|------|
| `AdminSdk` | 后台管理门面，实现 `IDisposable`，所有方法均为异步 |
| `AdminSdkOptions` | 运行参数（基地址、超时、心跳、会话持久化、写后复查等），构造后不可变 |
| `AdminApiResult<T>` | 统一业务结果：`Success` / `Code` / `Message` / `Data` / `RawData` / `Verified` |
| `AdminPageResult<T>` | 通用分页结果：`List` / `Count` / `PageNum` / `Limit` / `TotalPages` |
| `AdminApiException` | 传输层异常，携带 `Kind`（错误分类）、`HttpStatus`、`Endpoint`、`ServerMessage` |

> **核心约定**：服务端返回 `success=false` 属于**业务失败**，不抛异常，通过 `AdminApiResult.Success` 与 `Message` 返回；只有网络不可达、超时、HTTP 5xx、鉴权失败、反序列化失败才抛 `AdminApiException`。

### 12.2 配置项 AdminSdkOptions

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `BaseUrl` | `string` | `Constants.AdminBaseUrl` | 后台接口基地址，随 `DEVELOPMENT_MODE` 自动切换 |
| `Timeout` | `TimeSpan` | 30 秒 | 单次请求超时 |
| `HeartbeatInterval` | `TimeSpan` | 5 分钟 | 心跳间隔；在线键 300 秒过期，在意在线状态建议改 4 分钟 |
| `PersistSession` | `bool` | `true` | 会话（含 token）经 DPAPI 加密落盘 |
| `PersistPassword` | `bool` | `true` | 同时加密保存密码，token 过期后可静默重登续期 |
| `SessionFilePath` | `string?` | `%LOCALAPPDATA%\HaiTang\AdminSdk\session.bin` | 会话文件路径 |
| `RetryCount` | `int` | `2` | 查询类接口失败重试次数，写操作不重试 |
| `VerifyWriteOperations` | `bool` | `false` | 写操作后二次复查，结果写入 `Verified` |
| `ResponseEncryptionKey` | `string?` | `null` | 服务端响应加密密钥（当前服务端未启用，保持 null） |
| `AutoRestoreSession` | `bool` | `false` | 首次调用业务方法时自动尝试恢复本地会话 |
| `ValidatePermissionKeys` | `bool` | `true` | 下发子账户权限前按 `AdminPermissionCatalog` 校验键合法性 |

```csharp
var options = new AdminSdkOptions
{
    HeartbeatInterval = TimeSpan.FromMinutes(4),
    PersistSession = true,
    PersistPassword = true,
    VerifyWriteOperations = true,
    RetryCount = 2,
    Timeout = TimeSpan.FromSeconds(20)
};

using var sdk = new AdminSdk(options);
```

### 12.3 登录与会话

> **2.0.0 破坏性变更**：登录只剩两条路径 —— 主账户 `LoginAsync(user, password, ct)`、子账户 `LoginWithAgentKeyAsync(user, password, agentKey, ct)`。以下旧说法**全部作废**：`parentId` 重载、`子账号#主账号` 字符串拼接、裸用户名兜底查询子账户。

#### 12.3.1 主账户登录

```csharp
public Task<AdminApiResult<AdminLoginResult>> LoginAsync(
    string user,
    string password,
    CancellationToken ct = default)
```

| 参数 | 说明 |
|------|------|
| `user` | 主账户账号，至少 4 个字符且不能含中文 |
| `password` | 密码明文（服务端负责 MD5 校验），至少 6 个字符且不能含中文 |

- 本方法**只走主账户分支**，请求体不携带任何子账户标识。
- 参数不合法抛 `ArgumentException`；密码错误返回 `Success=false` + 中文 `Message`。
- 登录成功后自动写入会话并启动心跳。
- `AdminLoginResult` 关键字段：`Token`、`User`、`IsSubUser`、`IsAgent`、`ParentId`、`SoftwareIds`、`PermissionTypes`、`Permissions`。
- 账号不存在与密码错误统一返回「账号或密码不正确」，不区分主账号/子账号，避免账号被枚举。

```csharp
var login = await sdk.LoginAsync("账号", "密码");
if (!login.Success)
{
    Console.WriteLine($"登录失败：{login.Message}");
    return;
}

Console.WriteLine($"登录成功：{login.Data!.User}，子账户={login.Data.IsSubUser}");
```

#### 12.3.2 子账户登录（专属链接标识）

```csharp
public Task<AdminApiResult<AdminLoginResult>> LoginWithAgentKeyAsync(
    string user,
    string password,
    string agentKey,
    CancellationToken ct = default)
```

| 参数 | 说明 |
|------|------|
| `user` | 子账户名 |
| `password` | 密码明文 |
| `agentKey` | 主账户的**子账户专属登录标识**，由 `GetAgentKeyAsync()` 生成（见 12.3.6）；为空抛 `ArgumentException` |

- 服务端按 `agentKey` 定位主账户，因此**不同主账户下的同名子账户不再产生歧义**。
- 成功时 `Data.IsAgent = true`，`Data.ParentId` 为所属主账户名。

```csharp
// agentKey 由主账户 GetAgentKeyAsync() 获取后分发给子账户
var subLogin = await sdk.LoginWithAgentKeyAsync("子账号", "子账号密码", agentKey);
```

> 旧的 `LoginAsync(user, password, string? parentId, ct)` 重载已标记 `[Obsolete(..., true)]`，**编译期即报错**（强行调用抛 `NotSupportedException`），请改用 `LoginWithAgentKeyAsync`。

#### 12.3.3 指纹免密登录

```csharp
public Task<AdminApiResult<AdminLoginResult>> LoginByFingerAsync(
    string fingerId,
    CancellationToken ct = default)
```

- 仅主账户，且该设备此前登录过；`fingerId` 为空抛 `ArgumentException`。

#### 12.3.4 注册账号

```csharp
public Task<AdminApiResult<bool>> RegisterAsync(
    string user,
    string password,
    string email,
    CancellationToken ct = default)
```

#### 12.3.5 恢复 / 登出 / 心跳 / 状态属性

```csharp
// 恢复本地会话：token 有效直接恢复；过期且保存了密码时自动静默重登
bool restored = await sdk.TryRestoreSessionAsync();

// 恢复会话并同时拿到权限（失败时返回原因，而不是仅 false）
AdminApiResult<MyPermissions> restoredPerms = await sdk.TryRestoreSessionWithPermissionsAsync();
if (restoredPerms.Success)
{
    Console.WriteLine($"已恢复：{sdk.CurrentUserName}");
}

// 登出方式一：通知服务端吊销 token（改密后、共用设备等场景必须用这个）
AdminApiResult<bool> logout = await sdk.LogoutAsync();
if (!logout.Success)
{
    Console.WriteLine($"服务端注销失败：{logout.Message}（本地状态已清理）");
}

// 登出方式二：仅本地清理，不吊销服务端 token
sdk.Logout();

// 即时心跳 / 后台保活
await sdk.HeartbeatAsync();
sdk.StartHeartbeat(TimeSpan.FromMinutes(4));   // 重复调用不会创建多个循环
sdk.StopHeartbeat();
```

| 方法 | 返回 | 说明 |
|------|------|------|
| `TryRestoreSessionAsync()` | `bool` | 保持原有语义：已登录直接返回 true（不发请求）；失败返回 false |
| `TryRestoreSessionWithPermissionsAsync()` | `AdminApiResult<MyPermissions>` | 已登录时直接查一次权限；未登录时恢复会话并返回权限；失败时 `Success=false` 且 `Message` 说明原因（未启用持久化 / 无可恢复会话 / 地址变更 / token 失效） |
| `LogoutAsync(ct)` | `AdminApiResult<bool>` | 先请求服务端**吊销 token**，再清理内存 token、会话文件、权限缓存并停止心跳 |
| `Logout()` | `void` | **仅本地清理**，不通知服务端，服务端 token 仍有效直至过期 |

| 属性 | 类型 | 说明 |
|------|------|------|
| `IsAuthenticated` | `bool` | 本地是否持有 token |
| `CurrentUserName` | `string?` | 当前账号名，未登录为 `null` |

> **401 与改密 / 注销**：token 被服务端撤销（改密、重置密码、注销账号）后，旧 token 立即 401。任一请求返回 401 时 SDK 会用本地保存的凭据静默重登一次并重放原请求；但此时旧密码已失效，**不会重登成功**，最终抛 `AdminApiException(Kind = Unauthorized)`，心跳随之停止（建议重新登录）。

#### 12.3.6 子账户专属登录链接

子账户不再依赖 `parentId` / 字符串拼接登录，而是由主账户生成一个**专属登录标识 `agentKey`**，子账户用在登录页。

```csharp
// 解析子账户专属登录链接入口（免登录）
public Task<AdminApiResult<AgentEntryInfo>> GetAgentEntryAsync(
    string agentKey,
    CancellationToken ct = default)

// 获取当前主账户的专属登录标识（不存在时服务端自动生成）
public Task<AdminApiResult<string>> GetAgentKeyAsync(CancellationToken ct = default)

// 重置专属登录标识（旧链接立即失效）
public Task<AdminApiResult<string>> ResetAgentKeyAsync(CancellationToken ct = default)
```

| 方法 | 登录要求 | 返回 | 说明 |
|------|---------|------|------|
| `GetAgentEntryAsync(agentKey, ct)` | **免登录** | `AdminApiResult<AgentEntryInfo>` | 供子账户登录页展示"归属于哪个主账户"；`agentKey` 为空抛 `ArgumentException`，无效时 `Success=false` |
| `GetAgentKeyAsync(ct)` | 需登录（主账户） | `AdminApiResult<string>` | 返回 32 位十六进制标识；尚未生成时由服务端自动创建；子账户调用会被服务端拒绝 |
| `ResetAgentKeyAsync(ct)` | 需登录（主账户） | `AdminApiResult<string>` | 返回新的 32 位十六进制标识；**重置后旧链接立即失效**，已分发的链接需重新生成 |

`AgentEntryInfo` 字段：

| 字段 | 类型 | 说明 |
|------|------|------|
| `Nick` | `string?` | 主账户昵称 |
| `UserName` | `string?` | 主账户登录名，**服务端已打码**（如 `ht****01`） |
| `AgentCount` | `int` | 该主账户下的子账户数量 |

典型流程（主账户取 key → 分发给子账户 → 子账户先看归属再登录）：

```csharp
// 1) 主账户：取专属登录标识
using var ownerSdk = new AdminSdk();
var ownerLogin = await ownerSdk.LoginAsync("主账号", "主账号密码");
if (!ownerLogin.Success)
{
    Console.WriteLine($"主账户登录失败：{ownerLogin.Message}");
    return;
}

var key = await ownerSdk.GetAgentKeyAsync();
if (!key.Success || string.IsNullOrEmpty(key.Data))
{
    Console.WriteLine($"获取专属登录标识失败：{key.Message}");
    return;
}

string agentKey = key.Data;   // 通过专属链接分发给子账户，可长期复用
Console.WriteLine($"子账户专属登录标识：{agentKey}");

// 2) 子账户：先解析入口信息，展示归属（此步免登录）
using var agentSdk = new AdminSdk();
var entry = await agentSdk.GetAgentEntryAsync(agentKey);
if (entry.Success && entry.Data is { } info)
{
    Console.WriteLine($"归属于 {info.Nick}（{info.UserName}），子账户 {info.AgentCount} 个");
}

// 3) 子账户：用 agentKey 登录
var agentLogin = await agentSdk.LoginWithAgentKeyAsync("子账号", "子账号密码", agentKey);
if (!agentLogin.Success)
{
    Console.WriteLine($"子账户登录失败：{agentLogin.Message}");
    return;
}
Console.WriteLine($"子账户登录成功，归属主账户={agentLogin.Data!.ParentId}");

// 4) 主账户：如需让已分发的旧链接作废
var reset = await ownerSdk.ResetAgentKeyAsync();
Console.WriteLine(reset.Success ? $"新标识：{reset.Data}" : reset.Message);
```

> 标识泄露时请立即 `ResetAgentKeyAsync()`；重置后所有旧链接入口（`GetAgentEntryAsync`）与旧 `agentKey` 登录同时失效。

### 12.4 账号信息与权限

#### 12.4.1 账号信息

```csharp
// 当前账号信息（已去除密码字段）
AdminApiResult<AdminUserInfo> user = await sdk.GetCurrentUserAsync();

// 修改资料（只更新传入的非空字段）
AdminApiResult<bool> updated = await sdk.UpdateUserInfoAsync(nick: "新昵称", email: "new@example.com", qq: "10001");
```

#### 12.4.2 权限查询（发请求，会刷新缓存）

> 登录响应已携带子账户权限：服务端在 `data` 顶层返回 `softwareIds` / `permissionTypes`，
> 同时在 `data.permissions` 内保留一份嵌套副本以兼容旧客户端。SDK 的 `AdminPermissions.FromLogin`
> 顶层优先、嵌套回退，因此登录成功后 `sdk.CanManageSoftware(...)` / `sdk.HasPermission(...)` 立即可用。

```csharp
// 权限概览：主账户 softwareIds / permissionTypes 均为 ["*"]
AdminApiResult<MyPermissions> perms = await sdk.GetMyPermissionsAsync();

// 权限详情：子账户含 softwareIds / permissionTypes，主账户含 permissions
AdminApiResult<UserPermissions> detail = await sdk.GetUserPermissionsAsync();
```

> 权限目录（分组、键、强校验标记）见 12.4.4，已改为**服务端常量真源**，不再从 `/adm/permissionList` 拉取。

#### 12.4.3 权限缓存与本地判定（不发请求）

权限快照会在**登录成功**、**会话恢复**、**调用上述两个权限接口**后自动更新，因此登录后即可本地判断，无需额外请求。

```csharp
// 权限快照（未登录为 null）
AdminPermissions? snapshot = sdk.Permissions;

// 本地判定：不产生网络请求
bool canManageSoft = sdk.CanManageSoftware("your_software_id"); // 软件范围
bool canCreateCard = sdk.HasPermission("authCreate");            // 权限类型
bool allowed = sdk.Can("your_software_id", "authCreate");        // 两者同时满足
bool canViewList = snapshot?.CanViewSoftwareList ?? false;       // 是否可查看各类列表
```

| 成员 | 说明 |
|------|------|
| `sdk.Permissions` | `AdminPermissions?`，最近一次已知权限快照；未登录/已登出为 `null` |
| `sdk.CanManageSoftware(softwareId)` | 主账户恒 true；子账户按 `SoftwareIds` 判断，支持 `"*"`，忽略大小写 |
| `sdk.HasPermission(permissionType)` | 主账户恒 true；子账户按 `PermissionTypes` 判断，支持 `"*"` |
| `sdk.Can(softwareId, permissionType)` | 上述两者同时满足 |
| `AdminPermissions.HasAnySoftware` | 是否已分配任意实例（主账户恒 true） |
| `AdminPermissions.CanViewSoftwareList` | 是否可查看实例、卡密、云变量、黑白名单等列表：`IsSuperAdmin \|\| HasAnySoftware` |
| `AdminPermissions.IsSuperAdmin` | 主账户，或子账户的软件范围与权限类型均含 `"*"` |

> **查看类权限没有独立权限点**：服务端规则是"已分配任意实例即可查看"，SDK 用 `CanViewSoftwareList` / `HasAnySoftware` 表达，旧的 `softView`、`userView`、`cloudVarView`、`blackWhiteView` 等查看键已不存在。
> 未登录时三个判定方法一律返回 `false`（安全默认值），不会抛异常。缓存为不可变快照，多线程读取安全；`Logout()` 与 `Dispose()` 会清空。

#### 12.4.4 权限目录（服务端常量真源）

权限目录以服务端常量为**唯一真源**，SDK 内置镜像版本 `2027-01-01.2`，共 **4 组 11 项**：

| 分组（Key） | 权限键 | 中文名 | 服务端强校验 |
|------|--------|--------|:---:|
| 实例（`software`） | `softCreate` | 实例新增 | ✅ |
| 实例（`software`） | `softEdit` | 实例编辑 | ✅ |
| 实例（`software`） | `softDelete` | 实例删除 | ✅ |
| 卡密（`auth`） | `authCreate` | 卡密新增 | ✅ |
| 卡密（`auth`） | `authDelete` | 卡密删除 | ✅ |
| 卡密（`auth`） | `authExport` | 卡密导出 | ✅ |
| 卡密（`auth`） | `authUnbind` | 卡密解绑\|换绑 | ✅ |
| 云变量（`cloudVar`） | `cloudVarAdd` | 云变量新增 | ✅ |
| 云变量（`cloudVar`） | `cloudVarDelete` | 云变量删除 | ❌ |
| 黑白名单（`blackWhite`） | `blackWhiteAdd` | 黑白名单新增 | ✅ |
| 黑白名单（`blackWhite`） | `blackWhiteDelete` | 黑白名单删除 | ❌ |

> 服务端**强校验 9 项**（除 `cloudVarDelete`、`blackWhiteDelete` 外全部）；这 2 项只影响前端按钮显隐。查看类权限无独立权限点，规则为"已分配任意实例即可查看"。

```csharp
public Task<AdminApiResult<PermissionCatalogSnapshot>> GetPermissionCatalogAsync(
    bool forceRefresh = false,
    CancellationToken ct = default)
```

- 首次成功后按版本缓存；`forceRefresh: true` 跳过缓存重新拉取。
- 服务端不可达时 `Success = false`（`Message` 说明原因，并附带"已回退到本地镜像"提示），但 `Data` 仍是**完整的 11 项镜像**、`Data.IsFromServer = false`，可直接用于渲染权限树。

`PermissionCatalogSnapshot` 字段：

| 字段 | 类型 | 说明 |
|------|------|------|
| `Version` | `string` | 目录版本号，内容变更时由服务端递增 |
| `ViewRule` | `PermissionViewRule` | 查看类规则（`Kind` / `Title`），当前 `Kind = "anySoftware"`、`Title = "已分配任意实例即可查看"` |
| `Groups` | `List<PermissionGroup>` | 权限分组（`Key` / `Title` / `Items`），4 组 |
| `MenuRules` | `Dictionary<string, PermissionMenuRule>` | 菜单显隐规则（`NeedSoftware` / `MainOnly`） |
| `IsFromServer` | `bool` | 数据来源，`false` 表示服务端不可达、回退本地镜像（不参与序列化） |
| `Items` | `IReadOnlyList<PermissionItem>` | 扁平化后的全部权限项（只读，按分组顺序） |

`PermissionItem` 字段：`Key` / `Title` / `Desc` / `IsEnforcedByServer`（`false` 表示只影响前端按钮显隐）。

```csharp
AdminApiResult<PermissionCatalogSnapshot> catalog = await sdk.GetPermissionCatalogAsync();
if (catalog.Data is { } snapshot)
{
    Console.WriteLine($"目录版本={snapshot.Version} 来源服务端={snapshot.IsFromServer}");
    Console.WriteLine($"查看规则：{snapshot.ViewRule?.Title}");

    foreach (PermissionGroup group in snapshot.Groups)
    {
        foreach (PermissionItem item in group.Items)
        {
            Console.WriteLine($"[{group.Title}] {item.Key} - {item.Title}（强校验：{item.IsEnforcedByServer}）");
        }
    }

    // 也可直接用扁平化列表
    foreach (PermissionItem item in snapshot.Items)
    {
        Console.WriteLine($"{item.Key}：{item.Desc}");
    }
}
```

> 旧的 `AdminPermissionDescriptor`、`GetPermissionCatalogAsync` 返回 `List<AdminPermissionDescriptor>`、服务端 `/adm/permissionList` 下发的说法**均已作废**。

### 12.5 软件管理

| 方法 | 说明 |
|------|------|
| `GetSoftwareListAsync(keyword, softwareId, pageNum, limit)` | 分页查询，`SoftwarePageResult.CanUpload` 表示是否具备上传权限 |
| `GetAllSoftwareAsync()` | 一次取回全部实例（不分页） |
| `GetSoftwareAsync(softwareId)` | 按 ID 精确查询，`Data == null` 表示不存在 |
| `CreateSoftwareAsync(name, version)` | 创建实例，名称/版本不能为空且不能含 `|`，需 `softCreate` 权限 |
| `UpdateSoftwareAsync(info)` | 修改实例，服务端整字段覆盖，建议先查后改再提交 |
| `DeleteSoftwareAsync(softwareId)` | 删除实例，服务端 `success` 恒为 true，建议开启复查 |
| `GetSoftwareVisitAsync(softwareId)` | 访问统计（按小时分布），无数据时 `Data == null` |
| `UploadSoftwareFileAsync(filePath)` | 上传安装包到 GitCode；未绑定令牌时直接返回业务失败，不发起上传 |

```csharp
// 分页查询（limit 上限 100，超出自动截断）
var page = await sdk.GetSoftwareListAsync(keyword: "我的软件", pageNum: 1, limit: 20);
if (page.Success)
{
    Console.WriteLine($"共 {page.Data!.Count} 个，可上传={page.Data.CanUpload}");
}

// 新增实例
await sdk.CreateSoftwareAsync("我的软件", "1.0.0");

// 修改：先取完整对象，再改需要的字段
var one = await sdk.GetSoftwareAsync("软件ID");
if (one.Data is { } info)
{
    info.Version = "1.0.1";
    info.Force = true;
    info.LowVersion = "1.0.0";
    var modified = await sdk.UpdateSoftwareAsync(info);
    Console.WriteLine(modified.Success ? "修改成功" : modified.Message);
}
```

### 12.6 卡密管理

| 方法 | 说明 |
|------|------|
| `CreateAuthCardsAsync(CreateAuthCardOptions)` | 批量创建，单次 1~100 张，需 `authCreate` 权限，返回编号列表 |
| `GetAuthCardListAsync(AuthCardQuery)` | 分页查询，支持软件、状态、时长、编号、机器码、备注、分配状态等筛选 |
| `ExportAuthCardsAsync(AuthCardQuery)` | 导出全部匹配卡密（不分页，数据量大时注意内存） |
| `DeleteAuthCardAsync(authId)` | 删除单张 |
| `BatchDeleteAuthCardsAsync(authIds)` | 批量删除 |
| `UpdateAuthCardRemarkAsync(authId, remark)` | 修改备注 |
| `UpdateAuthCardBindCountAsync(authId, bindCount)` | 修改剩余换绑次数（null 表示不限） |
| `CommitUnbindAsync(authId, machineCode)` | 解绑/换绑机器码，`machineCode` 为 null 表示清空绑定 |
| `AssignAuthCardsToSubUserAsync(authIds, subUserName)` | 把卡密分配给子账户，返回提示文本 |

```csharp
// 创建 10 张 30 天卡密
var created = await sdk.CreateAuthCardsAsync(new CreateAuthCardOptions
{
    SoftwareId = "软件ID",
    Day = 30,
    Count = 10,
    Remark = "活动赠送",
    BindCount = 3
});
if (created.Success)
{
    Console.WriteLine($"已创建：{string.Join(",", created.Data!)}");
}

// 查询未激活卡密
var list = await sdk.GetAuthCardListAsync(new AuthCardQuery
{
    SoftwareId = "软件ID",
    Status = false,
    PageNum = 1,
    Limit = 20
});

// 解绑机器码
await sdk.CommitUnbindAsync("卡密编号");
```

> `AuthCardInfo` 提供 `IsPermanent`（永久卡）、`IsExpired`（是否过期）、`Remaining`（剩余时长）三个只读计算属性；未激活卡密的 `endTime` 服务端返回空串，SDK 已做容错处理（按 0 处理）。

### 12.7 子账户管理

| 方法 | 说明 |
|------|------|
| `CreateSubUserAsync(user, password, email, nick, softwareIds, permissionTypes)` | 创建子账户，账号仅允许字母/数字/下划线且长度 4~32 位、密码≥6 位且不含中文 |
| `UpdateSubUserAsync(user, password, email, nick, softwareIds, permissionTypes)` | 更新子账户，密码留空表示不修改 |
| `DeleteSubUserAsync(user)` | 删除子账户 |
| `GetSubUserListAsync(pageNum, limit)` | 分页列表，`SubUserPageResult.OnlineCount` 为在线人数 |
| `GetSubUserInfoAsync(user)` | 单个子账户详情（不含密码） |
| `UpdateSubUserPermissionAsync(subUserName, softwareIds, permissionTypes)` | 整体替换权限 |
| `AddSubUserSoftwareIdsAsync` / `RemoveSubUserSoftwareIdsAsync` | 追加/移除可管理软件 ID |
| `AddSubUserPermissionTypesAsync` / `RemoveSubUserPermissionTypesAsync` | 追加/移除权限类型 |

```csharp
await sdk.CreateSubUserAsync(
    user: "agent01",
    password: "agent123456",
    email: "agent01@example.com",
    nick: "一级代理",
    softwareIds: new[] { "*" },
    permissionTypes: new[] { "*" });

// 收窄权限：只允许管理指定软件、只允许创建卡密
await sdk.UpdateSubUserPermissionAsync("agent01",
    softwareIds: new[] { "软件ID" },
    permissionTypes: new[] { "authCreate" });
```

> 权限类型常见取值：`softCreate`（实例新增）、`authCreate`（卡密新增）；`["*"]` 表示全部。完整目录见 12.4.4 与 12.7.1。

> **用户名字符规则**：`CreateSubUserAsync` 与 `RegisterAsync` 只接受字母、数字、下划线，长度 4~32，构造时即以 `ArgumentException` 拦截（服务端 `checkUserName` 同步校验）。**登录不做字符白名单校验**，存量含 `@`、`/`、空格等特殊字符的历史账号仍可正常登录（主账户走 `LoginAsync`，子账户走 `LoginWithAgentKeyAsync`）。

> **子账户唯一性**：服务端已为 `agent` 集合建立 `(parentId, user)` 组合唯一索引，唯一性作用域是「同一主账户下」，不同主账户可以存在同名子账号；并发创建同名子账号时由该索引兜底，返回「该主账户下已存在同名子账户」。登录侧只走 `LoginWithAgentKeyAsync(user, password, agentKey)`，`agentKey` 由主账户 `GetAgentKeyAsync()` 生成（见 12.3.6），因此同名子账户不会串号。

#### 12.7.1 权限目录与下发前校验

权限键的完整目录、分组与"服务端强校验"标记见 **12.4.4**：目录以服务端常量为真源（4 组 11 项），SDK 不再有 `AdminPermissionDescriptor`，也不再从 `/adm/permissionList` 拉取键清单。

| 成员 | 说明 |
|------|------|
| `AdminPermissionCatalog.All` | 全部 11 项 |
| `AdminPermissionCatalog.Groups` | 4 个分组（实例 / 卡密 / 云变量 / 黑白名单） |
| `AdminPermissionCatalog.EnforcedByServer` | 服务端强校验的 9 项 |
| `AdminPermissionCatalog.Wildcard` | `"*"`，表示全部权限 |
| `AdminPermissionCatalog.MirrorVersion` | 镜像版本 `2027-01-01.2` |
| `IsKnown(key)` | 是否已知；`"*"` 视为已知，忽略大小写 |
| `IsEnforced(key)` | 服务端是否强校验；未知键返回 `false` |
| `GetName(key)` | 中文名；`"*"` 返回"全部权限"，未知返回 `null` |
| `EnsureKnown(key)` / `EnsureKnownAll(keys)` | 未知键抛 `ArgumentException`，异常信息含可用值清单 |

```csharp
// 枚举全部已知权限（可直接驱动 UI 勾选）
foreach (PermissionItem item in AdminPermissionCatalog.All)
{
    Console.WriteLine($"{item.Key} - {item.Title}（强校验：{item.IsEnforcedByServer}）");
}

// 只取服务端真正校验的 9 个键
foreach (PermissionItem item in AdminPermissionCatalog.EnforcedByServer)
{
    Console.WriteLine(item.Key);
}

// 键判断 / 取中文名 / 是否强校验
bool known = AdminPermissionCatalog.IsKnown("softCreate");       // true
bool enforced = AdminPermissionCatalog.IsEnforced("softCreate"); // true
string? name = AdminPermissionCatalog.GetName("softCreate");     // "实例新增"
```

下发前校验默认开启（[AdminSdkOptions.ValidatePermissionKeys](#122-配置项adminsdkoptions)，默认 `true`）：
`CreateSubUserAsync`、`UpdateSubUserAsync`、`UpdateSubUserPermissionAsync`、`AddSubUserPermissionTypesAsync`、`RemoveSubUserPermissionTypesAsync` 都会在**发请求前**校验 `permissionTypes`，未知键立即抛 `ArgumentException`，避免服务端"照单全收但不生效"。

> 服务端新增权限键而 SDK 尚未更新时，可临时把 `ValidatePermissionKeys` 设为 `false` 放行，随后升级 SDK 并补充镜像。

### 12.8 云变量与黑白名单

云变量支持**两种粒度**：账号级全量、软件实例级。实例维度由 `CloudVariable.SoftwareId` 标记，空串表示全局变量；终端读取时拿到的是「该实例变量 + 全局变量」。

| 方法 | 粒度 | 说明 |
|------|------|------|
| `GetCloudVariablesAsync()` | 账号全量 | 返回所有实例 + 全局 + 停用项，不做任何筛选 |
| `GetCloudVariablesAsync(softwareId, includeGlobal = true, onlyEnabled = false)` | 实例维度 | 本地筛选，不产生额外请求；语义对齐终端接口 |
| `SaveCloudVariablesAsync(IEnumerable<CloudVariable>)` | 账号全量 | **整体覆盖**，容易误删其它实例变量 |
| `SaveCloudVariablesAsync(softwareId, IEnumerable<CloudVariable>)` | 实例维度 | 内部 read-modify-write，**只替换该实例的变量**，其它实例与全局项原样保留 |
| `UpsertCloudVariableAsync(key, value, softwareId, status = "y")` | 实例维度 | 单条新增/更新，仅匹配「同实例 + 同名」，不会改写同名全局变量 |
| `DeleteCloudVariableAsync(key, softwareId = "")` | 实例维度 | 删除指定作用域的单条变量，`softwareId` 留空即删除全局变量 |

```csharp
// 1. 读取某实例的变量（默认带上全局变量）
var vars = await sdk.GetCloudVariablesAsync("软件ID");
foreach (var v in vars.Data!)
{
    Console.WriteLine($"{v.Key} = {v.Value} (状态={v.Status}, 实例={v.SoftwareId})");
}

// 只要启用项、且不要全局变量
var enabled = await sdk.GetCloudVariablesAsync("软件ID", includeGlobal: false, onlyEnabled: true);

// 2. 整份替换某实例的变量（其它实例不受影响）
await sdk.SaveCloudVariablesAsync("软件ID", new List<CloudVariable>
{
    new() { Key = "ApiUrl", Value = "https://api.example.com", Status = "y" },
    new() { Key = "TimeOut", Value = "30", Status = "y" }
});

// 3. 只改一个变量
await sdk.UpsertCloudVariableAsync("ApiUrl", "https://new.api.com", "软件ID");

// 4. 删除一个变量（实例级 / 全局级）
await sdk.DeleteCloudVariableAsync("ApiUrl", "软件ID");
await sdk.DeleteCloudVariableAsync("GlobalFlag");            // softwareId 留空 = 全局

// 5. 账号级全量（谨慎：会覆盖所有实例）
var all = await sdk.GetCloudVariablesAsync();
await sdk.SaveCloudVariablesAsync(all.Data!);
```

实例维度接口的保障：

1. **读取失败即取消写入**：内部先读整账号数据，读取失败直接返回 `Success=false`，绝不提交不完整数据覆盖服务端。
2. **归属校验**：`softwareId` 不属于当前账号时抛 `ArgumentException`，避免写入"孤儿变量"（终端永远读不到）。
3. **同名去重**：同一实例内变量名重复抛 `ArgumentException`；跨实例允许同名（这正是实例维度覆盖全局变量的用法）。
4. **写后复查**：`VerifyWriteOperations = true` 时再读一次并比对该实例的键值，结果写入 `Verified`。

黑白名单仍为账号级整体覆盖：

```csharp
var items = await sdk.GetBlackWhiteListAsync();
await sdk.SaveBlackWhiteListAsync(new List<BlackWhiteItem>
{
    new() { Type = "white", Value = "机器码A", Remark = "内部测试机", SoftwareId = "" }
});
```

> `CloudVariable` 字段：`Key` / `Value` / `Status`（`"y"` 启用）/ `SoftwareId`（空串为全局）。
> `BlackWhiteItem` 字段：`Type`（`white` / `black`）/ `Value` / `Remark` / `SoftwareId`。

### 12.9 客户 / 统计 / 操作日志 / 留言 / GitCode

```csharp
// 终端客户
var customers = await sdk.GetCustomerListAsync(pageNum: 1, limit: 20);
await sdk.DeleteCustomerAsync("客户ID");

// 数据总览：近 10 天访问趋势、各软件小时分布、激活数、本月访问量
var count = await sdk.GetDataCountAsync();

// 操作日志（可按类型、关键字、时间范围筛选）
var events = await sdk.GetEventListAsync(new EventLogQuery
{
    PageNum = 1,
    Limit = 20,
    Type = "api",
    TimeRange = new[] { "2026-01-01 00:00:00", "2026-12-31 23:59:59" }
});

// 留言板（服务端固定返回最新 40 条）
var messages = await sdk.GetChatMessagesAsync();
await sdk.SendChatMessageAsync("你好，这是测试留言");

// GitCode 绑定与上传
var config = await sdk.GetUserConfigAsync();
await sdk.BindGitCodeAsync("https://gitcode.com/用户名/仓库名", "访问令牌");
```

> `EventLogQuery.TimeRange` 必须是 2 个元素，否则抛 `ArgumentException`。

### 12.10 异常与错误分类

```csharp
try
{
    var result = await sdk.GetSoftwareListAsync();
    if (!result.Success)
    {
        // 业务失败：服务端返回的中文提示
        Console.WriteLine(result.Message);
    }
}
catch (AdminApiException ex)
{
    Console.WriteLine($"接口={ex.Endpoint}，HTTP={ex.HttpStatus}，分类={ex.Kind}，消息={ex.Message}");
}
```

| `AdminApiErrorKind` | 含义 |
|---------------------|------|
| `Network` | 网络不可达（DNS 失败、连接被拒绝等） |
| `Timeout` | 请求超时 |
| `Unauthorized` | 鉴权失败（未登录，或 token 失效且静默重登失败） |
| `Server` | 服务端异常（HTTP 5xx） |
| `Serialization` | 响应反序列化失败 |
| `InvalidArgument` | 请求参数非法（通常在发起请求前抛出） |

`AdminApiResult<T>` 字段：

| 字段 | 说明 |
|------|------|
| `Success` | 取自服务端 `success`；写操作复查失败时会被修正为 `false` |
| `Code` | 业务码，`/adm/*` 当前恒为 0 |
| `Message` | 成功/失败提示，失败时为服务端中文消息或复查结论 |
| `Data` | 业务数据，写操作通常为 `null` |
| `RawData` | 服务端原始 `data`（写操作多为时间字符串） |
| `Verified` | 是否已执行写后复查 |

#### 注销与 401 的处理

- **`LogoutAsync()`**：先请求服务端吊销 token，再清理本地状态。服务端调用失败（网络不可达、超时、HTTP 5xx）时**仍会完成本地清理**，此时返回 `Success = false`，`Message` 形如"服务端注销失败（…），本地登录状态已清理。"。因此**不要用 `Success` 判断"是否已登出"**——本地一定已登出，`Success` 只表示服务端 token 是否被成功吊销。
- **`Logout()`**：仅本地清理，不发请求，服务端 token 仍有效直至过期。
- **token 被服务端撤销**（改密、重置密码、注销账号）后，任意接口返回 401 → 抛 `AdminApiException`（`Kind = Unauthorized`）。SDK 会用本地保存的凭据静默重登一次，但旧凭据已失效，**不会重登成功**，只能引导用户重新登录。

### 12.11 数据模型

| 模型 | 关键字段 |
|------|----------|
| `SoftwareInfo` | `SoftwareId`、`Name`、`Version`、`LowVersion`、`Force`、`Remark`、`Notice`、`Url`、`Md5`、`Visit`、`User`、`CreateTime`、`LastTime` |
| `SoftwarePageResult` | `List`、`Count`、`PageNum`、`Limit`、`TotalPages`、`CanUpload` |
| `VisitStatistic` / `VisitPoint` | `VisitList`（`Hours` / `Value`）、`VisitCount` |
| `AuthCardInfo` | `AuthId`、`SoftwareId`（映射 `privateKey`）、`Status`、`MachineCode`、`Day/Hour/Minute`、`Remark`、`BindCount`、`EndTime`、`EndTimeDate`、`Agent`、`IsPermanent`、`IsExpired`、`Remaining` |
| `CreateAuthCardOptions` | `SoftwareId`、`Day`、`Hour`、`Minute`、`Count`、`Remark`、`BindCount` |
| `AuthCardQuery` | `SoftwareId`、`Status`、`QueryExpired`、`TimeType`、`TimeValue`、`AuthId`、`MachineCode`、`Remark`、`AssignStatus`、`Agent`、`PageNum`、`Limit` |
| `AdminLoginResult` | `Token`、`User`、`IsSubUser`、`IsAgent`、`ParentId`、`SoftwareIds`、`PermissionTypes`、`Permissions` |
| `AdminUserInfo` | `User`、`Nick`、`Email`、`Qq`、`Time`、`LastLogin`、`AvatarUrl`、`IsGitcode`、`GitcodeProjectUrl` |
| `AdminPermissions` | `User`、`IsSubUser`、`ParentId`、`SoftwareIds`、`PermissionTypes`、`HasAnySoftware`、`CanViewSoftwareList`、`IsSuperAdmin`，方法 `CanManageSoftware` / `HasPermission` / `Can` |
| `PermissionCatalogSnapshot` | `Version`、`ViewRule`、`Groups`、`MenuRules`、`IsFromServer`、`Items` |
| `PermissionGroup` / `PermissionItem` | `Key`、`Title`、`Items` / `Key`、`Title`、`Desc`、`IsEnforcedByServer` |
| `PermissionViewRule` / `PermissionMenuRule` | `Kind`、`Title` / `NeedSoftware`、`MainOnly` |
| `AdminPermissionCatalog` | 静态镜像：`Groups`（4 组）、`All`（11 项）、`EnforcedByServer`（9 项）、`Wildcard`、`MirrorVersion`、`IsKnown`、`IsEnforced`、`GetName`、`EnsureKnown`、`EnsureKnownAll` |
| `AgentEntryInfo` | `Nick`、`UserName`（服务端已打码）、`AgentCount` |
| `PasswordResetInfo` | `User`、`LoginName`、`Email`（打码） |
| `ResetOpenIdResult` | `OpenId`（32 位大写十六进制，同时是实例报文 AES 密钥） |
| `MyPermissions` / `UserPermissions` | `IsMainUser`、`IsSubUser`、`SoftwareIds`、`PermissionTypes` |
| `SubUserInfo` / `SubUserPageResult` | `User`、`Nick`、`Email`、`ParentId`、`SoftwareIds`、`PermissionTypes`、`IsOnline`、`OnlineCount` |
| `CloudVariable` / `BlackWhiteItem` | 见 12.8 节 |
| `CustomerInfo` | `CustomerId`、`Email`、`NickName`、`AvatarUrl`、`SoftwareId`、`CreateTime`、`Keys` |
| `DataCountResult` / `DailyVisit` | `CountDaily`、`VisitList`、`ActivationCount`、`MonthCount` |
| `EventLogItem` / `ChatMessageItem` | `User`、`Type`、`Message`、`Time` |
| `UserConfigInfo` | `GitcodeName`、`GitcodeRepo`、`GitcodeProjectUrl`、`GitcodeToken`（敏感） |
| `UploadResult` | `Url` |

### 12.12 注意事项

1. **权限校验（服务端强校验 9 项）**：`softCreate`、`softEdit`、`softDelete`、`authCreate`、`authDelete`、`authExport`、`authUnbind`、`cloudVarAdd`、`blackWhiteAdd` 由服务端真正拦截，子账户未授权时返回业务失败（不抛异常）。查看类权限没有独立权限点，规则是"已分配任意实例即可查看"（`AdminPermissions.CanViewSoftwareList` / `HasAnySoftware`）。登录后权限已自动缓存，建议直接用 `sdk.CanManageSoftware(...)` / `sdk.HasPermission(...)` / `sdk.Can(...)` 做**免网络**判断；需要强制刷新时调用 `GetMyPermissionsAsync()` 或 `GetUserPermissionsAsync()`。

2. **其余权限键只影响 UI**：目录共 11 项，除上述 9 项外的 `cloudVarDelete` / `blackWhiteDelete` 仅影响后台按钮显隐，**绕过 UI 直接调接口不会被拦截**（以 `PermissionItem.IsEnforcedByServer` 为准，不能作为安全边界）。下发前校验默认开启，可用 `ValidatePermissionKeys = false` 临时放行。
3. **success 恒真**：服务端删除/更新接口即使未命中数据也返回 `success=true`。把 `VerifyWriteOperations` 设为 `true` 后，SDK 会复查真实结果并修正 `Success`。注意：删除"从未存在"的 ID 仍会回报成功（复查只能确认资源已不存在）。
4. **整体覆盖**：`SaveCloudVariablesAsync(IEnumerable<CloudVariable>)`、`SaveBlackWhiteListAsync` 是全量覆盖，先 `Get...` 备份再 `Save...`，否则会清空线上配置。云变量优先使用实例维度重载或 `UpsertCloudVariableAsync` / `DeleteCloudVariableAsync`，它们内部做 read-modify-write，只影响目标实例。
5. **分页上限**：所有分页方法 `limit` 上限 100，超出自动截断并写日志。
6. **导出差异**：`ExportAuthCardsAsync` 只支持按天数（`day`）过滤，小时/分钟、"仅已过期"条件会被忽略。
7. **上传条件**：需先 `BindGitCodeAsync` 绑定仓库与令牌，且账号注册时间需超过 3 天（服务端 `has_upload`）。
8. **会话安全**：会话文件由 DPAPI 加密，绑定当前 Windows 用户；跨用户复制文件无效。`PersistPassword=false` 时退化为"20 天内免登录"。
9. **资源释放**：`AdminSdk` 实现 `IDisposable`，建议 `using`，退出时自动停止心跳并释放同步对象。
10. **线程安全**：实例方法可并发调用，401 重登有互斥保护；避免在多个线程重复登录同一实例。

### 12.13 完整示例：登录 → 建卡密 → 导出 → 清理

```csharp
using HaiTang.Library.Api2018k.SDK;

using var sdk = new AdminSdk(new AdminSdkOptions
{
    HeartbeatInterval = TimeSpan.FromMinutes(4),
    VerifyWriteOperations = true
});

// 1. 登录
var login = await sdk.LoginAsync("账号", "密码");
if (!login.Success)
{
    Console.WriteLine($"登录失败：{login.Message}");
    return;
}

// 2. 确认具备创建卡密权限
var perms = await sdk.GetMyPermissionsAsync();
bool canCreate = perms.Data is { } p &&
                 (p.PermissionTypes.Contains("*") || p.PermissionTypes.Contains("authCreate"));
if (!canCreate)
{
    Console.WriteLine("当前账号没有创建卡密的权限");
    return;
}

// 3. 创建 2 张 7 天卡密
var created = await sdk.CreateAuthCardsAsync(new CreateAuthCardOptions
{
    SoftwareId = "软件ID",
    Day = 7,
    Count = 2,
    Remark = "示例批次"
});

if (!created.Success)
{
    Console.WriteLine($"创建失败：{created.Message}");
    return;
}

var authIds = created.Data!;
Console.WriteLine($"已创建：{string.Join(",", authIds)}");

// 4. 查询并导出
var page = await sdk.GetAuthCardListAsync(new AuthCardQuery
{
    SoftwareId = "软件ID",
    Remark = "示例批次",
    PageNum = 1,
    Limit = 20
});

foreach (var card in page.Data?.List ?? Array.Empty<AuthCardInfo>())
{
    Console.WriteLine($"{card.AuthId} 激活={card.Status} 永久={card.IsPermanent} 备注={card.Remark}");
}

var exported = await sdk.ExportAuthCardsAsync(new AuthCardQuery { SoftwareId = "软件ID" });
Console.WriteLine($"导出 {exported.Data?.Count ?? 0} 条");

// 5. 清理（复查确保确实删除）
var deleted = await sdk.BatchDeleteAuthCardsAsync(authIds);
Console.WriteLine(deleted.Success && deleted.Verified ? "已删除并复查通过" : deleted.Message);
```

### 12.14 密码与安全

| 方法 | 需要登录 | 返回 | 说明 |
|------|:---:|------|------|
| `ChangeMyPasswordAsync(oldPassword, newPassword, ct)` | 是 | `AdminApiResult<bool>` | 修改当前账号密码（主/子账户通用） |
| `ForgotPasswordAsync(email, ct)` | **否** | `AdminApiResult<bool>` | 申请找回密码（发重置验证码到邮箱） |
| `GetPasswordResetInfoAsync(code, ct)` | **否** | `AdminApiResult<PasswordResetInfo>` | 查询待重置账号信息 |
| `ResetPasswordByCodeAsync(code, newPassword, ct)` | **否** | `AdminApiResult<bool>` | 用验证码重置密码 |
| `ResetOpenIdAsync(ct)` | 是（**仅主账户**） | `AdminApiResult<ResetOpenIdResult>` | 重置 openId（高风险，见下） |
| `ClearFingerIdAsync(ct)` | 是 | `AdminApiResult<bool>` | 清除浏览器指纹绑定 |

#### 12.14.1 修改密码

```csharp
public Task<AdminApiResult<bool>> ChangeMyPasswordAsync(
    string oldPassword,
    string newPassword,
    CancellationToken ct = default)
```

| 参数 | 说明 |
|------|------|
| `oldPassword` | 原密码明文；为空抛 `ArgumentException` |
| `newPassword` | 新密码明文，至少 6 个字符且不能含中文；为空抛 `ArgumentException` |

- 需登录。服务端改密后会作废该账号**全部历史令牌**，因此成功后 SDK 会**立即执行本地 `Logout()`**（内存 token、会话文件、权限缓存、心跳一并清理），返回值仍反映服务端结果。
- 调用方必须引导用户重新登录。

```csharp
var changed = await sdk.ChangeMyPasswordAsync("旧密码", "新密码123456");
if (changed.Success)
{
    Console.WriteLine("密码已修改，请使用新密码重新登录");
}
else
{
    Console.WriteLine($"修改失败：{changed.Message}");
}
```

#### 12.14.2 申请找回密码

```csharp
public Task<AdminApiResult<bool>> ForgotPasswordAsync(
    string email,
    CancellationToken ct = default)
```

- **免登录**；`email` 传空不抛异常（服务端按统一流程处理）。
- 服务端**统一返回成功**，无论邮箱是否存在都不给差异化提示，避免账号被枚举。

```csharp
var sent = await sdk.ForgotPasswordAsync("user@example.com");
Console.WriteLine(sent.Success ? "如果该邮箱已注册，重置验证码已发送" : sent.Message);
```

#### 12.14.3 查询待重置账号信息

```csharp
public Task<AdminApiResult<PasswordResetInfo>> GetPasswordResetInfoAsync(
    string code,
    CancellationToken ct = default)
```

- **免登录**；`code` 为空抛 `ArgumentException`，验证码无效时 `Success = false`。
- `PasswordResetInfo` 字段：`User`（账号名）、`LoginName`（登录名）、`Email`（**打码值**，如 `ab***@qq.com`）。

```csharp
var info = await sdk.GetPasswordResetInfoAsync("邮件中的验证码");
if (info.Success && info.Data is { } target)
{
    Console.WriteLine($"待重置账号：{target.User}（{target.Email}）");
}
```

#### 12.14.4 用验证码重置密码

```csharp
public Task<AdminApiResult<bool>> ResetPasswordByCodeAsync(
    string code,
    string newPassword,
    CancellationToken ct = default)
```

- **免登录**；`code` 或 `newPassword` 为空抛 `ArgumentException`。
- 成功后验证码**立即失效**，需重新申请；服务端同时作废该账号全部历史令牌，若当前已登录，SDK 会同步执行 `Logout()`。

```csharp
var resetPwd = await sdk.ResetPasswordByCodeAsync("邮件中的验证码", "新密码123456");
Console.WriteLine(resetPwd.Success ? "密码已重置，请重新登录" : resetPwd.Message);
```

#### 12.14.5 重置 openId

```csharp
public Task<AdminApiResult<ResetOpenIdResult>> ResetOpenIdAsync(CancellationToken ct = default)
```

- 需登录，且**仅主账户**可调用（子账户会被服务端拒绝）。
- 返回 `ResetOpenIdResult.OpenId`：新生成的 32 位大写十六进制值，同时是实例报文的 AES 加密密钥。

> ⚠️ **高风险操作，务必二次确认后再调用**：`openId` 同时是实例报文与云变量的 AES 加密密钥。重置后：
> 1. 所有终端已缓存的**旧密文与云变量缓存立即失效**，必须重新拉取；
> 2. 已分发的旧 `openId` 无法再解密，**旧客户端必须换钥后才能继续通信**，否则解析全部失败；
> 3. 若你的软件有离线缓存/本地密钥备份，需同步下发新密钥并准备回滚方案。

```csharp
// 请先做 UI 二次确认，再调用
var reset = await sdk.ResetOpenIdAsync();
if (reset.Success && reset.Data is { } result)
{
    Console.WriteLine($"新 openId（务必安全保存并下发给所有终端）：{result.OpenId}");
}
else
{
    Console.WriteLine($"重置失败：{reset.Message}");
}
```

#### 12.14.6 清除指纹绑定

```csharp
public Task<AdminApiResult<bool>> ClearFingerIdAsync(CancellationToken ct = default)
```

- 需登录。清除后该设备的**指纹免密登录（`LoginByFingerAsync`）立即失效**，只能改用账号密码登录（下次登录可重新绑定指纹）。

```csharp
var cleared = await sdk.ClearFingerIdAsync();
Console.WriteLine(cleared.Success ? "指纹绑定已清除" : cleared.Message);
```

---

## 13. Bilibili 服务（扫码登录与用户信息）

命名空间：`HaiTang.Library.Api2018k.Bilibili`

### 13.1 核心类

| 类 | 说明 |
|----|------|
| `BilibiliCookieService` | 扫码登录、Cookie 生命周期管理（保存/读取/校验/清除），实现 `IDisposable` |
| `BilibiliUserService` | 用户信息查询（当前用户、按 UID、关系统计、UP 主数据），实现 `IDisposable` |
| `DeviceInfo` | 设备指纹（`DeviceId` / `DeviceName` / `Platform` / `AppName` / `AppVersion` / `UserAgent`） |
| `CookieData` | Cookie 载体（`SessData` / `BiliJct` / `DedeUserID` / `RefreshToken` / `LastUpdate` / `ExpireTime`） |
| `LoginResult` | 登录结果（`Success` / `Message` / Cookie 字段 / `LoginTime` / `UserInfo`） |
| `BlibiliUserInfo` | 用户信息（`Mid` / `Name` / `Sex` / `Face` / `Sign` / `Level` / `Coins` / `Vip` 等） |
| `UserStat` / `UpStat` | 关注与 UP 主统计（粉丝、关注、播放量等） |

### 13.2 扫码登录与 Cookie 管理

```csharp
public BilibiliCookieService(string cookieFilePath = "cookies.dat", DeviceInfo deviceInfo = null)

public async Task<(string qrcodeKey, string qrcodeUrl)> GenerateQRCodeAsync()
public async Task<LoginResult> StartPollingLoginStatusAsync(string qrcodeKey, IProgress<string> progress = null)
public void StopPolling()
public void SaveCookies(LoginResult loginResult)
public CookieData LoadCookies()
public async Task<bool> ValidateCookiesAsync(CookieData cookies)
public void ClearCookies()
```

```csharp
using var cookieService = new BilibiliCookieService("cookies.dat");

// 1. 生成二维码（qrcodeUrl 交给界面渲染）
var (qrcodeKey, qrcodeUrl) = await cookieService.GenerateQRCodeAsync();

// 2. 轮询扫码状态，progress 可回显"待扫描/已扫描/已确认"
var progress = new Progress<string>(s => Console.WriteLine(s));
LoginResult login = await cookieService.StartPollingLoginStatusAsync(qrcodeKey, progress);

if (login.Success)
{
    cookieService.SaveCookies(login);          // 落盘（由库内部加密处理）

    CookieData? saved = cookieService.LoadCookies();
    bool valid = saved != null && await cookieService.ValidateCookiesAsync(saved);
    Console.WriteLine($"登录成功，Cookie 有效={valid}");
}
```

> `StartPollingLoginStatusAsync` 内部会持续轮询直到成功/超时/取消，可随时调用 `StopPolling()` 中断。

### 13.3 用户信息查询

```csharp
public BilibiliUserService(DeviceInfo deviceInfo = null)

public void SetUserCookies(string sessData, string biliJct)
public async Task<BlibiliUserInfo> GetCurrentUserInfoAsync()
public async Task<BlibiliUserInfo> GetUserInfoByUidAsync(long uid)
public async Task<UserStat> GetUserRelationStatAsync(long uid)
public async Task<UpStat> GetUpStatAsync(long uid)
public async Task<Dictionary<string, object>> GetCompleteUserInfoAsync(long uid = 0)
public async Task<Dictionary<string, object>> GetSimpleUserInfoAsync()
public async Task<string> GetRawUserInfoAsync()
```

```csharp
using var userService = new BilibiliUserService();

CookieData? cookies = cookieService.LoadCookies();
if (cookies != null)
{
    userService.SetUserCookies(cookies.SessData, cookies.BiliJct);

    BlibiliUserInfo me = await userService.GetCurrentUserInfoAsync();
    Console.WriteLine($"{me.Name}（UID {me.Mid}）等级 Lv.{me.Level} 会员={me.Vip.VipType}");

    UserStat stat = await userService.GetUserRelationStatAsync(me.Mid);
    Console.WriteLine($"粉丝 {stat.Follower} / 关注 {stat.Following}");

    // 原始 JSON（排查接口字段变化时使用）
    string raw = await userService.GetRawUserInfoAsync();
}
```

> `BlibiliUserInfo`（注意类名为库内既有拼写）是强类型结果；`GetCompleteUserInfoAsync` / `GetSimpleUserInfoAsync` 返回字典形式的聚合数据；`GetRawUserInfoAsync` 直接返回接口原始 JSON 字符串。

---

**生成时间**: 2026年12月16日