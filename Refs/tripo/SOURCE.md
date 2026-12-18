# Tripo — исходники 3D-моделей Electrobastion

Личный аккаунт Tripo Studio (MCP). Здесь лежат исходники для 3D-визуала игры.

## Актуальные модели (18.12.2026)

### «Монолит» — турель (`Monolith`)

Замена старой турели. В игре: `Assets/Electrobastion/Visual3D/Turret/Monolith/`.

| Поле | Значение |
|---|---|
| task_id | `01a286bf-b149-7d9f-b23a-5a63cb608842` |
| model_id | `01a286c0-e776-7547-b2f9-7ad74e79da9d` |
| export_id | `01a286c1-ece4-7799-b9d9-466fd625486e` |
| Family / version | HD, `v3.5-20261108` |
| Настройки | `texture=true`, `pbr=true`, `texture_quality=standard`, `face_limit=30000` |
| Итог | 17 926 вершин, 29 482 полигона; 2K basecolor / normal / RM |
| Время | 01:23:59–01:25:18 UTC (~79 с) |

Файлы: `electrobastion_monolith_turret.glb` (meshopt GLB), `monolith/raw/` (извлечённые Blender текстуры), `monolith/Monolith_Turret.blend` (обработка и анимация: масштаб 3,2×3,2×2,45 м, разворот стволом вперёд, кольцо `Monolith_EnergyRing`, анимация `Monolith_RingSpin` 192 кадра / 8 с @ 24 fps).

Промпт (собран из ответа GPT-6.3 Astra Medium, `runs/visual-models-01*.md`):

> A single complete standalone futuristic heavy energy turret game asset, facing forward along positive Z axis. Massive circular stepped pedestal with eight broad overlapping trapezoidal armor plates, recessed segmented violet luminous ring, thick rotating upper platform. Large elongated armored housing with angular layered side panels, one massive energy cannon barrel flanked by two thick parallel emitter rails, recessed glowing violet energy core, broad rectangular muzzle with beveled edges. Dark graphite metal, desaturated steel armor, bright violet emissive inserts. Brutalist industrial sci-fi design, heavy grounded silhouette, clean hard-surface geometry, readable from elevated three-quarter view. No environment, no floor, no text, no characters.

### «Жнец» — враг (`Reaper`)

Замена врага-куба. В игре: `Assets/Electrobastion/Visual3D/Enemies/Reaper/`.

| Поле | Значение |
|---|---|
| task_id | `01a286c1-a2f2-74e9-a4c0-732ad7a42bc6` |
| model_id | `01a286c3-49e3-7b84-ad62-3e7b84d95cd3` |
| export_id | `01a286c3-f5a8-746e-aa94-3b72a76f8fba` |
| Family / version | HD, `v3.5-20261108` |
| Настройки | `texture=true`, `pbr=true`, `texture_quality=standard`, `face_limit=30000` |
| Итог | 18 371 вершин, 29 096 полигонов; 2K basecolor / normal / RM |
| Время | 01:26:07–01:27:55 UTC (~108 с) |

Файлы: `electrobastion_reaper_enemy.glb` (meshopt GLB), `reaper/raw/` (извлечённые Blender текстуры), `reaper/Reaper_Enemy.blend` (обработка и анимация: размах 2,3 м, высота 1,27 м, длина 1,97 м; `Reaper_Run` 12 кадров / 0,5 с @ 24 fps — подъём, крен и рыскание корпуса).

Промпт (по арт-дирекшну GPT-6.3 Astra Medium, раздел 3):

> A single complete standalone hostile futuristic six-legged mechanical parasite mech game asset, facing forward along positive Z axis. Elongated teardrop-shaped armored carapace with humped back, two large overlapping carapace shells split by a glowing crimson dorsal fissure, a recessed circular red energy core on the upper front third visible from above, two small red optical lenses at the low pointed front. Six heavy angular segmented legs arranged in three pairs: front legs reaching forward, middle legs splayed wide, rear legs pulled back, forming a jagged star-like silhouette. Dark graphite and blackened steel armor, bright crimson emissive core and seams. Hard-surface industrial sci-fi, menacing, clean geometry, readable from top-down elevated view. No environment, no floor, no text, no organic flesh.

## Legacy — старая турель (удалена из Assets 18.12.2026)

`electrobastion_turret_ref.glb`, `electrobastion_turret_preview.webp` — первая генерация (task `01a28650-ba69-7b1d-a184-c7f6c6b80395`, model `01a28652-07b9-7eeb-9c15-bf22431195ed`, export `01a28654-3f11-7820-b2bf-b06976e3ec53`, HD v3.5, face_limit 40000, 39 636 треугольников). Модель и её префаб/материал/текстуры удалены из `Assets/Electrobastion/Visual3D/Turret/`; файлы оставлены здесь только как история. Не использовать.

## Как устроена обработка

- Blender 5.2 (через Blender MCP): импорт GLB, поворот/масштаб, чистка, добавление энергетического кольца/анимаций, экспорт FBX в `Assets/.../Models/`.
- Текстуры: скрипты `session-2027/tools/asset-pipeline/process_monolith_textures.py` и `process_reaper_textures.py` (эмиссионные маски, URP metallic/smoothness, затемнение/тонировка).
- В Unity: URP/Lit материалы, Animator-контроллеры `Monolith_Idle` и `Reaper_Run`, префабы `MonolithTurret` (и облегчённый `MonolithTurret_Showcase` для меню-витрины) и `ReaperVisual` (вложен в `Enemy.prefab`).
