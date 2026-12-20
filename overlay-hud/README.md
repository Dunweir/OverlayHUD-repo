# OverlayHUD build

OverlayHUD 26.12.4 runs inside R.E.P.O. using BepInEx 5 and Unity. The retired Electron implementation remains in the repository for reference.

Build on Windows with the .NET SDK and the game installed. Check the game assembly paths in `OverlayHUD.csproj`. From the repository root, run:

```powershell
dotnet build overlay-hud/OverlayHUD.csproj -c Release
.\tools\Build-Packages.ps1
```

The DLL is written to `overlay-hud/bin/NativeOnly/Release/net472/`. The packaging script builds in an isolated directory and writes `EgorSalad-OverlayHUD-26.12.4-Native.zip` with the DLL, icon, manifest, README, changelog, license and third-party notices at the root. Use `-Force` to replace an existing archive.

The F5 editor uses the installed game's `Assembly-CSharp.dll` and Unity menu components. The game supplies those assemblies at runtime. Run `dotnet run --project tests/menu/Menu.Tests.csproj -c Release` to exercise the editor and BepInEx settings with a simulated page stack. Run `dotnet run --project tests/native-hud/NativeHud.Tests.csproj -c Release` to check preview data and HUD behavior. Check menu rendering, focus, transitions and sound in R.E.P.O.

See the [project README](../README.md) for controls, migration and multiplayer behavior.

## Languages

Each UTF-8 catalog in `Languages/` is embedded in the DLL. Keep its keys in sync with `en.json`. The registry in `NativeHudLanguage.cs` maps saved codes to Unity locales and language names. The editor uses short upgrade labels that also work in the main menu. Session logs load official names from the game's HUD table after gameplay starts.

Keep one `{0}` placeholder in `OpenSettingsTip` for the configured shortcut. `NativeTipPanel` uses the game's text strip and progress bar without registering a lesson with `TutorialDirector`. `[Effects] ShowTips` stores the pending tip per profile and stays outside layout presets.

Run `dotnet run --project tests/localization -c Release` to check table loading, live switches and fallbacks. To compare the registry and required keys with your installation, run `uv run --with UnityPy==1.25.4 python tests/localization/verify-game-tables.py "C:\Program Files (x86)\Steam\steamapps\common\REPO\REPO_Data"` from the repository root.
