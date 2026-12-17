# ЛР2 — архитектура прототипа на базе ПИИ4 («Electrobastion») — исходники

Пять паттернов/подходов в одном Unity-прототипе: Singleton, ObjectPool, Observer / Event-driven (EventBus), асинхронная загрузка сцен на корутинах, Lazy loading и кэширование тяжёлых вычислений (Memoizer). 3D-сцена-стенд собирается скриптом.

## Состав

| Файл | Что внутри |
|---|---|
| `unity/Singleton.cs` | `Singleton<T> : MonoBehaviour where T : MonoBehaviour`: `static Instance`, инициализация в `Awake` под `lock`, защита от дубля (`Destroy(gameObject)`), опциональный `DontDestroyOnLoad` (`protected virtual bool Persistent`), сброс статики при отключённом Domain Reload. При переопределении `Awake` вызывайте `base.Awake()`. |
| `unity/GameManager.cs` | Пример конкретного синглтона: `GameManager : Singleton<GameManager>`, счёт, выстрелы, `AddScore(...)` публикует `ScoreChangedEvent`. |
| `unity/ObjectPool.cs` | `ObjectPool<T> where T : Component` + `IPoolable` (`OnSpawn`/`OnDespawn`): `Prewarm(n)`, `Get(pos, rot)`, `Release(item)`, расширение при нехватке, `maxSize`, `ReleaseAll()`, счётчики `Created/Destroyed/CountActive/CountInactive`. |
| `unity/EventBus.cs` | Статическая типизированная шина событий: `Subscribe<T>(Action<T>)`, `Unsubscribe<T>`, `Publish<T>(T evt)`, `SubscriberCount<T>()`, `Clear<T>()`, `ClearAll()`. Рассылка по копии списка вызовов (`GetInvocationList`), `try/catch` на каждого подписчика. |
| `unity/GameEvents.cs` | Типы событий: `ScoreChangedEvent` (`Score, Delta, SourceId, Position`), `PauseChangedEvent`. |
| `unity/AsyncSceneLoader.cs` | Корутинная асинхронная загрузка сцен (`LoadSceneMode.Additive`): прогресс 0..1, `allowSceneActivation=false` до 0.9, отложенная активация `ActivatePending(name)`, кэш уже загруженных сцен (повторный запрос не перезагружает), защита от повторного параллельного запроса, `UnloadSceneAsync` с удалением из кэша. |
| `unity/LazyResourceLoader.cs` | Ленивая загрузка `Resources.Load` / `Resources.LoadAsync` только при первом обращении к ключу; кэш `Dictionary`, `Hits/Misses`, `TryGetCached<T>`, `Unload(key)`, `Clear()` → `Resources.UnloadUnusedAssets()`. В комментариях указано, как заменить `Resources` на Addressables без смены API. |
| `unity/Memoizer.cs` | `Memoizer<TKey, TValue>`: `Get(key)` вызывает фабрику только при промахе, `Hits`, `Misses`, `HitRate`, `Count`, `Refresh`, `Clear`, `Contains`; расширение `Memoize()` для `Func<TKey, TValue>`. |
| `unity/Projectile.cs` | Снаряд демо-сцены (`MonoBehaviour, IPoolable`): баллистический полёт и возврат в пул по таймеру/высоте. |
| `unity/Lab2DemoBootstrap.cs` | Демо-сцена в одном компоненте: создаёт пул снарядов (24 прогреты, max 128), подписан на `ScoreChangedEvent`, раз в 0.15 с берёт снаряд из пула, каждый 3-й выстрел → `GameManager.AddScore` → `EventBus.Publish`, раз в секунду запрашивает `Memoizer.Get(key)` (тяжёлое значение — 2 млн итераций xorshift при промахе), в `Start` лениво грузит `TextAsset` `Lab2/lazy_note` и демонстрирует асинхронный `LoadAsync` из кэша. В `OnDestroy` отписывается от EventBus. HUD и кнопки — в `OnGUI`. |
| `unity/Editor/Lab2SceneBuilder.cs` | Editor: `[MenuItem("МОИИП/ЛР2 — создать стенд архитектуры")]` — создаёт префаб `Projectile.prefab`, текстовый ресурс `Resources/Lab2/lazy_note.txt`, сцену с камерой, светом, полом, `GameManager`, `Lab2DemoBootstrap`, `LazyResourceLoader`, `AsyncSceneLoader`; сохраняет `Assets/MOIIP_Lab2/Lab2Architecture.unity`. |
| `bench/` | Пустая заготовка каталога (консольного бенчмарка в ЛР2 нет). |

