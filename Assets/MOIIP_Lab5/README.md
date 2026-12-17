# ЛР5 — память: object pooling против Instantiate/Destroy, утечки подписок (исходники)

Сцена-стенд для сравнения пула и «создания/удаления в лоб» + демонстрация утечки из-за забытой отписки от события и её исправления + консольный .NET-бенчмарк управляемой памяти.

## Состав

| Файл | Что внутри |
|---|---|
| `unity/ObjectPool.cs` | `ObjectPool<T> where T : Component` + `IPoolable` для ЛР5 (локальная копия, namespace `Moiip.Lab5`): `Prewarm`, `Get(pos, rot)`, `Release`, защита от двойного возврата, `maxSize`. |
| `unity/PooledCube.cs` | Простой компонент-«кубик» (`MonoBehaviour, IPoolable`) — объект для сравнения. |
| `unity/PoolMetrics.cs` | `struct PoolMetrics`: сценарий, операции, время (мс), managed-память до/после/пик, Δ, GC0/1/2, `MsPerOp`, `BytesPerOp`, `CsvHeader`, `ToCsvRow()`, `Capture(...)`. |
| `unity/PoolVsInstantiateDemo.cs` | MonoBehaviour: `template` (`PooledCube`), `operations` (по умолчанию 20 000), `batchSize` (2000 операций/кадр), область спавна. Режим «в лоб» — `Instantiate(template, pos, rot)` + `Destroy` на каждую операцию; режим пула — `ObjectPool.Get` + `Release`. Замеряет **только вызовы операций** через `Stopwatch` (без ожидания кадра), считает `GC.CollectionCount(0/1/2)`, `GC.GetTotalMemory(false)` до/после и пик по батчам; пишет CSV `Application.persistentDataPath/MOIIP_Lab5/lab5-pool-vs-instantiate.csv`, показывает таблицу и кнопку запуска в `OnGUI`. |
| `unity/LeakDemo.cs` | В одном файле: `Lab5EventBus` (статическое событие `OnPulse`, `Subscribe/Unsubscribe/Publish/SubscriberCount/Clear`, сброс статики при отключённом Domain Reload); `LeakySubscriber` (подписан в конструкторе, не реализует `IDisposable`, не отписывается, payload `byte[256]`); `FixedSubscriber : IDisposable` (подписан в конструкторе, отписывается в `Dispose()`, payload `byte[256]`); `LeakDemo : MonoBehaviour` — сценарий: 5 раундов по 5000 `LeakySubscriber` (ссылки теряются, но событие их держит → память растёт), затем 5 раундов по 5000 `FixedSubscriber` (держатся в списке), `Publish(7)`, `Dispose()` всех → счётчик подписчиков 0, память после GC возвращается к базовой; в конце `Lab5EventBus.Clear()` для остатков leaky. Пишет `Application.persistentDataPath/MOIIP_Lab5/lab5-leak-demo.csv` и лог в `OnGUI`. |
| `unity/Editor/Lab5SceneBuilder.cs` | Editor: `[MenuItem("МОИИП/ЛР5 — создать стенд памяти")]` — создаёт префаб `PooledCubeTemplate.prefab`, камеру, свет, пол, корневой объект с `PoolVsInstantiateDemo` и `LeakDemo`, сохраняет `Assets/MOIIP_Lab5/Lab5MemoryBench.unity`. |
| `bench/PoolBenchmark.cs`, `bench/ObjectPool.cs`, `bench/Program.cs`, `bench/Lab5Bench.csproj` | Консольный .NET-бенчмарк: new/GC против `ObjectPool<T>` на 1 000 000 операций (5 повторов, `Stopwatch`, `GC.GetAllocatedBytesForCurrentThread`, `GC.CollectionCount`, `ManagedThreadId`); сценарий памяти `GC.GetTotalMemory(true)` для массива 1 000 000 объектов и пула из 64 объектов; сценарий утечки 6×5000 подписчиков и исправления через `Dispose`/`ClearHandlers`. Выход: `../assets/pool-vs-new.csv`, `memory-totalmemory.csv`, `leak-memory.csv`, `bench-summary.txt`, `bench-results.json`. |

