# OverlayHUD 26.12.3

**Monster and loot tracker for R.E.P.O. / Трекер монстров и ценностей для R.E.P.O.**

AI tools including Claude and GPT were used to create OverlayHUD.

При создании OverlayHUD использовались ИИ-инструменты Claude и GPT.

[English](#english) · [Русский](#русский)

## Gameplay / Геймплей

### Monster detection / Обнаружение игрока

Three Bangers enter the corridor. The fifth tile reveals the group (×3). Watch the blue bar below its health turn red and the Taxman emoji appear as they spot the player.

В коридоре появляются три подрывника. Пятая карточка раскрывает группу (×3). Когда подрывники замечают игрока, голубая полоска под ХП становится красной и появляются эмодзи налоговика.

![Three Bangers spot the player / Подрывники замечают игрока](https://raw.githubusercontent.com/Dunweir/OverlayHUD-repo/master/docs/images/26.12.0/banger-encounter.webp)

### Damage and respawn / Урон и респавн

Watch the sixth tile from the left. The monster loses health after the shot. When it dies, the portrait darkens and a respawn timer of about 15 minutes appears below it.

На шестой карточке слева видно, как после выстрела падает здоровье. Когда монстр погибает, портрет темнеет и под ним появляется таймер респавна примерно на 15 минут.

![Monster health and respawn countdown / Здоровье монстра и таймер респавна](https://raw.githubusercontent.com/Dunweir/OverlayHUD-repo/master/docs/images/26.12.0/monster-respawn.webp)

### Broken valuable / Разрушение предмета

A $7,000 valuable breaks. The loss total rises from $14,229 to $21,229, and a message below the tiles names the player and the item.

Игрок разбивает ценность за $7 000. Потери увеличиваются с $14 229 до $21 229. Под карточками появляется уведомление с именем игрока и названием предмета.

![Broken valuable, loss total and notification / Поломка, потери и уведомление](https://raw.githubusercontent.com/Dunweir/OverlayHUD-repo/master/docs/images/26.12.0/valuable-destroyed.webp)

### Game UI effects / Эффекты игрового интерфейса

The same HUD before and after toggling `UseGameUIEffects`, shown at the same scale. / Один и тот же HUD до и после переключения `UseGameUIEffects`, в одинаковом масштабе.

**On · Включено** — game glow and colour fringing / свечение и цветные контуры

![Game UI effects on / Игровые эффекты включены](https://raw.githubusercontent.com/Dunweir/OverlayHUD-repo/master/docs/images/26.12.0/ui-effects-on.png)

**Off · Выключено** — crisp text and icons / чёткие цифры и иконки

![Game UI effects off / Игровые эффекты выключены](https://raw.githubusercontent.com/Dunweir/OverlayHUD-repo/master/docs/images/26.12.0/ui-effects-off.png)

## English

Keep track of your run without leaving the game. OverlayHUD displays encountered monsters, player upgrades and valuable statistics directly inside R.E.P.O., with a customizable layout and optional visual effects.

This is the **Native edition**: the HUD is rendered through Unity, with its fonts and icons bundled into the plugin. No separate application or window is required.

New configs select `Game` style and hide the HUD in the pause menu. Change either setting under **Appearance**. Map value and losses use the level timer's typography with Taxman emoji. `WrapValueLabels` stacks map value above losses when enabled and puts the amounts side by side when disabled. Monster portraits use the inventory slot background. Health and detection bars span each portrait in six segments. When an item takes damage, the loss counter flashes and counts up to the new total. When a monster spots you, its detection bar shows three Taxman emoji in order: a monster, a watching eye, and the player. Destroyed-item alerts show the player and item in red and the word “destroyed” in white. Both styles use the `UseGameUIEffects` setting in **Appearance**.

### Features

- **Monster information** — health bars, required grab strength, grouped counts, respawn timers and circular respawn indicators.
- **Run overview** — current level, elapsed time, remaining valuable value and losses.
- **Cosmetic boxes** — in `[Information]`, toggle `ShowCosmeticBoxes` and choose a `CosmeticBoxLayout`. `UnderTimer` (default) shows remaining/total under the timer or in its place when hidden. `ByRarity` arranges counts in two rows beside map value and losses. Rows follow `Alignment`. Adjust their size independently in both styles with `[Layout] CosmeticBoxSize` (20–64, default 38). Extracted and destroyed boxes leave the count. The counter hides at zero.
- **Player upgrades** — show or hide individual icons. In `[Upgrades]`, set `SortBy` to `Count` (default) or `Color` and `SortOrder` to `Descending` (default) or `Ascending`. Color groups are sorted by quantity within each group.
- **Visual feedback** — proximity waves, floating damage numbers, animations and destroyed-item notifications showing the last holder. Alerts are enabled by default and work on clients even when the host has no OverlayHUD. Each break appears on its own line for six seconds.
- **Flexible layout** — horizontal or grid layouts, alignment, offsets, scale, icon sizes, rows and columns.
- **Russian and English** — localized interface and official game names in tooltips.
- **Session timestamps** — local text logs of level starts, maps and encountered monsters.

By default, monsters are revealed **only after an encounter**. Undetected monsters remain placeholders, and receiving multiplayer data does not reveal their identities. The HUD hides while the map or quota counter is shown.

The eye bar fills in blue while a monster notices you and glows red while it sees you or still tracks you during a chase. To hide it locally, set `ShowDetectionBar = false` in `[Detection]`.

### Customization

Press **F5** in the main menu, lobby, pause menu or during a run. Pick a preset, save layouts to three slots, change the style and position, or choose individual HUD elements. Edits save automatically. Rebind **F5** under **Controls → OpenMenuKey**. The game keeps running while you edit.

**F5** reopens the last settings tab you used on this level. After a new level loads, the editor opens on **Presets**.

The preview uses sample data even if the HUD is turned off. Choose **Full screen** to check size, placement and effects. Hold **−** or **+** to repeat, or select a number to reset it. **Esc** returns to the editor or the previous page. **F5** closes the editor.

Scroll over a tile or use **−** and **+** above the preview to zoom from 1× to 4×. Drag with the left mouse button to pan. Click the multiplier to reset. Zoom applies only to the small preview and resets when you close the editor.

Settings are grouped by purpose in `BepInEx/config/OverlayHUD.cfg`: detection, general HUD options, layout, information, monsters, effects and individual upgrades.

Native HUD appearance settings can be changed live through **BepInEx Configuration Manager**, if available. Manual file edits require a config reload or game restart.

- **Presets** — in **Presets → Preset**, `Fair` shows only the level, timer, losses, upgrades and monster icons with group counts. `Legacy` uses the `Classic` style with original monster icons and game UI effects turned off. `Only Level` shows just the level and timer at 115% scale. Click **Save Changes** in REPOConfig and reopen the menu to see the updated values. `HideInPauseMenu` stays independent.
- `Original` restores your layout from before the first switch or slot save. Manual layout edits select `Custom`. Use `SaveToSlot` to overwrite `Custom1`–`Custom3` and `Preset` to load a slot.
- New monster artwork is enabled by default. Set `LegacyIcons = true` in **Appearance** to restore the original icons (`false` by default).
- Press **F11** to hide or show the HUD. In REPOConfig, open **Controls → ToggleOverlayKey** and enter a key or combination such as `F10 + LeftShift`. Enter `None` to disable.
- Enable `[Detection] AlwaysShowMonsters` to reveal the roster immediately. On upgrade, the old encounter setting is automatically inverted to preserve your choice.
- Choose `Language = en` or `ru` in **Appearance**; the default follows the system UI language (Russian or English).
- Show or hide individual HUD elements without stopping game-state tracking.
- In Classic style, for hover tooltips, enable `[Effects] ShowTooltips` and disable `UseGameUIEffects` in **Appearance**. Tooltips work when the game cursor is unlocked; the HUD does not unlock or capture it.
- Timestamps are saved to `BepInEx/plugins/OverlayHUD/timestamps/` when `SaveTimestamps = true` (off by default).

### Multiplayer and limitations

- Accurate client-side respawn timers and health synchronization require compatible, current OverlayHUD versions on the host and clients. Health synchronization is experimental.
- Damage numbers show a monster's health loss from all sources, not an individual player's damage score.
- Game UI effects are experimental and may reduce text sharpness. In either style, disable `UseGameUIEffects` for independent, sharper rendering.
- Monsters without a dedicated icon use a placeholder. Unsupported font characters appear as `?`.
- From 26.12.0 onward the Unity HUD is the only supported edition. Replace the previous plugin when upgrading from Full.

### Credits

Team monster detection was inspired by the fork by NeverFun21, [OverlayHUD Multiplayer Fix](https://github.com/NeverFun21/OverlayHUD-Multiplayer-Fix).

### Feedback

For bug reports, include `BepInEx/LogOutput.log`, your config and a short description of the issue. Optional detailed logging is available under **Diagnostics**.

[Report an issue](https://github.com/Dunweir/OverlayHUD-repo/issues) · [Source code and detailed documentation](https://github.com/Dunweir/OverlayHUD-repo)

---

## Русский

Следите за забегом, не выходя из игры. OverlayHUD показывает встреченных монстров, улучшения игрока и статистику ценностей прямо внутри R.E.P.O. Расположение, состав HUD и визуальные эффекты можно настроить под себя.

Это **Native-версия**: HUD рисуется средствами Unity, а шрифты и иконки встроены в плагин. Отдельное приложение или окно не требуется.

### Возможности

- **Информация о монстрах** — полоски здоровья, требуемая сила захвата, количество в группе, таймеры и круговые индикаторы респавна.
- **Состояние забега** — текущий уровень, время прохождения, оставшаяся стоимость ценностей и потери.
- **Боксы с косметикой** — в разделе `[Information]` включите `ShowCosmeticBoxes` и выберите `CosmeticBoxLayout`. По умолчанию `UnderTimer` показывает остаток и общее число под таймером. Если таймер скрыт, счётчик занимает его место. `ByRarity` выводит счётчики рядом со стоимостью карты и потерями в два ряда. Выравнивание задаёт `Alignment`. В обоих стилях размер счётчиков регулируется отдельно от апгрейдов через `[Layout] CosmeticBoxSize` (20–64, по умолчанию 38). Сданные и уничтоженные боксы вычитаются из остатка. При нуле счётчик скрывается.
- **Улучшения игрока** — у каждой иконки свой переключатель видимости. В разделе `[Upgrades]` выберите сортировку `SortBy` по количеству (`Count`, по умолчанию) или цвету иконок (`Color`). Порядок `SortOrder` действует и на группы цветов, и на количество внутри группы. `Descending` — по убыванию (по умолчанию), `Ascending` — по возрастанию.
- **Визуальные подсказки** — волны близости, всплывающие числа урона, анимации и уведомления об уничтоженных предметах с именем последнего державшего их игрока. Уведомления включены по умолчанию и работают у гостей, даже если у хоста нет OverlayHUD. Каждая поломка появляется отдельной строкой на шесть секунд.
- **Гибкое расположение** — горизонтальный HUD или сетка, выравнивание, смещения, масштаб, размеры иконок, ряды и колонки.
- **Русский и английский языки** — локализованный интерфейс и официальные игровые названия в подсказках.
- **Таймкоды сессии** — локальные текстовые записи начала уровней, карт и встреченных монстров.

По умолчанию монстры раскрываются **только после встречи**. Необнаруженные виды остаются заглушками, а получение данных в мультиплеере не раскрывает их названия. HUD скрывается при просмотре карты и показе счётчика квоты.

Полоска с глазом заполняется голубым, пока монстр замечает вас, и светится красным, пока он видит вас или продолжает отслеживать в погоне. Чтобы скрыть её у себя, установите `ShowDetectionBar = false` в секции `[Detection]`.

### Настройка

Нажмите **F5** в главном меню, лобби, на паузе или во время забега. В редакторе можно выбрать пресет, записать раскладку в один из трёх слотов, изменить стиль, положение и состав HUD. Правки сохраняются автоматически. Переназначить **F5** можно в **Controls → OpenMenuKey**. Игра продолжается, пока открыт редактор.

В пределах одного уровня **F5** возвращает на последнюю открытую вкладку. После загрузки нового уровня редактор снова открывается на вкладке **Пресеты**.

Пример с вымышленными данными доступен даже при выключенном HUD. Нажмите **Во весь экран**, чтобы проверить размер, положение и эффекты. Удерживайте **−** или **+** для повтора или нажмите на число для сброса. **Esc** вернёт к настройкам или на предыдущую страницу. **F5** закроет редактор.

Колёсико над карточкой и кнопки **−** и **+** над примером меняют приближение от 1× до 4×. Перетаскивайте изображение левой кнопкой мыши. Нажмите на число между кнопками, чтобы вернуться к 1×. Приближение действует только в маленьком окне и сбрасывается при закрытии редактора.

Параметры находятся в `BepInEx/config/OverlayHUD.cfg` и сгруппированы по назначению: обнаружение, общие настройки HUD, расположение, информация, монстры, эффекты и отдельные улучшения.

Внешний вид Native HUD можно менять на лету через **BepInEx Configuration Manager**, если он доступен. После ручного редактирования файла требуется перезагрузить конфиг или игру.

- **Пресеты** — в **Presets → Preset** выберите `Fair`, чтобы видеть только уровень, таймер, потери, апгрейды и иконки монстров со счётчиками групп. `Legacy` включает стиль `Classic` с прежними иконками монстров и отключёнными эффектами игрового интерфейса. `Only Level` оставляет уровень и таймер в масштабе 115%. Нажмите **Save Changes** в REPOConfig и откройте меню заново, чтобы увидеть изменённые значения. `HideInPauseMenu` остаётся независимым.
- `Original` возвращает раскладку до первого переключения или сохранения в слот. При ручных правках раскладки включается `Custom`. Для записи в один из слотов `Custom1`–`Custom3` используйте `SaveToSlot`, для загрузки — `Preset`.
- В новом конфиге выбран стиль `Game` и включено скрытие HUD в меню паузы. Обе настройки находятся в **Appearance**.
- Новые иконки монстров включены по умолчанию. Установите `LegacyIcons = true` в **Appearance**, чтобы вернуть прежние (`false` по умолчанию).
- **F11** скрывает и показывает HUD. В REPOConfig откройте **Controls → ToggleOverlayKey** и введите клавишу или сочетание, например `F10 + LeftShift`. Значение `None` отключает переключение.
- Включите `[Detection] AlwaysShowMonsters`, чтобы сразу раскрывать состав уровня. При обновлении значение прежней настройки встреч автоматически инвертируется.
- Язык выбирается параметром `Language = ru` или `en` в **Appearance**; начальное значение зависит от языка системы.
- Отдельные элементы HUD можно скрывать, не останавливая отслеживание состояния игры.
- Для подсказок при наведении выберите стиль `Classic`, включите `[Effects] ShowTooltips` и отключите `UseGameUIEffects` в **Appearance**. Подсказки работают при разблокированном игровом курсоре; сам HUD не разблокирует и не перехватывает его.
- Таймкоды сохраняются в `BepInEx/plugins/OverlayHUD/timestamps/`; запись включается параметром `SaveTimestamps = true` и по умолчанию выключена.

### Мультиплеер и ограничения

- Для точных таймеров респавна у клиента и синхронизации ХП нужны совместимые актуальные версии OverlayHUD у хоста и клиентов. Синхронизация ХП экспериментальная.
- Числа урона показывают потерю здоровья монстра от всех источников, а не личный урон игрока.
- Эффекты игрового интерфейса экспериментальные и могут снижать чёткость текста. В обоих стилях можно отключить `UseGameUIEffects` для независимого, более чёткого вывода.
- Монстры без собственной иконки отображаются с заглушкой. Неподдерживаемые шрифтом символы заменяются на `?`.
- С 26.12.0 поддерживается только HUD внутри игры. При обновлении с Full замените старую копию плагина.

### Благодарности

Спасибо NeverFun21 за идею командного обнаружения монстров в форке [OverlayHUD Multiplayer Fix](https://github.com/NeverFun21/OverlayHUD-Multiplayer-Fix).

### Обратная связь

К сообщению об ошибке приложите `BepInEx/LogOutput.log`, конфиг и краткое описание проблемы. Подробные логи можно включить в секции **Diagnostics**.

[Сообщить об ошибке](https://github.com/Dunweir/OverlayHUD-repo/issues) · [Исходники и подробная документация](https://github.com/Dunweir/OverlayHUD-repo)

---

**Author / Автор: EgorSalad**

Unofficial fan project; not affiliated with semiwork, the publisher of R.E.P.O. or Thunderstore.

Неофициальный фанатский проект; не связан с semiwork, издателем R.E.P.O. или Thunderstore.

Code / Код: **MIT**. Fonts and game artwork retain their respective licenses and rights; see `LICENSE` and `THIRD_PARTY_NOTICES.md`.

Шрифты и игровые изображения сохраняют собственные лицензии и права; см. `LICENSE` и `THIRD_PARTY_NOTICES.md`.
