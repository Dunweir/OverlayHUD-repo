using System;
using System.Globalization;
using BepInEx.Configuration;
using TMPro;
using UnityEngine;

namespace OverlayHUD
{
    public sealed partial class Plugin
    {
        private sealed partial class HudMenu
        {
            private RectTransform Tab(string ru, string en, string hintRu, string hintEn)
            {
                int index = tabCount++;
                var group = NativeMenuUI.Group(editor, en, 0, 0, 720, 405);
                Button(editor, 20 + 97 * index, 326, 94, 29, 20, () => T(ru, en),
                    () => { mod.hudMenuTab = index; confirming = null; }, () => mod.hudMenuTab == index);
                Label(group, 34, 56, 288, 46, 17, () => T(hintRu, hintEn), TextAlignmentOptions.Midline, dim: true);
                bindings.Add(() => group.gameObject.SetActive(mod.hudMenuTab == index));
                return NativeMenuUI.Group(group, "Options", 358, 60, 326, 249);
            }

            private static int Row(int index) => 224 - 28 * index;

            private void Toggle(Transform parent, int row, ConfigEntry<bool> entry, string ru, string en,
                Func<string> value = null)
            {
                Label(parent, 2, Row(row), 193, 25, 19, () => T(ru, en));
                Button(parent, 199, Row(row), 127, 25, 19,
                    value ?? (() => entry.Value ? T("Вкл", "On") : T("Выкл", "Off")),
                    () => entry.Value = !entry.Value, () => value != null || entry.Value);
            }

            private void Choice(Transform parent, int row, ConfigEntry<string> entry, string ru, string en,
                Func<string> value = null)
            {
                var choices = ((AcceptableValueList<string>)entry.Description.AcceptableValues).AcceptableValues;
                Label(parent, 2, Row(row), 193, 25, 19, () => T(ru, en));
                Button(parent, 199, Row(row), 127, 25, 19, value ?? (() => entry.Value),
                    () => entry.Value = choices[(Array.IndexOf(choices, entry.Value) + 1) % choices.Length], () => true);
            }

            private void Number(Transform parent, int row, Func<ConfigEntryBase> setting, string ru, string en,
                float step = 1, bool percent = false)
            {
                void Adjust(int direction)
                {
                    var entry = setting();
                    if (entry is ConfigEntry<int> integer) integer.Value += direction;
                    else
                    {
                        var number = (ConfigEntry<float>)entry;
                        float delta = step * direction;
                        if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) delta *= 10;
                        // ConfigEntry applies the same AcceptableValueRange as REPOConfig.
                        number.Value = (float)Math.Round(number.Value + delta, 3);
                    }
                }

                string Caption()
                {
                    float value = Convert.ToSingle(setting().BoxedValue, CultureInfo.InvariantCulture);
                    return percent ? (value * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%"
                        : value.ToString("0.##", CultureInfo.InvariantCulture);
                }

                int y = Row(row);
                Label(parent, 2, y, 193, 25, 19, () => T(ru, en));
                Button(parent, 199, y, 30, 25, 22, () => "-", () => Adjust(-1), repeat: true);
                Button(parent, 232, y, 61, 25, 19, Caption, () => setting().BoxedValue = setting().DefaultValue, () => true);
                Button(parent, 296, y, 30, 25, 22, () => "+", () => Adjust(1), repeat: true);
            }

