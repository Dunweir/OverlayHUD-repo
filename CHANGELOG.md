# Changelog

## 26.12.4

- Press **F5** to customize OverlayHUD from the main menu, lobby, pause menu or a run. Changes save automatically. The editor works without REPOConfig.
- Rebind the editor in `BepInEx/config/OverlayHUD.cfg` under `[Controls]` with `OpenMenuKey = F5`. **F11** still toggles HUD visibility.
- **F5** reopens the last settings tab used on the current level. The editor returns to **Presets** when a new level loads.
- Preview the layout with animated sample data, switch to full screen, and use **Esc** to return. The preview works while the HUD is hidden and keeps the current run's data separate.
- Zoom into the small preview from 1× to 4× with the mouse wheel or the **−** and **+** buttons. Drag to pan and click the multiplier to reset. Zoom leaves HUD scale and presets unchanged.
- Apply presets and manage three layout slots in the editor. Replacing a saved layout requires confirmation.
- Updated the mod icon to match the Game HUD.

## 26.12.3

- Added four HUD presets. `Default` restores the standard Game layout. `Fair` shows the level, timer, losses, upgrades and monster icons with group counts. `Legacy` uses Classic with the original icons and game UI effects turned off. `Only Level` shows the level and timer at 115% scale.
- Save up to three layouts with `SaveToSlot`. `Custom` recalls your latest manual edits and `Original` restores your layout from before the first preset switch or slot save. Presets leave pause-menu visibility, language, hotkeys and encounter rules unchanged.
- Added `AnchorToBottom` in Layout to keep the HUD above the bottom edge as it grows. Added `ShowDamageFlash` in Effects to control the red hit flash separately from damage numbers.
- Added cosmetic box counters to Game and Classic. By default, the HUD shows remaining and total boxes under the timer. Choose `ByRarity` to show counts in two rows next to map value and losses, aligned like upgrades. Extracted and destroyed boxes drop out of the count.
- Adjust `ByRarity` counters independently of upgrades with `CosmeticBoxSize` in Layout. The same slider works in Game and Classic.
- Added live upgrade sorting by count or icon color, in ascending or descending order. The default remains highest count first.
- Fixed a lone monster icon appearing before the rest of the roster at level start in both styles. Early encounters and proximity updates are preserved.

## 26.12.2

- Fixed an invalid operation handle exception when the game cannot initialize localization or releases a HUD string table during loading. OverlayHUD now requests translations after the first level is ready and uses fallback names if localization is unavailable.

## 26.12.1

- Encounter timestamps now record Pony as `Пони` in Russian and `Pony` in English, even if the localization tables are still loading.
- Fixed an extra monster card appearing while a Gnome or Banger pack was being identified. In both HUD styles, a fourth Gnome updates the existing card from ×3 to ×4. Separate packs keep their own cards.
- Fixed late monster reveals when approaching from behind. The HUD checks visible points from the local camera even when the enemy's on-screen sensor has not updated.
- Looking directly at a monster’s body within 3 m also counts when its head and center are outside the frame. Walls block this check. Hidden still requires visible footprints or breath.

## 26.12.0

- OverlayHUD now ships as an in-game Unity HUD only. Game style uses inventory slots, Taxman emoji and animated labels. Item destruction notifications stack in both styles.
- F11 toggles HUD visibility. Rebind it under Controls. Language, style, game UI effects, pause-menu visibility and legacy icons are grouped under Appearance.
- New configs use Game style, hide the HUD in the pause menu and show destroyed-item alerts. REPOConfig can edit the toggle key and existing key combinations.
- Fixed missing destroyed-item alerts on multiplayer clients when the host removes the valuable directly through Photon.
- Existing settings migrate to the new sections. AlwaysShowMonsters replaces RevealMonstersOnEncounter with the opposite value to preserve encounter preferences.
- Audited all 31 enemy prefabs. Nearby monsters with missing, disabled or short-range sensors can be encountered from behind. Hidden can be recognized by visible footprints and breath. Visibility checks respect walls and local camera bounds and share a one-monster-per-frame budget.
- Fixed teammate proximity counting as a personal encounter with blind enemies. Clients can also use targeted sight confirmations from compatible hosts.

## 26.11.7

- Added a personal detection bar beneath monster HP. Blue shows progress toward detection. Red pulses while the monster sees you or continues tracking you during a chase. Both host and client need the update for multiplayer detection.
- Monster HP hides during despawn. With encounter-based reveals disabled, the tracker shows the known roster on level entry, including inactive monsters.
- Fixed Hauler loss tracking. Loading valuables preserves their value. Destroying a loaded Hauler counts its cargo once.
- Renamed the config file to `OverlayHUD.cfg`, removed section numbers and renamed `RequireLineOfSight` to `RevealMonstersOnEncounter`. Existing settings migrate on startup.
- Timestamp recording defaults to off. Saved preferences still apply.

## 26.11.6

- Updated the mod icon and centred Gnome artwork on its tile.

## 26.11.5

- Updated 30 monster icons. Enable `LegacyIcons` in `[Appearance]` to use the original artwork.
