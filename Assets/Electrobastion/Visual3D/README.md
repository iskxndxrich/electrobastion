# Visual3D — 3D-визуал Electrobastion

Здесь лежит всё, что Unity импортирует для 3D-визуала игры. Исходники и референсы — в `Refs/` в корне репозитория (вне `Assets/`, в билд не попадают).

## Turret/Monolith — новая турель «Монолит» (18.12.2026)

Старая турель (`Turret/Models/ElectrobastionTurret.fbx`, `Turret/Prefabs/ElectrobastionTurret.prefab`, `Turret/Materials/Turret_TripoPBR.mat`, `Turret/Textures/*`) удалена из проекта. Её исходник остался в `Refs/tripo/electrobastion_turret_ref.glb` как история.

| Файл | Что это |
|---|---|
| `Monolith/Models/MonolithTurret.fbx` | Турель из Tripo + энергетическое кольцо, экспорт Blender 5.2. 3,2×3,2×2,45 м, низ в y=0, ствол смотрит в +Z. Иерархия: `Monolith_Body`, `Monolith_EnergyRing`. Анимация запечена в FBX. |
| `Monolith/Animations/Monolith_Idle.anim` | Копия клипа `Scene` из FBX (`Monolith_Idle`, 8 с, 24 fps, loop): кольцо вращается на 360°, позиция/масштаб кольца и тела согласованы. |
| `Monolith/Animations/Monolith_Idle.controller` | AnimatorController: один state `Monolith_Idle`, зациклен. |
| `Monolith/Textures/Monolith_BaseColor.jpg` | Из Tripo basecolor, слегка затемнён и охлаждён. |
| `Monolith/Textures/Monolith_NormalGL.png` | Normal map Tripo (OpenGL Y+), импорт как Normal Map. |
| `Monolith/Textures/Monolith_Emission.png` | Производная эмиссионная маска: фиолетовые полосы/сопло из basecolor (~4,7% пикселей). |
| `Monolith/Textures/Monolith_MetallicSmoothness.png` | Производная из Tripo RM под URP/Lit: R=metallic, A=smoothness (броня более металлическая и шероховатая, чем в исходной RM). |
| `Monolith/Textures/Monolith_AO.png` | AO из RM. |
| `Monolith/Materials/Monolith_Body.mat` | URP/Lit: BaseColor + Normal + MetallicSmoothness + AO + Emission (`_EmissionColor` HDR 2.2/0.85/3.2). Основной материал в сцене. |
| `Monolith/Materials/Monolith_Energy.mat` | URP/Lit: чёрная база, HDR-эмиссия 1.8/0.45/4.5 — вращающееся кольцо. |
| `Monolith/Materials/Monolith_Showcase.mat` | Облегчённый URP/Lit (BaseColor + Emission) для меню-витрины: в изолированной RenderTexture-камере полный набор карт не рисовался. |
| `Monolith/Prefabs/MonolithTurret.prefab` | Игровой префаб: меши из FBX, материалы `Monolith_Body`/`Monolith_Energy`, Animator с `Monolith_Idle`. |
| `Monolith/Prefabs/MonolithTurret_Showcase.prefab` | Копия префаба с `Monolith_Showcase` для `Turret Showcase` в главном меню. |

### Как встроено в сцену

- `SCENE/Bastion` — как и раньше, корень с `ElectrobastionBastionShooter`, `MeshCollider` и `Shoot Point`; рендерер старого цилиндра выключен (коллайдер сохранён). Начальный yaw 35°.
- Ребёнок `SCENE/Bastion/Monolith Turret` — экземпляр `MonolithTurret.prefab`; локальный масштаб (0.5, 1.667, 0.5) компенсирует масштаб родителя (2, 0.6, 2), низ модели на полу (y=0). Корень `Bastion` по-прежнему поворачивается на прицеливание, стрельба и коллайдеры не менялись. `Shoot Point` поднят к дульному срезу `(0, 2.03, 0.58)`.
- `Main Menu Screen/Turret Showcase` использует `MonolithTurret_Showcase.prefab` (`modelScale 0.34`, `cameraOffset (0, 0.66, -2.55)`, `startYaw 156`, `idleSpinSpeed 12`); см. `Refs/tripo/SOURCE.md`.

