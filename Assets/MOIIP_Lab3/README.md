# ЛР3 — графика: LODGroup (3 уровня) и сравнение Baked / Realtime освещения (исходники)

Стенд собирается скриптом: 16 моделей с `LODGroup` (LOD0/LOD1/LOD2), направленный и три точечных источника света, `FpsMeter`, `BenchmarkLogger` и `Lab3BenchmarkRunner`, который гоняет два профиля освещения и пишет CSV.

## Состав

| Файл | Что внутри |
|---|---|
| `unity/Editor/LodChainBuilder.cs` | Editor: `[MenuItem("МОИИП/ЛР3 — построить LODGroup с 3 уровнями")]`. Строит `LODGroup` с уровнями **LOD0 / LOD1 / LOD2** на процедурных UV-сферах: 32×24 (1440 треуг.), 16×12 (360 треуг.), 8×6 (84 треуг.); пороги `screenRelativeTransitionHeight` = **60 % / 15 % / 5 %** (ниже 5 % — culled); меши и материалы сохраняются как ассеты в `Assets/MOIIP_Lab3/Generated/` (URP Lit или Standard — выбирается по текущему рендер-пайплайну). Есть `BuildLodGroup(...)` для вызова из сборщика сцены и `Describe(group)` для лога. |
| `unity/LightingModeController.cs` | `enum LightingProfile { Baked, Realtime }`; `ApplyProfile(profile)` переключает у каждого целевого `Light`: `lightmapBakeType` (Baked/Realtime), `renderMode` (`Auto` для Baked, `ForcePixel` для Realtime), `shadows`; меняет `QualitySettings.pixelLightCount` (Baked: 1, Realtime: 4). В Edit Mode помечает сцену изменённой (`EditorSceneManager.MarkSceneDirty`) и `EditorUtility.SetDirty(light)`. Editor-методы: `Lightmapping.Bake()` — `[MenuItem("МОИИП/ЛР3 — запечь освещение (Baked)")]`, `Lightmapping.Clear()` — `[MenuItem("МОИИП/ЛР3 — переключить на Realtime (сбросить лайтмапы)")]`; логирует время запекания и имя `LightingDataAsset`. |
| `unity/FpsMeter.cs` | MonoBehaviour: `Begin()`/`EndAndGetStats()`/`GetStats()`; `FpsStats`: кадры, время, avg/min/max FPS, avg/min/max/p95/p99 времени кадра (мс), по `Time.unscaledDeltaTime`; `WriteFramesCsv(path, tag)` — сырые сэмплы кадров. |
| `unity/BenchmarkLogger.cs` | Пишет строки в CSV `lab3-lighting-benchmark.csv` (profile, scene, разрешение, время, кадры, avg/min/max FPS, avg/p95/p99/min/max мс, notes) и текстовый журнал, дублирует в `Debug.Log`. По умолчанию каталог `Application.persistentDataPath/MOIIP_Lab3`. |
| `unity/Lab3BenchmarkRunner.cs` | MonoBehaviour: для профиля Baked, затем Realtime — прогрев `warmupSeconds` (3 с), замер `measureSeconds` (30 с), запись строки в CSV; кнопки в `OnGUI` («Запустить прогон», «Профиль Baked», «Профиль Realtime»), галочка `runOnStart`. Не зависит от Input System. |
| `unity/Editor/Lab3SceneBuilder.cs` | Editor: `[MenuItem("МОИИП/ЛР3 — создать стенд освещения и LOD")]` — новая сцена, камера с `FpsMeter`, пол (`ContributeGI`), 16 моделей `LodChainBuilder.BuildLodGroup` (масштаб 3.5, шаг 7×6 м, все уровни `ContributeGI`), 1 направленный + 3 точечных источника (Soft-тени), `LightingModeController`, `Lab3BenchmarkRunner`. Сохраняет `Assets/MOIIP_Lab3/Lab3LightingBench.unity`. Пункты «камера близко / далеко» для визуальной проверки переключения LOD. |
| `bench/` | Пустая заготовка каталога (консольного бенчмарка в ЛР3 нет — замеры FPS/GPU требуют запущенной сцены Unity). |

## Как подключить к проекту «Electrobastion» (ПИИ4)

