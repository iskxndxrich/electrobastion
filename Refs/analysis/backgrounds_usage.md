# Где реально используются settings_background.png и end_game_background.png

Проверено 18.12.2026 по файлам проекта и в Play mode Unity 6000.4.7f1.
Код, сцена и метаданные не менялись — только зафиксированы факты.

## Коротко

| Ассет | GUID | Где числится | Виден ли игроку сейчас |
|---|---|---|---|
| `Assets/Electrobastion/UI/Images/settings_background.png` | `09579ec90d9414b4db69939c31509be0` | сцена → `Settings Screen/Background` (RawImage) → поле `settingsBackgroundImage` контроллера | **Нет.** `ApplySettingsBackdrop` прячет этот объект и вместо него ставит размытый фон меню или снимок игрового экрана |
| `Assets/Electrobastion/UI/Images/end_game_background.png` | `425fec5d94eed3743af8ba7fdccc03cf` | только `Assets/Electrobastion/UI/ElectrobastionUI.uss:60` (`#endGameBackgroundArt`) → `ElectrobastionUI.uxml:138` | **Нет.** UXML нигде не подключён; у UGUI-экрана `End Game Screen/Background` — RawImage без текстуры |

## 1. settings_background.png

Ссылки:
- `Assets/Electrobastion/Scenes/ElectrobastionCanvasUI.unity:1843` — `m_Texture: {fileID: 2800000, guid: 09579ec90d9414b4db69939c31509be0, type: 3}` у RawImage `Background` внутри `Settings Screen`.
- Поля контроллера в сцене (там же, ~2631–2655): `settingsScreen: {fileID: 1712116800}`, `settingsBackgroundImage: {fileID: 509342302}`, `gameBackgroundImage: {fileID: 0}` (пусто).
- `Assets/Electrobastion/Scripts/ElectrobastionCanvasUIController.cs`:
  - строка 47 — `public RawImage settingsBackgroundImage;`
  - `ShowSettings(ScreenState)` (~3078) вызывает `SetOverlay(..., settingsScreen)`, затем `ApplySettingsBackdrop(returnScreen)`.
  - `ApplySettingsBackdrop` (3343):
    - открытие из главного меню → `ApplyBlurredBackdrop(mainMenuBackgroundImage)` + `SetGameObjectActive(settingsBackgroundImage.gameObject, false)`;
    - открытие из паузы → `gameBackgroundImage != null` ложно (в сцене `fileID: 0`), поэтому `else` → `ApplyCapturedGameBackdrop()`: фон прячется, затем в него подставляется захваченный снимок игрового экрана (`overrideTexture = capturedTexture`), а если снимок не получился — фон остаётся выключенным;
    - шейдер размытия: `Shader.Find("Hidden/Electrobastion/UIBackgroundBlur")`.

Наблюдение в Play mode (18.12.2026): главное меню → вызов `ToggleMainMenuSettings` у живого `ElectrobastionCanvasUIController` → `_currentScreen: MainMenu → Settings`; после этого
`settingsBackgroundImage.gameObject.activeInHierarchy == false`,
`mainMenuBackgroundImage.material.shader.name == "Hidden/Electrobastion/UIBackgroundBlur"`,
`mainMenuBackgroundImage.color == RGBA(0.55, 0.55, 0.62, 1)` (затемнение под размытие).
Снимок Game view: `D:\_УЧЕБА\7сем\МОИИП\Курсовая\assets\visual\play_settings_probe_2026-12-18.png` —
видны логотип и пункты главного меню поверх размытого фона меню, в центре — слайдеры
«Разрешение 1920 x 1080», «Громкость музыки», «Громкость эффектов». Новый неоновый арт
коридора в этом состоянии не отображается.

При этом сам ассет импортирован и привязан: `settingsBackgroundImage.texture` —
`settings_background 2048×1024` (новый файл), GUID в сцене и `.meta` совпадает.

## 2. end_game_background.png

Ссылки:
- `Assets/Electrobastion/UI/ElectrobastionUI.uss:59-61`:
  `#endGameBackgroundArt { background-image: url("Images/end_game_background.png"); }`
- `Assets/Electrobastion/UI/ElectrobastionUI.uxml:138`: `<ui:VisualElement name="endGameBackgroundArt" ... />`
- GUID UXML (`133a30d7e22a2b7449367377c56c1de4`) не встречается ни в сцене, ни в префабах, ни в `*.asset`, ни в `*.cs`, ни в `*.mat`; в скриптах нет упоминаний `ElectrobastionUI.uxml` / `ElectrobastionUI.uss` / `UIDocument`. То есть UI Toolkit-разметка сейчас не подключена к игре.
- UGUI-экран поражения: `ElectrobastionCanvasUIController.ShowEndGame()` (~3102) → `SetScreen(endGameScreen)`. В сцене `End Game Screen` → дети `Background` и `Panel` (`Title`, `Stats`, `Restart Button`, `End Main Menu Button`).
  `End Game Screen/Background` — `RawImage` с `texture == null` и цветом `RGBA(0.031, 0.039, 0.161, 1)` (тёмно-синий). Спрайт/текстура `end_game_background.png` туда не назначены.

## Что это значит для задачи «визуал ближе к рефу»

Замена двух PNG — корректная и безопасная часть (ассеты, рефы, repro-скрипты,
GUID и импорт в порядке), но **одна она не меняет картинку на экранах настроек
и поражения**. Чтобы новый арт увидел игрок, нужна отдельная небольшая правка
только визуальной части (не механики) — на усмотрение Дирижёра:

1. Настройки: в `ApplySettingsBackdrop` показывать `settingsBackgroundImage`
   с новым артом (включить объект, не накладывать blur-материал/подмену текстуры),
   либо оставить размытие как задумано и тогда признать `settings_background.png`
   неиспользуемым резервом.
2. Экран поражения: назначить `end_game_background.png` в `RawImage` объекта
   `End Game Screen/Background` (поле Texture в сцене) — UI-раскладка и логика
   не меняются.