## Enemies/Reaper — враг «Жнец» (18.12.2026)

| Файл | Что это |
|---|---|
| `Enemies/Reaper/Models/ReaperEnemy.fbx` | Шестилапый мех из Tripo, экспорт Blender 5.2: 2,3 м размах, 1,27 м высота, 1,97 м длина, низ в y=0, морда в +Z. Иерархия: `Reaper_Root` → `Reaper_Body`. |
| `Enemies/Reaper/Animations/Reaper_Run.anim` | Копия клипа `Scene` (`Reaper_Run`, 12 кадров / 0,5 с, 24 fps, loop): корпус поднимается на 4 см и кренится ±2,5° с рысканием ±1,2°. Корневые кривые FBX удалены, чтобы не сбрасывать вложенный префаб. |
| `Enemies/Reaper/Animations/Reaper_Run.controller` | AnimatorController: state `Reaper_Run`. |
| `Enemies/Reaper/Textures/*` | BaseColor (сдвинут в тёмный бордово-красный металл под key visual), NormalGL, Emission (~1,6% красных карманов), MetallicSmoothness, AO. |
| `Enemies/Reaper/Materials/Reaper_Body.mat` | URP/Lit: BaseColor + Normal + MetallicSmoothness + AO + Emission (`_EmissionColor` HDR 4.2/0.45/0.25). |
| `Enemies/Reaper/Prefabs/ReaperVisual.prefab` | Визуальный префаб: меш `Reaper_Body`, материал, Animator `Reaper_Run`. |

### Как встроено в `Enemy.prefab`

- Корень `Enemy` сохраняет `Transform`, `BoxCollider`, `Rigidbody`, `ElectrobastionEnemyController`, `ElectrobastionLootDropper`; его `MeshFilter`/`MeshRenderer` (куб 3×3×3 и материал `Enemy`) удалены. Масштаб корня 3 и коллайдер не тронуты.
- Внутрь добавлен вложенный экземпляр `Reaper Visual` (`ReaperVisual.prefab`): `localPosition (0, -0.5, 0)`, `localScale (1/3,1/3,1/3)`. Корень в рантайме стоит на y=1,5, поэтому лапы визуала оказываются на полу (y≈0), а размер модели — 2,3 м, без влияния на движение и урон.

## Arena — тёмная неоновая арена под key visual (18.12.2026)

Пол `SCENE/Ground` (плоскость 40×40 м, центр совпадает с центром арены/турели) переведён с тайлящейся `MetalPlate_Floor` на `ArenaFloor.mat` с текстурой 4096×4096 (одна текстура на все 40 м). Процедурная генерация: `D:/OpenCode_projects/session-2027/tools/asset-pipeline/generate_arena_floor.py` — тёмно-синяя сталь с концентрическими гравировками, радиальными швами, панельной «кладкой», царапинами и мягким уходом в чёрный войд за радиусом ~14,5 м.

| Файл | Что это |
|---|---|
| `Arena/Textures/ArenaFloor_BaseColor.jpg` | Тёмная сине-стальная база с кольцами и швами. |
| `Arena/Textures/ArenaFloor_Normal.png` | Нормал-карта из карты высот гравировок и микрорельефа (OpenGL Y+). |
| `Arena/Textures/ArenaFloor_MetallicSmoothness.png` | URP-упаковка: R=metallic, A=smoothness; полированные плиты и матовые канавки. |
| `Arena/Textures/ArenaFloor_AO.png` | AO из высот (канавки затемнены). |
| `Arena/Textures/ArenaFloor_Emission.png` | Точечные неоновые акценты: голубые дуги внешнего обода, фиолетовые дуги вокруг пьеда, LED-точки (~0,23% пикселей). |
| `Arena/Materials/ArenaFloor.mat` | URP/Lit: BaseColor + Normal + MetallicSmoothness + AO + Emission (`_EmissionColor` 1.0/1.2/1.65 HDR). |

