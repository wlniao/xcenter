# Wlniao.XCenter

[中文](README.md) | [English](README.en.md)

[![GitHub License](https://img.shields.io/github/license/wlniao/xcore)](https://github.com/wlniao/xcore)
[![NuGet Version](https://img.shields.io/nuget/v/Wlniao.XCenter)](https://www.nuget.org/packages/Wlniao.XCenter/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/Wlniao.XCenter)](https://www.nuget.org/packages/Wlniao.XCenter/)

`Wlniao.XCenter` 是 Wlniao / XCore 体系的认证与 SaaS 上下文组件，面向受支持的 .NET 版本，许可证为 Apache-2.0。

## 核心能力

- **平台上下文**：`Wlniao.XCenter.Context` 负责加载租户、应用、域名与品牌信息，并提供平台接口数据访问入口。
- **MVC 集成**：`XAppController` 继承 `XCoreController`，提供授权检查、会话检查与统一的 AOT 安全输出序列化。
- **会话与 EMI**：提供 `XSession`、EMI 上下文与 EMI 控制器，支持主平台登录会话和消息处理。
- **跨服务请求**：`Wlniao.XServer.TokenApi` 使用签名、时间窗与重放防护调用平台接口；用法与 `Wlniao.XCore` 的 `XApi` 保持一致。
- **NativeAOT / 裁剪支持**：开启 Trim/AOT 分析器，通过源生成 `JsonContext` 登记载荷类型；引用 `Context` 后启用严格裁剪诊断，未登记类型快速失败。
- **AI 技能**：随包分发 `skills/wlniao-xcenter/SKILL.md`，内嵌 MUST 规则、配置键、签名与反例。

## 安装

```bash
dotnet add package Wlniao.XCenter
```

依赖 `Wlniao.XCore` 与 `Wlniao.AspNetCore`。升级时建议保持相互版本一致。

## 目录结构

```text
.
├── README.md
├── README.en.md
├── CHANGELOG.md
├── license.txt
├── wlniao.png
└── Wlniao.XCenter/
    ├── Wlniao.XCenter.csproj
    ├── Directory.Build.props
    ├── JsonContext.cs
    ├── Models/
    ├── XCenter/          # Context、XAppController、XSession、EMI 控制器
    ├── XServer/          # TokenApi、TokenApiController
    └── skills/           # 随包分发的 AI 技能
```

## 快速上手

### 使用源生成元数据调用平台接口

```csharp
[System.Text.Json.Serialization.JsonSerializable(typeof(QueryReq))]
[System.Text.Json.Serialization.JsonSerializable(typeof(ResultDto))]
internal partial class MyJsonContext : System.Text.Json.Serialization.JsonSerializerContext { }

var requestJson = Wlniao.Json.Serialize(request, MyJsonContext.Default.QueryReq);
var result = Wlniao.XServer.TokenApi.Request<ResultDto>(
    node, url, token, requestJson, MyJsonContext.Default.ResultDto);
```

### 控制器集成

```csharp
public class MyController : Wlniao.XCenter.XAppController
{
    // 使用 CheckAuth / CheckSession 做平台授权与登录会话检查
}
```

## 常用配置键

| 键 | 用途 |
|---|---|
| `XCenterApp` / `XCenterToken` / `XCenterAppToken` | 应用身份与通讯密钥 |
| `XCenterOwner` / `XCenterName` / `XCenterBrand` / `XCenterDomain` | 租户与品牌信息 |
| `XCenterSm4Key` / `XCenterCertSn` / `XCenterPrivkey` / `XCenterServerKey` | 通讯加密与证书配置 |
| `XCenterEmi` / `AllowPermission` | EMI 与权限校验 |
| `AuthifyHost` | 认证服务地址，默认 `https://authify.cn` |

会话加密使用 `Wlniao.XCore.SessionSafeKey`；旧配置键 `SessionEncryptKey` 已失效。

## AOT / 裁剪约定

- 请求体与响应载荷使用具名 DTO，并登记到 `JsonContext`；禁止匿名类型参与序列化。
- `TokenApi.Request<T>` 只接受 `dataJson` + 响应载荷 `T` 的 `JsonTypeInfo<T>`。
- `XAppController` 的输出载荷需在 `Wlniao.XCenter.JsonContext` 或 `Wlniao.XCore.JsonContext` 中登记。
- 引用 `Context` 会启用 `Json.StrictTrimDiagnostics = true`；CoreCLR 行为不变，AOT / 裁剪下未登记类型直接抛 `NotSupportedException`。

## 仓库同步

仓库包含 `.gitea/workflows/sync.yml`：在 `main` 分支 push 或手动触发时，将 `main` 强制同步到由 Actions 内置 `GITHUB_REPOSITORY` 推导出的 GitHub 同名仓库。运行前可在 Gitea 仓库变量中配置 `TOKEN_KEY`（要读取的密钥名称，默认 `SYNC_TOKEN`），并在仓库密钥中配置对应的 GitHub 写权限令牌。

## AI 技能

本包随包附带 `skills/wlniao-xcenter/SKILL.md`，覆盖 `TokenApi.Request<T>` 的 `dataJson` + `JsonTypeInfo<T>` 签名、引用 `Context` 后的 AOT 严格诊断与输出序列化约定。随包版本分发，可用 `dotnet-inspect` 发现、`dotnet-package-skills install` 入仓到 `.agents/skills/`。完整签名、配置键、反例与自检清单均已内嵌到技能正文。

## License

Apache-2.0，详见 `license.txt`。