## Как подключить к проекту «Electrobastion» (ПИИ4)

Скрипты уже добавлены в проект ПИИ4 (`D:\_PROJECTS\Unity\ПИИ4`) в `Assets/MOIIP_Lab2/` (включая `Editor/Lab2SceneBuilder.cs`); в `src/unity/` — та же копия исходников.

1. Откройте проект `D:\_PROJECTS\Unity\ПИИ4` в Unity 6000.4.7f1. Пространство имён `Moiip.Lab2` не конфликтует с другими лабами и скриптами Electrobastion.
2. Дождитесь компиляции (проверено компиляцией против DLL Unity 6000.4.7f1 для runtime и editor частей). Готовый геймплей, модели и финальный UI не требуются: стенд использует примитивы и собственный HUD.
3. Выполните **`МОИИП/ЛР2 — создать стенд архитектуры`**. Скрипт создаст `Assets/MOIIP_Lab2/Projectile.prefab`, `Assets/MOIIP_Lab2/Resources/Lab2/lazy_note.txt` и сцену `Assets/MOIIP_Lab2/Lab2Architecture.unity`. Основная сцена `ElectrobastionCanvasUI.unity` не изменяется.
4. Нажмите **Play**.

## Что видно в демо-сцене

- Снаряды летят из `SpawnPoint`: каждый берётся из `ObjectPool` (`Get`) и возвращается (`Release`) — в HUD видно `всего / активно / в резерве / создано`, число созданных ограничено (24 прогреты).
- Каждый 3-й выстрел `GameManager.Instance.AddScore(...)` публикует `ScoreChangedEvent`; подписчик `Lab2DemoBootstrap.OnScoreChanged` считает события; в HUD — счёт и число полученных событий. Кнопка «Опубликовать событие вручную» вызывает тот же путь.
- Раз в секунду `Memoizer.Get(key)` перебирает 4 ключа: первые 4 запроса — промахи (видна пауза кадра из-за 2 млн итераций), далее — попадания, `HitRate` растёт; кнопка «Сбросить кэш Memoizer» обнуляет статистику.
- `LazyResourceLoader` в `Start` загружает `TextAsset` по ключу `Lab2/lazy_note` (из `Resources`); в HUD — `в кэше / hits / misses`. `LoadAsync` того же ключа показывает попадание в кэш.
- `AsyncSceneLoader` добавлен на корень сцены как компонент; чтобы проверить загрузку сцен, добавьте демо-сцену в Build Profiles (Build Settings) и вызовите `LoadSceneAsync("ИмяСцены", progress => ..., () => ...)` из своего кода — компонент покажет прогресс и кэш.

## Ограничения и замечания

- `AsyncSceneLoader.LoadSceneAsync` требует, чтобы сцена была в Build Settings; иначе в консоли будет ошибка с пояснением.
- `LazyResourceLoader` использует `Resources` (без пакета Addressables); если в проекте ПИИ4 («Electrobastion») появится Addressables, замените тела `Load`/`LoadAsync` на `Addressables.LoadAssetAsync<T>` / `Addressables.Release` — публичный интерфейс сохраняется.
- `Resources.LoadAsync` в `LoadAsync<T>` возвращает `ResourceRequest`; если ключ не найден, вернётся `null` и предупреждение в консоль.
- Схема архитектуры (авторская, matplotlib): `../assets/diagrams/architecture.png`; описание — в отчёте `report/`.
- Бенчмарка в ЛР2 нет; каталог `src/bench/` оставлен пустым для единообразия структуры.
