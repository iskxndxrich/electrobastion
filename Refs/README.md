# Refs — визуальные референсы и материалы Electrobastion

Папка лежит в корне репозитория, вне `Assets/`, поэтому Unity её не импортирует
и в билд она не попадает. Здесь собраны референсы для визуала, исходники
сгенерированных фонов, CC0 PBR-текстуры и repro-скрипты.

## Структура

| Папка | Что внутри |
|---|---|
| `keyart/` | Канонические key-art рефы игры — копии из `Assets/Electrobastion/UI/Images/`: `main_menu_background.png` (1774×887), `game_background.png` (1672×941), `craft_tablet.png` (3436×2548), `MENU.png` (834×1042), `main_menu_logo.png` (3054×1438). Оригиналы в `Assets/` не тронуты. |
| `concepts/Assets_Screenshots/` | Побайтовые копии всех 15 скриншотов-концептов из `Assets/Screenshots/` (оригиналы не тронуты). Эталонные референсы: `electrobastion_figma_main.png` (мокап раскладки меню), `electrobastion_canvas_main*.png`, `electrobastion_canvas_game.png` — тот же живописный key art, что и `Refs/keyart/`; остальные кадры (`*_visual_pass`, `*_visual_check`, `main_camera_check`, ранние UI-мокапы) — исторические технические прогоны с 3D-примитивами, не эталон. Каталог — `analysis/screenshots_concepts.md`. |
| `before/` | Оригиналы-плейсхолдеры до замены: `settings_background.png` (110 180 Б) и `end_game_background.png` (41 272 Б) — 1920×1080 RGBA. |
| `generated_src/` | Исходники двух заменённых фонов: `settings_background_gpt.webp`, `end_game_background_gpt.webp` (2048×1152 RGB, 16:9, без текста). Сгенерированы Muse Image 2 (`openrouter/meta/muse-image-2`, дефолтная модель встроенного генератора изображений OpenCode через OpenRouter). Подробности и референсы — в `generated_src/SOURCE.md`. |
| `moodboard/` | Референсы мудборда (скриптами в `tools/` не трогаются): `ref_01_arena_gameplay_gpt.png` (GPT Image 2.6 Sunburst) и `ref_02_ui_panel_frame.webp` (Muse Image 2). Подробности — `moodboard/SOURCE.md`. |
| `pbr/` | CC0 PBR-текстуры с Poly Haven, по папке на ассет: `metal_plate/`, `blue_metal_plate/`. В каждой — карты 1k JPG, `SOURCE.md` и `source.json` (автор, лицензия, URL, sha256). |
| `tripo/` | Исходники моделей Tripo для турели «Монолит» и врага «Жнец» (`electrobastion_monolith_turret.glb`, `electrobastion_reaper_enemy.glb`, `monolith/`, `reaper/`) + legacy-турель (`electrobastion_turret_ref.glb`); ID, промпты и параметры — `tripo/SOURCE.md`. |
| `pickups/` | Исходник процедурных моделей подборок (`Pickups.blend`); описание — `pickups/SOURCE.md`. |
| `analysis/` | Заметки по анализу: `backgrounds_usage.md` — разбор использования фонов (снимок «до правки» от 18.12, когда арт ещё не был подключён к экранам); `vision_notes.md` — vision-разбор рефов и нового арта (состав, цвета, отсутствие текста/водяных знаков); `screenshots_concepts.md` — каталог концептов из `Assets/Screenshots` (что эталон, что история подходов). |
| `tools/` | Repro-скрипты: `prepare_backgrounds.py`, `fetch_pbr.py`. |

## Repro

Из корня репозитория (нужен Python с Pillow):

```powershell
python Refs/tools/prepare_backgrounds.py        # generated_src/*.webp -> Assets/.../settings_background.png, end_game_background.png (1920×1080 RGB PNG), .meta не трогает
python Refs/tools/prepare_backgrounds.py --check  # только проверка размеров/формата
python Refs/tools/fetch_pbr.py                  # дозагрузка CC0 PBR-карт с Poly Haven в Refs/pbr/
```

`prepare_backgrounds.py` делает cover-ресайз LANCZOS (2048×1152 → 1920×1080, пропорции
совпадают, поэтому это чистый ресайз), конвертирует в RGB без альфы и пишет PNG
оптимизированно, атомарно заменяя файл. `.meta` рядом остаются прежними — GUID
и настройки импорта в Unity сохраняются. При первом запуске скрипт сам сохраняет
плейсхолдеры в `before/`, если их там ещё нет.