**Свет и постобработка (сцена `ElectrobastionCanvasUI`):**
- `Directional Light` (фактически Spot): холодный синий `(0.56, 0.64, 1.0)`, intensity 430, угол 145°/88°, range 30, мягкие тени (strength 0.85), позиция и общая схема не менялись.
- `RenderSettings`: Ambient Flat `(0.17, 0.21, 0.42)` × 0.68; чёрный туман плотностью 0.015.
- `Electrobastion Glow Volume`: профиль `PostProcessing/ElectrobastionGlowProfile.asset` пересобран (старые 3 компонента были null): Bloom (threshold 1.0, intensity 0.85, scatter 0.68, tint 0.92/0.88/1.0, HQ), Tonemapping ACES, ColorAdjustments (postExposure 0.15, contrast +12, saturation +4, filter 0.96/0.97/1.0), Vignette 0.27.
- Практические Point-светильники (без теней): у турели `Monolith Turret/Monolith Glow Light` (фиолетовый, 14/8 м), у врага в `ReaperVisual.prefab` — `Reaper Glow Light` (красный, 11/4.6 м, cullingMask без слоя врагов 3), у подборок — `Pickup Glow Light` (циан/оранж, 4.4–3.8, cullingMask без слоя подборок 6, чтобы не пересвечивать сами предметы).

## Pickups — энергия и перки (18.12.2026, v2)

Визуалы заменены **в самих префабах** `Assets/Electrobastion/Energy.prefab`, `Perk 1.prefab`, `Perk 2.prefab`, поэтому новые модели получают и стартовые объекты сцены, и весь лут, который `ElectrobastionLootDropper` спавнит при смерти врагов (`energyBottleChance=1`, `perkDropChance=0.2`). Коллайдеры, позиции, масштабы и игровые скрипты корней не менялись; вложенные `Visual` и `Pickup Glow Light` — только визуал.

| Файл | Что это |
|---|---|
| `Pickups/Models/EnergyCanister.fbx` | Энергобаллон по иконке `UI/Images/Energy_bottle.png`: ярко-синий сердечник с квадратным глифом, тёмные металлические колпачки с фасками, бирюзовые ободки-кольца, линза на верхнем торце и боковые LED-штрихи. 7 278 вершин, 2 подмеша (`Canister_Core`, `Canister_Metal`), высота 1.855 ед. (в игре ×0.5 = 0.93 м). |
| `Pickups/Models/EnergyCube.fbx` | «Кристалл»: тёмный скошенный куб + 12 неоновых рёбер; 384 вершины, 126 полигонов, 2 подмеша (`Cube_Inner`, `Cube_Edge`). |
| `Pickups/Materials/Canister_Metal.mat`, `Canister_Core.mat` | Графитовый металл (M 0.88 / S 0.72) и HDR-эмиссия синий циан (0.16/1.45/3.9). |
| `Pickups/Materials/Cube_Inner.mat`, `Cube_Edge_Orange.mat`, `Cube_Edge_Cyan.mat` | Тёмный кристалл и HDR-эмиссия рёбер: оранж (4.8/1.05/0.22) для `Perk 1`, циан (0.25/2.0/4.2) для `Perk 2`. |

