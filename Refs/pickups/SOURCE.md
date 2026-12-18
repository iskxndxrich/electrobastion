# Pickups — исходники энергии и перков (18.12.2026, v2)

Процедурно собраны в Blender 5.2 через Blender MCP, без Tripo и внешних ассетов. Референс энергобаллона — иконка `Assets/Electrobastion/UI/Images/Energy_bottle.png` (та же, что приложил пользователь): ярко-синий сердечник с квадратным глифом, тёмные округлые колпачки с бирюзовыми ободками, яркая линза сверху.

## Файлы

| Файл | Что это |
|---|---|
| `Pickups.blend` | Исходная сцена: `EnergyCanister` и `EnergyCube` (разнесены по X для обзора; в FBX экспортировались из центра). |
| `Assets/Electrobastion/Visual3D/Pickups/Models/EnergyCanister.fbx` | v2-баллон: сердечник-трубка с квадратным тёмным глифом на фронте, 2 колпачка с фасками, 2 юбки, 2 бирюзовых ободка-кольца, верхний безель + линза, нижний безель + линза, 8 боковых LED-штрихов. 7 278 вершин, 2 436 полигонов, материалы `Canister_Core`, `Canister_Metal`; высота 1.855 ед. (в игре ×0.5 = 0.93 м). |
| `Assets/Electrobastion/Visual3D/Pickups/Models/EnergyCube.fbx` | Кристалл: скошенный внутренний куб 0.78 + 12 рёбер-брусков 0.92. 384 вершины, 126 полигонов, материалы `Cube_Inner`, `Cube_Edge`. |

## Префабы и материалы

- `Energy.prefab`, `Perk 1.prefab`, `Perk 2.prefab` обновлены глобально (те же GUID/пути): корень с коллайдером/скриптом, дочерние `Visual` и `Pickup Glow Light`; `ElectrobastionPickupVisual` на корне отвечает за парение, вращение, пульс света и поп-анимацию спавна. Спавн через `ElectrobastionLootDropper` в `Enemy.prefab` использует эти же префабы.
- `Canister_Metal.mat` — графит, M 0.88 / S 0.72; `Canister_Core.mat` — HDR-эмиссия (0.16, 1.45, 3.9).
- `Cube_Inner.mat` — тёмный индиго-металл, M 0.82 / S 0.80; `Cube_Edge_Orange.mat` (4.8, 1.05, 0.22) для `Perk 1`, `Cube_Edge_Cyan.mat` (0.25, 2.0, 4.2) для `Perk 2`.
- `Pickup Glow Light`: Point-свет у каждого префаба, cullingMask исключает слой подборок 6; цвета циан/оранж/циан.
- Смещения `ElectrobastionLootDropper`: `energyBottleGroundOffset=0.47`, `perkGroundOffset=0.25`, чтобы дропнутые предметы ложились на пол.
