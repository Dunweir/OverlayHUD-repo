# Changelog

## 26.12.4

### English

- **F5 opens the in-game editor** from the main menu, lobby, pause menu or a run. Changes save automatically. REPOConfig is optional. Rebind F5 with `OpenMenuKey` under `[Controls]`. **F11** still toggles the HUD.
- The editor opens with the game's settings animation and remembers your last tab until the next level.
- **Live preview** shows animated sample data even when the HUD is hidden. Zoom from 1× to 4×, drag the background to pan or switch to full screen. Press **Esc** to return. Preview zoom leaves the actual HUD scale unchanged.
- Drag the HUD and broken item alerts in the preview. They snap to the edges of the safe area and to centre lines. Hold **Shift** to move freely. Vertical centring keeps the HUD centred as rows appear or disappear.
- Switch presets and manage three save slots in the editor. Overwriting a slot requires confirmation.
- **All 21 R.E.P.O. locales** are available in **F5 → Appearance → Language**. New profiles use the system display language when supported, otherwise English. Existing language choices carry over.
- A one-time tip at the bottom of the screen shows the current settings shortcut. It replaces hover labels for monsters and upgrades. Turn on **Effects → Tips** to replay it.
- Broken item alerts are off in all four built-in presets. Saved layouts keep their preference. Enable alerts under **Effects**, position them relative to the HUD or screen centre and adjust X and Y independently.
- The HUD hides during the full-screen moon phase announcement and returns when it ends or is skipped.
- Header captions and number formatting are reused between refreshes. The mod icon now matches the Game HUD.

### Русский

- **Редактор по F5** доступен в главном меню, лобби, на паузе и во время забега. Изменения сохраняются автоматически. REPOConfig для редактора не нужен. Клавишу можно изменить в `[Controls] OpenMenuKey`. **F11** по-прежнему скрывает и показывает HUD.
- Меню открывается с той же анимацией, что и настройки игры. До смены уровня редактор запоминает последнюю вкладку.
- **Предпросмотр** показывает анимированный пример даже при скрытом HUD. Его можно увеличить от 1× до 4×, перетащить за фон или развернуть на весь экран. **Esc** возвращает в редактор. Увеличение примера не меняет масштаб HUD в игре.
- HUD и уведомления можно перетаскивать в примере. Они привязываются к границам безопасной области и центральным линиям. **Shift** временно отключает привязку. Теперь HUD можно центрировать по вертикали. При изменении числа рядов он останется по центру.
- В редакторе можно переключать пресеты и сохранять свои раскладки в трёх слотах. Перед перезаписью появится запрос подтверждения.
- В разделе **F5 → Внешний вид → Язык** доступен **21 язык R.E.P.O.** В новом профиле выбирается язык интерфейса системы или английский, если перевода нет. При обновлении выбранный язык сохраняется.
- Вместо подписей при наведении на монстров и улучшения внизу экрана один раз появляется подсказка с текущей клавишей настроек. Для повтора включите **Эффекты → Подсказки**.
- Уведомления о поломках выключены во всех четырёх встроенных пресетах. В сохранённых раскладках остаётся прежняя настройка. В разделе **Эффекты** можно включить уведомления, привязать их к HUD или центру экрана и настроить сдвиг по X и Y.
- HUD скрывается на время полноэкранного объявления фазы Луны и возвращается, когда оно заканчивается или игрок его пропускает.
- Подписи верхней панели и формат чисел больше не подготавливаются заново при каждом обновлении. Иконка мода обновлена в игровом стиле.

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