**Как устроен префаб:** корень (`layer 6`, масштаб 0.5) хранит `MeshFilter`-визуал в дочернем `Visual`, `Pickup Glow Light` (Point, cullingMask без слоя 6, чтобы не пересвечивать сам предмет), скрипт `Scripts/Visual/ElectrobastionPickupVisual.cs` (парение, вращение, покачивание, пульсация масштаба и света, всплывание при спавне). `Energy.prefab` — `CapsuleCollider` + `ElectrobastionEnergyPickup`; `Perk 1/2.prefab` — `BoxCollider` + `ElectrobastionPerkPickup`. `Enemy.prefab` → `ElectrobastionLootDropper`: `energyBottleGroundOffset=0.47`, `perkGroundOffset=0.25`.

## Effects — боевые и подборочные VFX (18.12.2026)

| Файл | Что делает |
|---|---|
| `Scripts/Effects/ElectrobastionVfx.cs` | Лёгкие одноразовые `ParticleSystem` + короткие Point-light вспышки: `PlayHit` (искры попадания), `PlayEnemyDeath` (красно-оранжевый взрыв + угли + дым + вспышка), `PlayPickupBurst` (звёздчатый всплеск цвета подборки). Материал и мягкая текстура создаются в рантайме, объекты сами уничтожаются. |
| `Scripts/Effects/ElectrobastionEnemyFeedback.cs` | Вспышка эмиссии врага при попадании через `MaterialPropertyBlock` (без копий материалов); добавляется автоматически в `ElectrobastionEnemyController.Awake`. |
| `ElectrobastionBastionShooter.cs` | Muzzle flash теперь сопровождается коротким фиолетовым Point-светом; при нехватке энергии не спамит тост каждый кадр. |
| `ElectrobastionEnergyPickup.cs` / `ElectrobastionPerkPickup.cs` | При подборе запускается `PlayPickupBurst`; клик по подборке обрабатывается по фронту `isPressed` и не превращается в выстрел (Shooter выполняется после подборок, `DefaultExecutionOrder(50)`). |

## HUD-подсказки (18.12.2026)

- `Game Screen/Wave Status` — строка «ВРАГОВ: NN · ДО КОНЦА: NNс» / «ДОБИВКА · ВРАГОВ: NN» / «ПЕРЕДЫШКА» (читает `AliveEnemyCount`, `RoundTimeLeft`, `SpawningFinished` из `ElectrobastionRoundController`).
- `Damage Flash` — красная виньетка `UI/Images/damage_vignette.png` под HUD: импульс при уроне турели и пульсация при HP ≤ 25; включается/гаснет в `ElectrobastionCanvasUIController.UpdateGameplayFeedback`.
- UI-тексты/иконки крафта и перков не менялись; **инвентарь и новая логика крафта не добавлялись — гейминговая механика прежняя**: крафт доступен только с двумя одинаковыми перками в HUD.

## PBR — материалы Poly Haven (CC0 1.0, Rob Tuytel)

| Набор | Производная | Материал URP/Lit | Где применён |
|---|---|---|---|
| `BlueMetalPlate/` | `BlueMetalPlate_MetallicSmoothness.png` | `PBR/Materials/BlueMetalPlate_Armor.mat` | `SCENE/Bastion` (коллайдер; рендерер выключен, визуал теперь у «Монолита»). |
| `MetalPlate/` | `MetalPlate_MetallicSmoothness.png` | `PBR/Materials/MetalPlate_Floor.mat` | Больше не используется на `SCENE/Ground` (заменён `ArenaFloor.mat`); набор остаётся в проекте как CC0-заготовка. |

## Лицензии

- Poly Haven карты — CC0 1.0 (public domain), автор Rob Tuytel. Подробности — `Refs/pbr/*/SOURCE.md`.
- Модели Tripo и их текстуры — личный аккаунт Tripo Studio, ID и промпты: `Refs/tripo/SOURCE.md`.
- `Arena/Textures/*` и `Pickups/Models/*` — процедурная генерация проекта (Python/Pillow и Blender), без внешних лицензий.
- Скрипты обработки текстур: `D:/OpenCode_projects/session-2027/tools/asset-pipeline/`.
