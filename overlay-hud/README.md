# OverlayHUD build

OverlayHUD 26.12.2 runs inside R.E.P.O. using BepInEx 5 and Unity. The retired Electron implementation remains in the repository for reference.

Build on Windows with the .NET SDK and the game installed. Check the game assembly paths in `OverlayHUD.csproj`. From the repository root, run:

```powershell
dotnet build overlay-hud/OverlayHUD.csproj -c Release
.\tools\Build-Packages.ps1
```

The DLL is written to `overlay-hud/bin/NativeOnly/Release/net472/`. The packaging script builds in an isolated directory and writes `EgorSalad-OverlayHUD-26.12.2-Native.zip` with the DLL, icon, manifest, README, changelog, license and third-party notices at the root. Use `-Force` to replace an existing archive.

See the [project README](../README.md) for controls, migration and multiplayer behavior.