            private void BuildSettings()
            {
                BuildPresets();
                var style = Tab("Внешний вид", "Appearance",
                    "Удерживай + или - для быстрого изменения.\nНажми на число для сброса.",
                    "Hold + or - to adjust faster.\nSelect a number to reset it.");
                Choice(style, 0, mod.nativeLanguage, "Язык", "Language",
                    () => T("Русский", "English"));
                Choice(style, 1, mod.nativeStyle, "Стиль", "Style");
                Toggle(style, 2, mod.nativeGameUIEffects, "Эффекты игры", "Game UI effects");
                Toggle(style, 3, mod.legacyIcons, "Старые иконки", "Legacy icons");
                Toggle(style, 4, mod.hideInPauseMenu, "Скрывать на паузе", "Hide in pause menu");
                Number(style, 5, () => mod.nativeMonsterSize, "Размер монстров", "Monster size");
                Number(style, 6, () => mod.nativeUpgradeSize, "Размер улучшений", "Upgrade size");
                Number(style, 7, () => mod.nativeCosmeticBoxSize, "Боксы по редкости", "Box size by rarity");

                var layout = Tab("Раскладка", "Layout",
                    "Shift ускоряет сдвиг и масштабирование.\nНажми на число для сброса.",
                    "Hold Shift for larger position and scale steps.\nSelect a number to reset it.");
                Choice(layout, 0, mod.nativeAlignment, "Выравнивание", "Alignment", () =>
                    mod.nativeAlignment.Value == "Left" ? T("Слева", "Left") :
                    mod.nativeAlignment.Value == "Right" ? T("Справа", "Right") : T("По центру", "Center"));
                Toggle(layout, 1, mod.nativeAnchorToBottom, "Край экрана", "Screen edge",
                    () => mod.nativeAnchorToBottom.Value ? T("Снизу", "Bottom") : T("Сверху", "Top"));
                Number(layout, 2, () => mod.nativeOffsetX, "Сдвиг по X", "Horizontal offset", 5);
                Number(layout, 3, () => mod.nativeOffsetY, "Отступ по Y", "Vertical offset", 5);
                Number(layout, 4, () => mod.nativeScale, "Масштаб HUD", "HUD scale", .05f, percent: true);
                Toggle(layout, 5, mod.nativeHorizontal, "Компоновка", "Arrangement",
                    () => mod.nativeHorizontal.Value ? T("Лента", "Strip") : T("Сетка", "Grid"));
                Number(layout, 6, () => mod.nativeHorizontal.Value ? mod.nativeStripColumns : mod.nativeColumns,
                    "Монстров в ряду", "Monsters per row");
                Number(layout, 7, () => mod.nativeUpgradeRows, "Рядов улучшений", "Upgrade rows");

                var info = Tab("Информация", "Information",
                    "Суммы и боксы скрыты при нуле.\nПример использует вымышленные данные.",
                    "Zero amounts and empty counters stay hidden.\nThe preview uses sample data.");
                Toggle(info, 0, mod.nativeLevel, "Уровень", "Level");
                Toggle(info, 1, mod.nativeTimer, "Таймер", "Timer");
                Toggle(info, 2, mod.nativeMapValue, "Стоимость карты", "Map value");
                Toggle(info, 3, mod.nativeLostValue, "Потери", "Losses");
                Toggle(info, 4, mod.nativeWrapValueLabels, "Перенос сумм", "Wrap value labels");
                Toggle(info, 5, mod.nativeCosmeticBoxes, "Боксы с косметикой", "Cosmetic boxes");
                Choice(info, 6, mod.nativeCosmeticBoxLayout, "Счётчик боксов", "Box counter",
                    () => mod.nativeCosmeticBoxLayout.Value == "UnderTimer"
                        ? T("Под таймером", "Under timer") : T("По редкости", "By rarity"));

                var monsters = Tab("Монстры", "Monsters",
                    "Фильтр неизвестных работает только\nв режиме «Только живые».",
                    "Filtering unseen monsters requires\nAlive only to be enabled.");
                Toggle(monsters, 0, mod.nativeMonsters, "Карточки монстров", "Monster tiles");
                Toggle(monsters, 1, mod.nativeHealth, "Здоровье", "Health");
                Toggle(monsters, 2, mod.showDetectionBar, "Обнаружение", "Detection bar");
                Toggle(monsters, 3, mod.nativeStrength, "Нужная сила", "Required strength");
                Toggle(monsters, 4, mod.nativeMonsterCounts, "Размер группы", "Group counts");
                Toggle(monsters, 5, mod.nativeRespawn, "Таймер респавна", "Respawn timer");
                Toggle(monsters, 6, mod.nativeRespawnIndicator, "Круг респавна", "Respawn circle");
                Toggle(monsters, 7, mod.nativeOnlyAliveMonsters, "Только живые", "Alive only");
                Toggle(monsters, 8, mod.nativeFilterUndetectedMonsters, "Фильтр неизвестных", "Filter unseen monsters");

                var effects = Tab("Эффекты", "Effects",
                    "Подсказки работают в Classic без эффектов\nигры, когда курсор свободен.",
                    "Tooltips require Classic, game UI effects off\nand the cursor unlocked.");
                Toggle(effects, 0, mod.nativeAnimations, "Анимации", "Animations");
                Toggle(effects, 1, mod.nativeProximityWaves, "Волны близости", "Proximity waves");
                Toggle(effects, 2, mod.nativeDamageNumbers, "Числа урона", "Damage numbers");
                Toggle(effects, 3, mod.nativeDamageFlash, "Вспышка при уроне", "Damage flash");
                Toggle(effects, 4, mod.nativeDestroyedItemAlerts, "Поломки предметов", "Broken item alerts");
                Toggle(effects, 5, mod.nativeTooltips, "Подсказки", "Tooltips");

                var upgrades = Tab("Улучшения", "Upgrades",
                    "Выбери улучшения для показа на HUD.\nВ забеге видны только полученные.",
                    "Select the upgrades to show on the HUD.\nOnly owned upgrades appear during a run.");
                Toggle(upgrades, 0, mod.nativeUpgrades, "Показывать улучшения", "Show upgrades");
                Choice(upgrades, 1, mod.nativeUpgradeSortBy, "Сортировка", "Sort by", () =>
                    mod.nativeUpgradeSortBy.Value == "Count" ? T("Количество", "Count") : T("Цвет", "Color"));
                Choice(upgrades, 2, mod.nativeUpgradeSortOrder, "Порядок", "Order", () =>
                    mod.nativeUpgradeSortOrder.Value == "Ascending" ? T("По возрастанию", "Ascending") : T("По убыванию", "Descending"));
                for (int i = 0; i < mod.nativeUpgradeVisibility.Count; i++)
                {
                    var (entry, en, ru) = mod.nativeUpgradeVisibility[i];
                    Button(upgrades, i % 2 * 165, Row(3 + i / 2), 161, 25, 17,
                        () => (entry.Value ? "+  " : "-  ") + T(ru, en),
                        () => entry.Value = !entry.Value, () => entry.Value);
                }
            }