## Как подключить к проекту «Electrobastion» (ПИИ4)

Скрипты уже добавлены в проект ПИИ4 (`D:\_PROJECTS\Unity\ПИИ4`) в `Assets/MOIIP_Lab5/` (включая `Editor/Lab5SceneBuilder.cs`); в `src/unity/` — та же копия исходников. Пространство имён `Moiip.Lab5`, код проверен компиляцией против Unity 6000.4.7f1. Готовая игра, модели и финальный UI не требуются — стенд использует примитивы (куб) и собственный HUD; основная сцена `ElectrobastionCanvasUI.unity` не изменяется.
2. Выполните **`МОИИП/ЛР5 — создать стенд памяти`**. Сцена сохранится в `Assets/MOIIP_Lab5/Lab5MemoryBench.unity`, префаб-шаблон — `Assets/MOIIP_Lab5/PooledCubeTemplate.prefab`.
3. Нажмите **Play**. На экране две панели:
   - **Слева (PoolVsInstantiateDemo):** кнопка «Запустить сравнение (20 000 операций × 2 режима)». После прогрева сначала идёт режим «Instantiate+Destroy (в лоб)», затем «ObjectPool Get+Release»; для каждого — время, мс/оп, Δ managed-памяти, пик, GC0/1/2. CSV дописывается в `lab5-pool-vs-instantiate.csv`.
   - **Справа (LeakDemo):** кнопка «Запустить сценарий (5000 × 5 раундов)»: рост числа подписчиков и памяти на leaky-фазе, затем fixed-фаза с `Dispose` и сброс. CSV — `lab5-leak-demo.csv`.
4. Путь к CSV печатается в консоль и показан на экране (обычно `C:\Users\<user>\AppData\LocalLow\<Company>\<Product>\MOIIP_Lab5\`).
5. Для глубокого анализа памяти откройте `Window → Analysis → Memory Profiler` (пакет `com.unity.memoryprofiler`, установите через Package Manager, если его нет): снимок до/после прогонов, раздел Managed / Unity Objects; для детального сравнения аллокаций — `Profiler → Memory` с `Deep Profile` или `Memory Profiler` снапшоты. В отчёт вставьте скриншоты снимков и CSV-таблицы.

## Что важно понимать про цифры в сцене

- `Instantiate`/`Destroy` в Unity: `Destroy` **отложен до конца кадра**, поэтому таймер в `PoolVsInstantiateDemo` измеряет только вызовы `Instantiate`/`Destroy`/`Get`/`Release`, а реальное уничтожение объектов происходит после `yield return null`. Полная стоимость видна в Profiler (категории `Instantiate`, `Destroy`, `GC Alloc`) и в графике времени кадра. Δ и пик managed-памяти — оценка через `GC.GetTotalMemory(false)`; точные размеры объектов и утечки — в **Memory Profiler**.
- Консольный бенчмарк (`src/bench`) даёт точные числа для управляемой памяти .NET (`GC.GetAllocatedBytesForCurrentThread`, `GC.GetTotalMemory(true)`), но это **эталонная .NET-реализация**, а не Unity. Сводка реальных чисел — `../assets/BENCH_SUMMARY.md`.
- В Unity-сцене шаблон `PooledCubeTemplate` — префаб-ассет; `Object.Instantiate(prefab)` создаёт активный экземпляр, поэтому в режиме «в лоб» дополнительно вызывается `SetActive(true)` (как в реальном коде спавна), а пул сам управляет активностью.

## Консольный бенчмарк

```powershell
cd "D:\_УЧЕБА\7сем\МОИИП\Лр5\src\bench"
dotnet run -c Release -- --out "..\..\assets"
```

Требуется .NET SDK 10, без внешних NuGet-пакетов. Перезаписывает `pool-vs-new.csv`, `memory-totalmemory.csv`, `leak-memory.csv`, `bench-summary.txt`, `bench-results.json`.
