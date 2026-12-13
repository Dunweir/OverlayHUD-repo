# OverlayHUD build

OverlayHUD 26.12.3 runs inside R.E.P.O. using BepInEx 5 and Unity. The retired Electron implementation remains in the repository for reference.

Build on Windows with the .NET SDK and the game installed. Check the game assembly paths in `OverlayHUD.csproj`. From the repository root, run:

```powershell
dotnet build overlay-hud/OverlayHUD.csproj -c Release
.\tools\Build-Packages.ps1
```

The DLL is written to `overlay-hud/bin/NativeOnly/Release/net472/`. The packaging script builds in an isolated directory and writes `EgorSalad-OverlayHUD-26.12.3-Native.zip` with the DLL, icon, manifest, README, changelog, license and third-party notices at the root. Use `-Force` to replace an existing archive.

The F5 editor uses the installed game's `Assembly-CSharp.dll` and Unity menu components. The game supplies those assemblies at runtime. Run `dotnet run --project tests/menu/Menu.Tests.csproj -c Release` to exercise the editor and BepInEx settings with a simulated page stack. Run `dotnet run --project tests/native-hud/NativeHud.Tests.csproj -c Release` to check preview data and HUD behavior. Check menu rendering, focus, transitions and sound in R.E.P.O.

See the [project README](../README.md) for controls, migration and multiplayer behavior.