## Что заменено и чем

| Ассет в `Assets/Electrobastion/UI/Images/` | Было (`before/`) | Стало | Размер |
|---|---|---|---|
| `settings_background.png` | плейсхолдер, диагональные полосы, 110 180 Б | неоновый коридор (фиолетовый/синий + красный акцент), PNG 1920×1080 RGB | 2 487 815 Б, sha256 `75bab84e6addf839…` |
| `end_game_background.png` | плейсхолдер, тёмная сетка, 41 272 Б | тёмное поле боя с красно-фиолетовыми машинами, PNG 1920×1080 RGB | 2 195 498 Б, sha256 `e46c1bc670f79c04…` |

GUID не изменились: `settings_background.png` → `09579ec90d9414b4db69939c31509be0`,
`end_game_background.png` → `425fec5d94eed3743af8ba7fdccc03cf`.

## PBR (Poly Haven, CC0)

| id | Название | Автор | Карты (1k JPG) | Объём |
|---|---|---|---|---|
| `metal_plate` | Metal Plate | Rob Tuytel | Diffuse, nor_gl, Rough, AO, Displacement | 3 181 306 Б |
| `blue_metal_plate` | Blue Metal Plate | Rob Tuytel | Diffuse, nor_gl, Rough, AO | 1 067 046 Б |

Итого 9 карт, 4 248 352 Б (≈4,25 МБ). Лицензия Poly Haven — CC0 1.0.
Подробности по каждой карте — в `pbr/<id>/SOURCE.md`.

## Отображение в игре — итоговое состояние

Арт **реально виден** на экранах настроек и поражения (коммит `884f9de`
«visual: show painted art on settings and defeat screens», 18.12.2026):

- Сцена `Assets/Electrobastion/Scenes/ElectrobastionCanvasUI.unity`: у RawImage
  `End Game Screen/Background` назначена текстура `end_game_background.png`
  (GUID `425fec5d…`) и белый цвет вместо тёмно-синего.
- `Assets/Electrobastion/Scripts/ElectrobastionCanvasUIController.cs`, метод
  `ApplySettingsBackdrop`: при открытии настроек из главного меню теперь
  показывается `settingsBackgroundImage` с новым артом (вместо размытого фона
  меню), с восстановлением штатного материала/цвета из кэша. Открытие из паузы
  работает как раньше.
- Механика, раскладка и логика боя не менялись.

Проверено в Play mode: экран настроек показывает неоновый коридор, слайдеры
читаются; экран поражения показывает арт «разрушенная турель под атакой красных
машин» с читаемыми заголовком и кнопками. Скриншоты —
`D:\_УЧЕБА\7сем\МОИИП\Курсовая\assets\visual\play_*_2026-12-18.png`.

`analysis/backgrounds_usage.md` — разбор-снимок «до правки» (когда фоны заменены,
но экраны ещё показывали плейсхолдеры/размытие); актуальное состояние — выше.

## Что ещё не применено в игре

- **PBR-карты** (`pbr/`, CC0 Poly Haven) — согласованный материал на будущее
  (рамки панелей, фон меню, UI), в игру пока не применены.
- **Tripo-модель турели** (`tripo/`) — 3D-референс/заготовка; в игру не
  импортирована (игра — 2D UGUI-канвас). Кандидат на рендер спрайта/иконки
  турели или будущую 3D-сцену.
- **`moodboard/ref_02_ui_panel_frame.webp`** — реф-заготовка UI-рамок,
  в игру не применена.

## Источники и лицензии

- **PBR-текстуры:** Poly Haven, авторы Rob Tuytel, лицензия CC0 1.0
  (public domain) — свободно использовать.
- **Сгенерированные изображения** (`generated_src/`, `moodboard/ref_*`):
  внутренние референсы проекта, сгенерированы через OpenRouter (Muse Image 2,
  GPT Image 2.6 Sunburst) по ключ-арту самой игры; не из открытых источников.
- **Tripo-модель:** сгенерирована в личном аккаунте Tripo Studio.
- **Ключ-арты** (`keyart/`): копии существующих ассетов проекта, оригиналы
  в `Assets/` не тронуты.
