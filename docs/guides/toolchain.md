# Toolchain Record

Actual versions and commands used in the development environment. Verified, not assumed.

## Operating system

| Item | Value |
|---|---|
| Distribution | Debian GNU/Linux 13 (trixie) |
| Kernel libc | glibc 2.41 |
| CPU / RAM | 4 vCPU / 15 GiB |

## .NET SDKs

Both SDKs are installed side by side in `/usr/local/dotnet` and exposed via `/usr/local/bin/dotnet`.

| SDK | Role | Verification |
|---|---|---|
| 10.0.405 | Primary development and test SDK (pinned in `global.json`) | `dotnet --list-sdks` |
| 8.0.428 | Compatibility build (`netstandard2.1` libraries) | `dotnet --list-sdks` |

Installed runtimes: `Microsoft.NETCore.App` 10.0.16 and 8.0.34; `Microsoft.AspNetCore.App` 10.0.16 and 8.0.34.

## Commands used

```bash
# Globalization support (ICU) — required by .NET on Debian
sudo apt-get update -qq
sudo apt-get install -y libicu76          # 76.1-4

# SDKs (official distribution tarballs)
curl -sSL -o /tmp/dotnet-sdk-10.0.405.tar.gz \
  https://builds.dotnet.microsoft.com/dotnet/Sdk/10.0.405/dotnet-sdk-10.0.405-linux-x64.tar.gz
curl -sSL -o /tmp/dotnet-sdk-8.0.428.tar.gz \
  https://builds.dotnet.microsoft.com/dotnet/Sdk/8.0.428/dotnet-sdk-8.0.428-linux-x64.tar.gz
sudo mkdir -p /usr/local/dotnet
sudo tar -xzf /tmp/dotnet-sdk-8.0.428.tar.gz  -C /usr/local/dotnet
sudo tar -xzf /tmp/dotnet-sdk-10.0.405.tar.gz -C /usr/local/dotnet
sudo ln -sf /usr/local/dotnet/dotnet /usr/local/bin/dotnet

export DOTNET_ROOT=/usr/local/dotnet
export PATH=/usr/local/dotnet:$PATH
```

## Package versions

Declared once in `Directory.Packages.props` (Central Package Management).

| Package | Version | Used by |
|---|---|---|
| NUnit | 4.6.1 | test projects |
| NUnit3TestAdapter | 6.4.0 | test projects |
| Microsoft.NET.Test.Sdk | 18.13.0 | test projects |
| BenchmarkDotNet | 0.15.8 | performance project |

`System.Text.Json` is not referenced yet; it enters with M6 in `DungeonForge.Serialization` only (ADR-0006).

## Not available in this environment

| Tool | Impact |
|---|---|
| Unity Editor (2022.3 / Unity 6) | Unity integration is structurally validated only (ADR-0005) |
| Docker | Not needed for M0 |
| Code coverage collector | No coverage gate yet (ADR-0011) |
