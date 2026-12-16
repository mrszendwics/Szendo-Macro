# Szendo Macro

## Release builds

- [PC build v2](./releases/Szendo%20Macro%20v2.exe)
- [Controller build v1](./releases/Szendo%20Macro%20Controller%20v1.exe)
- [PC setup v2](./releases/Szendo%20Macro%20Setup%20v2.exe)
- [Controller setup v1](./releases/Szendo%20Macro%20Controller%20Setup%20v1.exe)

Transparent source release for the Szendo Macro Windows desktop application.

The repository is intentionally public so users can inspect the implementation, build it themselves, and verify downloaded releases against published SHA-256 checksums. The application is a Windows Forms/.NET 8 project and does not require the Discord bot to be running on the user's computer for rank verification.

## Running the setup

The published setup is a self-contained Windows x64 build. On a supported Windows 10/11 x64 computer, users do not need to install .NET, the .NET Desktop Runtime, or a separate DirectX/XInput package. The standard build keeps keyboard and mouse input lightweight; controller input is provided by the separate Controller build.

## Controller build

`Szendo Macro Controller` is a separate build for users who want controller buttons as macro triggers. It uses SDL3's normalized Gamepad API, so it supports the standard mappings exposed by Xbox/XInput, PlayStation, Nintendo Switch, DirectInput and many HID controllers: D-pad, A/B/X/Y, left/right bumpers, left/right stick clicks, left/right triggers, Start, and Back. A controller with no SDL3 gamepad mapping may still need a platform-specific mapping; it is not possible to promise support for every proprietary HID device. Its settings are kept in a separate `SZENDO Macro Controller` profile directory.

The controller is an input trigger only. Windows XInput has no supported API for sending virtual controller button presses back to a game, so macro actions still emit the configured keyboard/mouse output. A virtual-gamepad driver would be a separate optional dependency and is not bundled.

## What the app does

- Provides configurable keyboard, mouse, and controller bindings for the supported macro modules.
- Uses Discord OAuth to check membership and roles when access verification is enabled.
- Applies the highest matching role in this order: Owner, Dev, Booster, VIP, then Free.
- Denies access for the configured banned role and shows an appeal message instead of the macro UI.
- Stores optional Discord bot credentials in Windows Credential Manager, never in the normal settings file.
- Keeps telemetry such as CPU, RAM, and GPU values local to the device for display.
- The setup package replaces only a verified existing Szendo Macro installation and removes its known shortcuts/registration before installing the new payload. It does not delete unrelated files or its own running installer.

The role IDs and OAuth behaviour are visible in [`DiscordMembershipGate.cs`](./SzendoMacroUI/DiscordMembershipGate.cs). No bot token, API key, password, or private signing key belongs in this repository.

## Build from source

Requirements:

- Windows 10/11 x64
- .NET 8 SDK

From a PowerShell prompt in the repository directory:

```powershell
dotnet restore ".\Szendo Macro.csproj"
dotnet publish ".\Szendo Macro.csproj" `
  -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o ".\artifacts\portable"
```

The resulting executable is a self-contained Windows build. A developer build can be created with `-p:SzendoDevBuild=true`; this changes the assembly name only and does not disable safety or access checks.

## Verifying a release

Download the executable from the Releases page and compare its SHA-256 value with [`SHA256SUMS.txt`](./SHA256SUMS.txt):

```powershell
Get-FileHash ".\Szendo Macro 1.5.90.exe" -Algorithm SHA256
```

GitHub has a 100 MB limit for normal repository blobs, so the large portable and setup executables should be published as GitHub Release assets rather than committed to the source tree.

## Privacy and security

Read [`SECURITY.md`](./SECURITY.md) before reporting an issue. The app does not intentionally collect private files, passwords, private messages, or raw keystroke history. Discord verification sends the minimum OAuth request needed to identify the signed-in user and check membership/roles. Never paste a bot token or API token into an issue, pull request, screenshot, or chat.

## License

This source release is provided under the MIT License; see [`LICENSE`](./LICENSE).