Скрипты уже добавлены в проект ПИИ4 (`D:\_PROJECTS\Unity\ПИИ4`) в `Assets/MOIIP_Lab3/` (включая `Editor/Lab3SceneBuilder.cs` и `Editor/LodChainBuilder.cs`); в `src/unity/` — та же копия исходников.

1. Откройте проект `D:\_PROJECTS\Unity\ПИИ4` в Unity 6000.4.7f1. Пространство имён `Moiip.Lab3` не конфликтует с другими лабами и скриптами Electrobastion. Код компилируется против Unity 6000.4.7f1 (runtime и editor части проверены через Roslyn csc). Готовый арт, модели и финальный UI не требуются — LOD-меши строятся процедурно.
2. Дождитесь компиляции и выполните **`МОИИП/ЛР3 — создать стенд освещения и LOD`**. Сцена: `Assets/MOIIP_Lab3/Lab3LightingBench.unity`, ассеты мешей/материалов: `Assets/MOIIP_Lab3/Generated/`. Основная сцена `ElectrobastionCanvasUI.unity` не изменяется.
3. **Проверка LOD:** в Edit Mode или Play Mode нажмите `МОИИП/ЛР3 — камера близко (проверка LOD0)` и `... камера далеко (проверка LOD2)`; в окне Scene видно, какие дочерние объекты `LOD0/LOD1/LOD2` активны (синяя/зелёная/оранжевая сфера), либо нажмите на объект с `LODGroup` и посмотрите индикатор LOD в Scene view.
4. **Профиль Baked:** в Edit Mode выполните `МОИИП/ЛР3 — запечь освещение (Baked)` — синхронный `Lightmapping.Bake()` (дождитесь завершения; время и имя `LightingDataAsset` будут в консоли; лайтмапы сохраняются в `Assets/MOIIP_Lab3/`). Затем **Play** → на экране кнопка **«Запустить прогон (Baked → Realtime, 3+30 с × 2)»** → дождитесь записи двух строк.
5. **Профиль Realtime:** выйдите из Play Mode, выполните `МОИИП/ЛР3 — переключить на Realtime (сбросить лайтмапы)`, затем Play → снова «Запустить прогон». Второй прогон можно и не делать, если Baked-раннер уже прошёл оба профиля в одном запуске (в Play Mode `ApplyProfile(Realtime)` меняет `renderMode`/`shadows`/`pixelLightCount`; `lightmapBakeType` в Play Mode GI не перезапекает — см. ниже).
6. Запишите скриншоты: инспектор `LODGroup` с тремя уровнями, окно Scene с активным LOD, Profiler/Game view в обоих режимах, CSV из `Application.persistentDataPath/MOIIP_Lab3/lab3-lighting-benchmark.csv` (Windows: `C:\Users\<user>\AppData\LocalLow\<Company>\<Product>\MOIIP_Lab3\`).

## Важные оговорки (честно)

- **Мы не могли запустить Unity Editor** (лицензия не проверена; запуск редактора не входит в задачу). Поэтому **реальных замеров FPS/GPU для ЛР3 нет** — стенд и инструменты готовы, числа и скриншоты снимаются при запуске в Unity. В отчёте на местах замеров стоят маркеры `[ВСТАВИТЬ ...]`.
- В Play Mode смена `Light.lightmapBakeType` не перезапекает GI. Для честного сравнения: Baked-прогон — после запекания в Edit Mode; Realtime-прогон — после сброса лайтмапов и возврата к Realtime. Внутри одного Play-прогона раннер меняет только runtime-параметры (renderMode, pixelLightCount, тени), что тоже влияет на нагрузку, но Baked-строка будет корректной только если лайтмапы реально запечены перед запуском.
- Процедурные сферы имеют UV1 (канал 1 = копия сферической UV0), достаточный для лайтмапы учебного стенда; для реальных моделей проекта ПИИ4 («Electrobastion») используйте их собственные lightmap UV и LODGroup.
- Кнопки `OnGUI` не требуют Input System; `Undo.RecordObject` используется только в editor-методе перемещения камеры.
- Запекание на URP требует настроенного Lighting Settings в проекте; если `Lightmapping.Bake()` вернёт `false` или лайтмапы не создадутся — проверьте `Window → Rendering → Lighting` и `Project Settings → Graphics`.
- `pixelLightCount` (QualitySettings) действует в Built-in и URP Forward; в URP Forward+ (если включён в проекте) ограничение может не действовать — тогда Realtime-нагрузка регулируется числом и тенями точечных источников.
