# Wlniao.XCenter

[中文](README.md) | [English](README.en.md)

[![GitHub License](https://img.shields.io/github/license/wlniao/xcore)](https://github.com/wlniao/xcore)
[![NuGet Version](https://img.shields.io/nuget/v/Wlniao.XCenter)](https://www.nuget.org/packages/Wlniao.XCenter/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/Wlniao.XCenter)](https://www.nuget.org/packages/Wlniao.XCenter/)

`Wlniao.XCenter` is the authentication and SaaS context component of the Wlniao / XCore ecosystem for supported .NET versions. It is licensed under Apache-2.0.

## Features

- **Platform context**: `Wlniao.XCenter.Context` loads tenant, application, domain, and brand information, and provides access to platform APIs.
- **MVC integration**: `XAppController` extends `XCoreController` and provides authorization checks, session checks, and unified AOT-safe output serialization.
- **Sessions and EMI**: `XSession`, EMI context, and EMI controllers support platform login sessions and message handling.
- **Cross-service requests**: `Wlniao.XServer.TokenApi` calls platform APIs with signing, a time window, and replay protection. Its usage matches `Wlniao.XCore.XApi`.
- **NativeAOT / trimming support**: Trim/AOT analyzers are enabled. Payload types are registered through source-generated `JsonContext`; referencing `Context` enables strict trimming diagnostics and fails fast on unregistered types.
- **AI skill**: Ships with `skills/wlniao-xcenter/SKILL.md`, containing MUST rules, configuration keys, signatures, and counterexamples.

## Installation

```bash
dotnet add package Wlniao.XCenter
```

It depends on `Wlniao.XCore` and `Wlniao.AspNetCore`. Keep related package versions aligned when upgrading.

## Repository Layout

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
    ├── XCenter/          # Context, XAppController, XSession, EMI controllers
    ├── XServer/          # TokenApi, TokenApiController
    └── skills/           # bundled AI skill
```

## Quick Start

### Call a platform API with source-generated metadata

```csharp
[System.Text.Json.Serialization.JsonSerializable(typeof(QueryReq))]
[System.Text.Json.Serialization.JsonSerializable(typeof(ResultDto))]
internal partial class MyJsonContext : System.Text.Json.Serialization.JsonSerializerContext { }

var requestJson = Wlniao.Json.Serialize(request, MyJsonContext.Default.QueryReq);
var result = Wlniao.XServer.TokenApi.Request<ResultDto>(
    node, url, token, requestJson, MyJsonContext.Default.ResultDto);
```

### Controller integration

```csharp
public class MyController : Wlniao.XCenter.XAppController
{
    // Use CheckAuth / CheckSession for platform authorization and login session checks
}
```

## Common Configuration Keys

| Key | Purpose |
|---|---|
| `XCenterApp` / `XCenterToken` / `XCenterAppToken` | Application identity and communication secrets |
| `XCenterOwner` / `XCenterName` / `XCenterBrand` / `XCenterDomain` | Tenant and brand information |
| `XCenterSm4Key` / `XCenterCertSn` / `XCenterPrivkey` / `XCenterServerKey` | Communication encryption and certificate settings |
| `XCenterEmi` / `AllowPermission` | EMI and permission checks |
| `AuthifyHost` | Authentication service host, defaults to `https://authify.cn` |

Session encryption uses `Wlniao.XCore.SessionSafeKey`; the legacy configuration key `SessionEncryptKey` no longer takes effect.

## AOT / Trimming Conventions

- Use named DTOs for request and response payloads and register them in `JsonContext`; do not serialize anonymous types.
- `TokenApi.Request<T>` accepts only `dataJson` plus the `JsonTypeInfo<T>` metadata of the response payload `T`.
- `XAppController` output payloads must be registered in either `Wlniao.XCenter.JsonContext` or `Wlniao.XCore.JsonContext`.
- Referencing `Context` enables `Json.StrictTrimDiagnostics = true`. CoreCLR behavior is unchanged; unregistered types throw `NotSupportedException` under AOT / trimming.

## Changelog

See [CHANGELOG.md](CHANGELOG.md) for public API changes, breaking changes, and migration examples.

## Repository Sync

`.gitea/workflows/sync.yml` force-pushes `main` to the same-named GitHub repository derived from the built-in Actions variable `GITHUB_REPOSITORY` when `main` is pushed or the workflow is triggered manually. Before enabling it, optionally configure the Gitea repository variable `TOKEN_KEY` with the name of the secret to read (defaults to `SYNC_TOKEN`), and store the GitHub token with write access under that secret name.

## AI Skill

The package ships with `skills/wlniao-xcenter/SKILL.md`, covering the `dataJson` + `JsonTypeInfo<T>` signature of `TokenApi.Request<T>`, strict AOT diagnostics after referencing `Context`, and output serialization conventions. The skill is distributed with the package. Use `dotnet-inspect` to discover it and `dotnet-package-skills install` to add it to `.agents/skills/`. The full signatures, configuration keys, counterexamples, and checklist are embedded in the skill itself.

## License

Apache-2.0. See `license.txt`.
