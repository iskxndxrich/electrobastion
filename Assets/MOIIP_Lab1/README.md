# ЛР1 — Profiler: горячие точки и исправления (исходники)

Демонстрационный стенд для Unity Profiler: намеренно неоптимизированные компоненты («HOT») и их исправленные версии («OPTIMIZED») + консольные микрозамеры .NET.

## Состав

| Файл | Что внутри |
|---|---|
| `unity/ProfilerHotspots.cs` | Код четырёх «горячих точек» (partial-классы): `FindHotspot` (FindObjectOfType/GetComponent в Update), `AllocationHotspot` (конкатенация строк и упаковка int/enum в object каждый кадр), `PhysicsHotspot` (OverlapSphere/Raycast каждый кадр, новый массив Collider[], без LayerMask), `InstantiateHotspot` (Instantiate + Destroy каждый кадр). |
| `unity/FindHotspot.cs`, `AllocationHotspot.cs`, `PhysicsHotspot.cs`, `InstantiateHotspot.cs` | Одноимённые MonoBehaviour-части (`public partial class X : MonoBehaviour`). Нужны, чтобы Unity создала MonoScript и корректно сериализовала компоненты в сцене (MonoScript ищет класс по имени файла). В Инспекторе компоненты доступны через `Add Component → МОИИП/ЛР1/...`. |
| `unity/ProfilerOptimized.cs` | Исправленные версии: `CachedReferencesDemo` (кэш ссылок в Awake, `TryGetComponent`, `FindFirstObjectByType` один раз), `StringBuilderHud` (переиспользуемый `StringBuilder`, `AppendFixed` без боксинга, HUD обновляется раз в `refreshInterval`, `SetText` собирает текст в буфер), `PhysicsOptimizedDemo` (`OverlapSphereNonAlloc`/`RaycastNonAlloc` с переиспользуемыми буферами, `LayerMask`, `QueryTriggerInteraction.Ignore`, интервал 0.2 с), `PooledSpawnerDemo` (берёт снаряды из `ObjectPool`, а не `Instantiate`). |
| `unity/CachedReferencesDemo.cs`, `StringBuilderHud.cs`, `PhysicsOptimizedDemo.cs`, `PooledSpawnerDemo.cs` | MonoBehaviour-части оптимизированных компонентов. |
| `unity/ObjectPool.cs`, `unity/PooledBullet.cs` | Локальная копия `ObjectPool<T>` + `IPoolable` для ЛР1 (чтобы лаборатория была самодостаточной) и снаряд `PooledBullet`, возвращающийся в пул по таймеру. Полная версия пула — в ЛР2. |
| `unity/Editor/ProfilerLabSceneBuilder.cs` | Editor-скрипт: `[MenuItem("МОИИП/ЛР1 — создать стенд Profiler")]` программно собирает сцену (камера, свет, пол, 200 целей с `FindHotspot`, HUD, физика, спавнер; отдельная группа OPTIMIZED). Пункты «переключить на HOT / OPTIMIZED». |
| `bench/` | Консольный .NET-проект микрозамеров (не зависит от Unity): `Lab1Bench.csproj`, `Program.cs`, `MicroBench.cs`. |

## Как подключить к проекту «Electrobastion» (ПИИ4)

Скрипты уже добавлены в проект ПИИ4 (`D:\_PROJECTS\Unity\ПИИ4`) в `Assets/MOIIP_Lab1/` (runtime-скрипты и `Editor/ProfilerLabSceneBuilder.cs`); в `src/unity/` здесь — та же копия исходников для отчёта.

1. Откройте проект `D:\_PROJECTS\Unity\ПИИ4` в Unity 6000.4.7f1 и дождитесь компиляции (пространство имён `Moiip.Lab1`, с другими лабами и скриптами Electrobastion не конфликтует; материалы и шейдеры не требуются — используются материалы примитивов; художественные модели и финальный UI не нужны).
2. В меню выберите **`МОИИП/ЛР1 — создать стенд Profiler`**. Сцена сохранится в `Assets/MOIIP_Lab1/ProfilerLab.unity`. Если в текущей сцене есть несохранённые изменения, Unity спросит, сохранить ли их.
3. Стенд создаёт две группы: `HOT — профилируем (неоптимизировано)` (активна) и `OPTIMIZED — сравнение (выключено)`. Переключение — пунктами меню `МОИИП/ЛР1 — переключить на HOT` / `... на OPTIMIZED`.
4. Основная сцена проекта `Assets/Electrobastion/Scenes/ElectrobastionCanvasUI.unity` не изменяется — стенд живёт отдельным активом.

## Что запустить и что смотреть

1. Откройте `Assets/MOIIP_Lab1/ProfilerLab.unity`, нажмите **Play**.
2. `Window → Analysis → Profiler` (в Unity 6 — `Profiler`). Снимите профиль в группе HOT (10–20 с).
3. Пройдите вкладки: **CPU** (колонки GC Alloc, Time ms; для `AllocationHotspot` и `FindHotspot` включите `Deep Profile` или снимите с `Profiler.BeginSample`), **GPU**, **Memory** (ломанные аллокации GC Alloc), **Rendering**, **Physics** (`Physics.Processing`, GC от `OverlapSphere`), **Scripts** (топ методов: `FindHotspot.Update`, `AllocationHotspot.Update`, `PhysicsHotspot.Update`, `InstantiateHotspot.Update`).
4. Переключите группу на OPTIMIZED (меню), нажмите Play заново и снимите профиль тех же кадров: ожидается отсутствие GC Alloc в кадре от `StringBuilderHud`/`CachedReferencesDemo`/`PhysicsOptimizedDemo`/`PooledSpawnerDemo`, падение времени Physics и отсутствие роста числа объектов сцены.
5. Сравните графики и занесите скриншоты в отчёт (в md уже стоят маркеры `[ВСТАВИТЬ СКРИНШОТ: ...]`).

> Компоненты HOT намеренно «плохие» — не переносите их в основной проект «Electrobastion» (ПИИ4). Это учебный стенд для Profiler. В Play Mode у группы HOT работает 200 объектов с `FindHotspot`, 200 поисков/кадр + 200 `GetComponent`/кадр; это специально сделано, чтобы вкладка CPU была выразительной. Вкладка GPU/Rendering на таком стенде малоинформативна (примитивы); для неё смотрите основной проект.

## Консольные микрозамеры (реальные числа)

```powershell
cd "D:\_УЧЕБА\7сем\МОИИП\Лр1\src\bench"
dotnet run -c Release -- --out "..\..\assets"
```

Результаты: `assets/microbench.csv`, `assets/bench-summary.txt`, сводка — `assets/BENCH_SUMMARY.md`. Это замеры эталонной .NET-реализации (CLR .NET 10), **не** Unity Profiler и не сцена Unity.
