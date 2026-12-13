# OverlayHUD 26.12.4

**Monster and loot tracker for R.E.P.O. / Трекер монстров и ценностей для R.E.P.O.**

[English](#english) · [Русский](#русский)

**F5** opens the in-game editor. **F11** shows or hides the HUD.

**F5** открывает настройки в игре. **F11** показывает или скрывает HUD.

## Gameplay / Во время забега

### Monster detection / Обнаружение игрока

Track encountered monsters, group size and whether they have spotted you.

HUD показывает встреченных монстров, количество в группе и то, заметили ли они вас.

![Group size and detection indicator / Размер группы и индикатор обнаружения](https://raw.githubusercontent.com/Dunweir/OverlayHUD-repo/master/docs/images/26.12.0/banger-encounter.webp)

### Damage and respawn / Урон и респавн

Track monster health, damage taken and time until respawn.

Следите за здоровьем монстров, полученным уроном и временем до возрождения.

![Monster health and respawn timer / Здоровье монстра и таймер респавна](https://raw.githubusercontent.com/Dunweir/OverlayHUD-repo/master/docs/images/26.12.0/monster-respawn.webp)

### Lost valuables / Потери

Track total losses and see who last held each broken item.

HUD суммирует потери и сообщает, кто последним держал разбитый предмет.

![Losses and broken item alerts / Потери и уведомления о поломках](https://raw.githubusercontent.com/Dunweir/OverlayHUD-repo/master/docs/images/26.12.0/valuable-destroyed.webp)

### Game UI effects / Эффекты интерфейса

**On · Включено** — game glow and colour fringing / свечение и цветные контуры

![Game UI effects on / Игровые эффекты включены](https://raw.githubusercontent.com/Dunweir/OverlayHUD-repo/master/docs/images/26.12.0/ui-effects-on.png)

**Off · Выключено** — sharper text and icons / чёткие цифры и иконки

![Game UI effects off / Игровые эффекты выключены](https://raw.githubusercontent.com/Dunweir/OverlayHUD-repo/master/docs/images/26.12.0/ui-effects-off.png)

## In-game settings / Настройки в игре

### Live preview / Предпросмотр

Zoom in up to 4×, pan or open the preview in full screen.

Приближайте пример до 4×, перемещайте его мышью или разверните во весь экран.

![Opening the editor and adjusting monster cards / Редактор и настройка карточек монстров](https://raw.githubusercontent.com/Dunweir/OverlayHUD-repo/master/docs/images/26.12.4/editor-preview.webp)

### Presets / Пресеты

Compare built-in presets and save up to three layouts of your own.

Сравните готовые пресеты и сохраните до трёх собственных раскладок.

![Switching HUD presets / Переключение пресетов HUD](https://raw.githubusercontent.com/Dunweir/OverlayHUD-repo/master/docs/images/26.12.4/editor-presets.webp)

### Counters and upgrades / Счётчики и улучшения

Choose which stats and upgrades to show. Group cosmetic boxes by rarity or show a single counter.

Выберите нужные показатели и улучшения. Боксы с косметикой можно сгруппировать по редкости или показывать одним счётчиком.

![Customizing counters and upgrades / Выбор счётчиков и улучшений](https://raw.githubusercontent.com/Dunweir/OverlayHUD-repo/master/docs/images/26.12.4/editor-widgets.webp)

## English

OverlayHUD runs inside R.E.P.O. with its own fonts and icons. The editor works without REPOConfig. If you are upgrading from Full, replace the previous plugin with this Native version.

### Customize your HUD

- Press **F5** in the main menu, lobby, pause menu or during a run. Changes save automatically. **The game keeps running while you edit.**
- **F5** closes the editor. It remembers your last tab until the next level, then opens on **Presets**.
- The preview uses sample data and works while the HUD is hidden. Scroll or use **−** and **+** to zoom. Drag to pan and click the multiplier to reset. Preview zoom leaves the HUD scale unchanged.
- Choose **Full screen** to check placement and size. **Esc** returns to the editor or the previous menu.
- Choose **Default**, **Fair**, **Legacy** or **Only Level** on the **Presets** tab. **Original** restores your starting layout and **Custom** recalls your latest edits. Save up to three more layouts in **Custom1**–**Custom3**.

### Hotkeys

Edit `[Controls]` in `BepInEx/config/OverlayHUD.cfg` or open **OverlayHUD → Controls** in REPOConfig.

- `OpenMenuKey = F5` opens and closes the editor.
- `ToggleOverlayKey = F11` shows or hides the HUD while tracking continues.

Use a key such as `F8`, a combination like `F8 + LeftShift` or `None` to disable a shortcut. If both bindings match, HUD visibility takes priority. In REPOConfig, click **Save Changes**. After editing the file directly, reload the config or restart the game.

### What you can track

- **Monsters** — health, detection, required grab strength, group size and respawn timers. By default, portraits appear after an encounter. Enable `AlwaysShowMonsters` in **Detection** to reveal the roster at level start.
- **Run stats** — level, timer, remaining value, losses and broken item alerts.
- **Cosmetic boxes** — remaining and total boxes, or counts by rarity. Extracted and destroyed boxes leave the count.
- **Upgrades** — show individual upgrades and sort them by count or icon colour in either direction.
- **Session logs** — enable `SaveTimestamps` to save level starts, maps and encounters in `BepInEx/plugins/OverlayHUD/timestamps/`.

### Display options

Switch between **Game** and **Classic**, choose English or Russian and adjust HUD position, scale and icon sizes. **Appearance** controls game UI effects, legacy icons and visibility in the pause menu. For hover tooltips, use **Classic**, enable `ShowTooltips` and turn off `UseGameUIEffects`. Tooltips require an unlocked cursor.

### Multiplayer and limitations

- The host and client both need compatible versions of OverlayHUD for accurate respawn timers and experimental HP sync. Damage numbers include damage from all sources.
- Receiving multiplayer updates does not reveal unseen monsters. The HUD hides while the map or quota counter is open.
- Monsters without artwork use a placeholder. Unsupported characters appear as `?`.

[Full documentation and config reference](https://github.com/Dunweir/OverlayHUD-repo) · [Report an issue](https://github.com/Dunweir/OverlayHUD-repo/issues)

For bug reports, include `BepInEx/LogOutput.log`, your config and a short description of the issue. Enable **Diagnostics** for detailed logs.

---

## Русский

OverlayHUD работает внутри R.E.P.O. Шрифты и иконки встроены в плагин. Для редактора REPOConfig не нужен. Если вы переходите с Full, замените прежнюю копию плагина на Native.

### Настройка HUD

- Нажмите **F5** в главном меню, лобби, на паузе или во время забега. Изменения сохраняются автоматически. **Игра продолжается, пока открыт редактор.**
- Повторное нажатие **F5** закрывает редактор. Он запоминает последнюю вкладку до загрузки нового уровня, затем открывает **Пресеты**.
- Пример использует вымышленные данные и доступен даже при скрытом HUD. Приближайте его колёсиком или кнопками **−** и **+**, перемещайте мышью. Нажмите на множитель для сброса. Масштаб игрового HUD при этом сохраняется.
- Нажмите **Во весь экран**, чтобы проверить положение и размер HUD. **Esc** возвращает к настройкам или в предыдущее меню.
- На вкладке **Пресеты** выберите **Default**, **Fair**, **Legacy** или **Only Level**. **Original** возвращает исходную раскладку, **Custom** — последние ручные правки. Слоты **Custom1**–**Custom3** сохраняют ещё три раскладки.

### Горячие клавиши

Измените раздел `[Controls]` в `BepInEx/config/OverlayHUD.cfg` или откройте **OverlayHUD → Controls** в REPOConfig.

- `OpenMenuKey = F5` открывает и закрывает настройки.
- `ToggleOverlayKey = F11` показывает или скрывает HUD. Отслеживание забега продолжается.

Укажите клавишу, например `F8`, сочетание вроде `F8 + LeftShift` или `None` для отключения. Если сочетания совпадут, приоритет получит переключение видимости HUD. В REPOConfig нажмите **Save Changes**. После ручной правки файла перезагрузите конфиг или перезапустите игру.

### Что можно отслеживать

- **Монстры** — здоровье, обнаружение, требуемая сила захвата, размер группы и таймеры респавна. По умолчанию портреты открываются при встрече. Включите `AlwaysShowMonsters` в разделе **Detection**, чтобы видеть состав уровня с самого начала.
- **Статистика забега** — уровень, таймер, оставшаяся стоимость ценностей, потери и уведомления о поломках.
- **Боксы с косметикой** — остаток и общее количество или счётчики по редкости. Сданные и уничтоженные боксы вычитаются из остатка.
- **Улучшения** — видимость отдельных иконок и сортировка по количеству или цвету в любом порядке.
- **Таймкоды** — включите `SaveTimestamps`, чтобы сохранять время начала уровней, карты и встречи в `BepInEx/plugins/OverlayHUD/timestamps/`.

### Внешний вид

Выберите стиль **Game** или **Classic**, русский или английский язык, положение HUD, масштаб и размеры иконок. В разделе **Appearance** можно настроить игровые эффекты, вернуть старые иконки или скрывать HUD в меню паузы. Для всплывающих подсказок выберите **Classic**, включите `ShowTooltips` и выключите `UseGameUIEffects`. Подсказки работают при разблокированном курсоре.

### Мультиплеер и ограничения

- Для точных таймеров респавна и экспериментальной синхронизации ХП нужны совместимые версии OverlayHUD у хоста и клиента. Числа урона учитывают все источники.
- Сетевые обновления не раскрывают невстреченных монстров. При просмотре карты или счётчика квоты HUD скрывается.
- Если у монстра нет портрета, отображается заглушка. Неподдерживаемые символы заменяются на `?`.

[Документация и параметры конфига](https://github.com/Dunweir/OverlayHUD-repo) · [Сообщить об ошибке](https://github.com/Dunweir/OverlayHUD-repo/issues)

Для отчёта об ошибке приложите `BepInEx/LogOutput.log`, конфиг и краткое описание проблемы. Подробный журнал включается в разделе **Diagnostics**.

---

## Credits / Благодарности

**Author / Автор — EgorSalad**

Team monster detection was inspired by [OverlayHUD Multiplayer Fix](https://github.com/NeverFun21/OverlayHUD-Multiplayer-Fix) by NeverFun21.

Спасибо NeverFun21 за идею командного обнаружения монстров в OverlayHUD Multiplayer Fix.

AI tools including Claude and GPT were used to create OverlayHUD.

При создании OverlayHUD использовались ИИ-инструменты Claude и GPT.

Unofficial fan project independent of semiwork, the publisher of R.E.P.O. and Thunderstore.

Неофициальный фанатский проект. Он не связан с semiwork, издателем R.E.P.O. или Thunderstore.

Code / Код — **MIT**. Fonts and game artwork retain their respective licenses and rights. See `LICENSE` and `THIRD_PARTY_NOTICES.md`.

Шрифты и игровые изображения сохраняют собственные лицензии и права. См. `LICENSE` и `THIRD_PARTY_NOTICES.md`.
