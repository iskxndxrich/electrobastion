# Electrobastion

Учебный инди-проект на Unity 6 (URP): волновая оборона бастиона — стрельба по клику, враги, энергия, перки и крафт.

`Unity 6000.4.7f1` · `URP 17.4.0` · `Windows x64` · `C#`

![Electrobastion — главное меню](Assets/Screenshots/electrobastion_canvas_main.png)

![Electrobastion — игровой экран](Assets/Screenshots/electrobastion_canvas_game.png)

## Об игре

Electrobastion — игровой цикл «меню → оборона → крафт → следующая волна → конец игры», целиком реализованный в одной сцене:

- **Главное меню и настройки.** Контроллер игры (`ElectrobastionCanvasUIController`) ведёт экранные состояния: `MainMenu`, `Settings`, `Game`, `Pause`, `Craft`, `NextWave`, `EndGame`, `ExitConfirm`; есть начало новой игры и продолжение.
- **Волны и враги.** `ElectrobastionRoundController` запускает раунды, спавнит врагов и применяет рост сложности от волны к волне; `ElectrobastionEnemyController` отвечает за движение врага к турели, урон турели со временем, получение урона и смерть.
- **Стрельба по клику.** `ElectrobastionBastionShooter` определяет точку прицеливания мышью (с учётом наведения на UI), поворачивает турель к цели и стреляет снарядами (`ElectrobastionProjectile`); стрельбу блокируют служебные состояния, тряску камеры делает `ElectrobastionCameraShake`.
- **Энергия и перки.** С врагов и сцены подбирается энергия (`ElectrobastionEnergyPickup`) — расходуется на улучшения; с врагов падают перки (`ElectrobastionPerkPickup`) и лут (`ElectrobastionLootDropper`).
- **Крафт.** Между волнами открывается экран крафта, куда энергию можно перетаскивать (drag-n-drop, `ElectrobastionCraftEnergyDragSource`) для подготовки к следующей волне.
- **Оборона бастиона.** У турели/бастиона есть прочность: `SetTowerDurability`, `DamageTower` и здоровье на HUD; конец игры наступает при его потере.

## Технологии

- **Движок:** Unity 6000.4.7f1, рендер-пайплайн URP 17.4.0 (3D, цветовое пространство Linear, HDR, активный уровень качества PC: `PC_RPAsset` с SSAO).
- **Ввод:** новый Input System 1.19.0 (`activeInputHandler: 1`).
- **Интерфейс:** UGUI 2.0.0 (включая TextMeshPro) и UI Toolkit — runtime-UI строится из `ElectrobastionUI.uxml`, стилизуется `ElectrobastionUI.uss`, управляется контроллером игры.
- **Пакеты:** Timeline 1.8.12, AI Navigation 2.0.12, Test Framework 1.6.0.
- **Сборка:** Windows x64 standalone, бэкенд Mono, графический API D3D12; в Build Settings — одна сцена.

## Структура проекта

```text
Assets/
├── Electrobastion/          # основная игра
│   ├── Scenes/              # ElectrobastionCanvasUI.unity — единственная сцена в Build Settings
│   ├── Scripts/             # 10 скриптов геймплея: контроллер игры, волны, враги,
│   │                        # стрельба, снаряды, энергия, перки, лут, тряска камеры, крафт
│   ├── UI/                  # ElectrobastionUI.uxml / .uss, заметка UI handoff
│   ├── PostProcessing/      # профиль свечения ElectrobastionGlowProfile
│   └── *.prefab             # Enemy, Bastion Projectile, Energy, Perk 1, Perk 2
├── Materials/               # материалы игры (бастион, враг, энергия, перки, земля, снаряд)
├── Settings/                # профили URP (PC_RPAsset, Mobile_RPAsset), рендереры, Volume
├── Screenshots/             # скриншоты игры
└── MOIIP_Lab1..MOIIP_Lab5/  # учебные стенды по лабораторным работам (см. ниже)
```

Учебные стенды `MOIIP_Lab1..5` — самостоятельные демо по темам курса (профайлер, архитектура, освещение и LOD, поиск пути A*/Dijkstra, пулинг объектов). У каждого своя сцена (`ProfilerLab`, `Lab2Architecture`, `Lab3LightingBench`, `Lab4PathfindingDemo`, `Lab5MemoryBench`), свои скрипты и README; в Build Settings их нет, в сборку игры они не входят.

## Как запустить

1. Установите редактор **Unity 6000.4.7f1** (через Unity Hub) и откройте им папку проекта.
2. Откройте сцену `Assets/Electrobastion/Scenes/ElectrobastionCanvasUI.unity` и нажмите **Play**.

Сборка под Windows: соберите проект из редактора через Build (Build Settings / Build Profiles), целевая платформа — Windows x64. Готовая сборка лежит локально в папке `Build/` в корне проекта; в git она не попадает — артефакты сборки исключены `.gitignore`.

## Версионирование и курсовая

Репозиторий ведётся для контроля версий Electrobastion и для курсовой работы MOIP-06 (трек А — оптимизация собственного Unity-проекта):

- базовое состояние проекта фиксируется тегом `v0.1.0`, все дальнейшие изменения оптимизации оформляются отдельными коммитами («до/после»);
- в `.gitignore` исключены `Library/`, `Build/`, `Logs/`, `UserSettings/`, `.vs/` и генерируемые файлы IDE — в репозитории хранятся только исходники, сцена, настройки проекта и пакеты.

## Статус

Проект в разработке: игровой цикл и сборка под Windows x64 готовы, впереди — визуальная доработка и оптимизация под задачи курсовой.