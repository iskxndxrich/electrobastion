# Исходники сгенерированных фонов

WEBP-исходники двух фонов, заменённых в `Assets/Electrobastion/UI/Images/`.
В игру они не попадают напрямую: их конвертирует
`Refs/tools/prepare_backgrounds.py` (cover-ресайз LANCZOS 2048×1152 →
1920×1080, RGB без альфы, атомарная замена PNG, `.meta`/GUID не трогаются).
Проверка без записи: `python Refs/tools/prepare_backgrounds.py --check`.

Честно про модели: ChatGPT-подписки как отдельного инструмента генерации
в окружении нет. Оба фона сделаны **Muse Image 2** (`openrouter/meta/muse-image-2`) —
дефолтной моделью встроенного генератора изображений OpenCode, через OpenRouter.
(GPT-моделью в реф-паке сделана только `moodboard/ref_01_arena_gameplay_gpt.png`.)

## `settings_background_gpt.webp`

- **Файл:** WEBP, 2048×1152 RGB, 587 072 Б.
- **Модель:** `openrouter/meta/muse-image-2`.
- **Референсы:** `keyart/main_menu_background.png` + `keyart/game_background.png`.
- **Сюжет (суть промпта):** тёмный техно-коридор / бункер энергобастиона,
  фиолетово-синий неон, красный акцент вдали; без текста; композиция спокойнее
  слева — под панель настроек.
- **Итог в игре:** `Assets/Electrobastion/UI/Images/settings_background.png`
  (PNG 1920×1080 RGB, 2 487 815 Б, sha256 `75bab84e6addf839…`).

## `end_game_background_gpt.webp`

- **Файл:** WEBP, 2048×1152 RGB, 545 704 Б.
- **Модель:** `openrouter/meta/muse-image-2`.
- **Референсы:** те же два ключ-арта.
- **Сюжет (суть промпта):** разбитая турель энергобастиона, горящее поле боя,
  красно-фиолетовые машины врагов, дым и искры; без текста; центр спокойнее —
  под UI-панель.
- **Итог в игре:** `Assets/Electrobastion/UI/Images/end_game_background.png`
  (PNG 1920×1080 RGB, 2 195 498 Б, sha256 `e46c1bc670f79c04…`).

## Vision-QA

`analysis/vision_notes.md` (Рентген): читаемого текста/логотипов/водяных знаков
нет. На settings-арте справа на пультах есть нечитаемые псевдо-надписи —
артефакты генерации; для фона это не мешает.