            private void BuildPresets()
            {
                var group = Tab("Пресеты", "Presets",
                    "Original вернёт исходную раскладку.\nCustom вернёт последние ручные правки.",
                    "Original restores your starting layout.\nCustom recalls your latest manual edits.");
                string[] presets = { "Default", "Fair", "Legacy", "Only Level", "Original", "Custom" };
                for (int i = 0; i < presets.Length; i++)
                {
                    string name = presets[i];
                    Button(group, i % 2 * 165, 214 - i / 2 * 34, 161, 30, 22, () => name,
                        () => SelectPreset(name), () => mod.nativePreset.Value == name,
                        () => name != "Custom" && name != "Original" || mod.nativePresets.HasSlot(name));
                }
                Label(group, 2, 102, 322, 31, 21, () => T("Мои раскладки", "Saved layouts"));
                for (int i = 0; i < 3; i++)
                {
                    string slot = "Custom" + (i + 1);
                    int y = 68 - i * 33;
                    Label(group, 2, y, 92, 28, 19, () => slot);
                    Button(group, 98, y, 109, 28, 19, () => confirming == slot ? T("Заменить?", "Overwrite?") :
                        mod.nativePresets.HasSlot(slot) ? T("Загрузить", "Load") : T("Пусто", "Empty"), () =>
                    {
                        if (confirming == slot) SaveSlot(slot);
                        else SelectPreset(slot);
                    }, () => confirming == slot || mod.nativePreset.Value == slot, () => mod.nativePresets.HasSlot(slot));
                    Button(group, 212, y, 114, 28, 19, () => confirming == slot ? T("Отмена", "Cancel") : T("Сохранить", "Save"), () =>
                    {
                        if (!mod.nativePresets.HasSlot(slot)) SaveSlot(slot);
                        else confirming = confirming == slot ? null : slot;
                    });
                }
            }

            private void SelectPreset(string name)
            {
                confirming = null;
                mod.nativePreset.Value = name;
            }

            private void SaveSlot(string slot)
            {
                confirming = null;
                mod.nativeSaveToSlot.Value = slot;
            }
        }
    }
}
