# VR-тренажёр «Инженерная мастерская» (группа 09)

Проект по ТЗ этапов 2–5: каркас сценария, VR-взаимодействия, механика подъёма груза и интерфейс.
Сценарий проходится от S01 до S06, все рабочие экраны живут в мире и нажимаются лучом контроллера
или мышью.

## 1. Быстрый старт

1. Откройте проект в **Unity 6000.2.6f2** (Unity 6.2).
2. Откройте сцену `Assets/Tours/Tour_ENDI_EngineeringWorkshop/Ress/Scenes/Main_Stage5.unity`.
3. Включите `Play`.
4. В стартовом меню выберите режим:
   - **3D с контроллерами** — VR-контроллеры (XR Interaction Toolkit); в редакторе дополнительно
     включается **XR Device Simulator**;
   - **Обычное управление с ПК** — ходьба с клавиатуры и взаимодействие мышью, без шлема.

Сразу после выбора режима, ещё до старта сценария, перед игроком открывается экран с обучающим
видеороликом (`Screen_Video`). Его можно досмотреть до конца или нажать «Пропустить»; после этого
запускается этап S01. До выбора режима `ScenarioControls` не переключает этапы.

### Режим ПК

| Действие | Клавиша |
| --- | --- |
| Движение | `WASD` |
| Бег | `Shift` |
| Прыжок | `Space` |
| Обзор | удерживать **ПКМ**, вести мышь |
| Взаимодействие | **ЛКМ** по детали, слоту, кнопке или ящику |
| Подсказка места установки | удерживать **`G`** и навести мышь на деталь |
| Отпустить курсор | `Esc` |

ЛКМ по детали отправляет её в ближайший подходящий слот, ЛКМ по слоту вынимает деталь.
Кнопка «Испытание» нажимается кликом, ящик верстака открывается и закрывается кликом.
Если зажать `G` и навести мышь на механизм, у его гнезда появляется зелёное поле-окантовка.
Окружение, верстак и ящики имеют коллайдеры, поэтому игрок не проходит сквозь них.

### VR-режим в редакторе

В режиме «3D с контроллерами» в редакторе без подключённой гарнитуры включается **XR Device Simulator**
(клавиша `R` переключает режим мыши, `\` — захват/освобождение курсора). Полная подсказка есть в панели
симулятора в Play Mode. Если гарнитура активна (и всегда в сборке) симулятор не включается — работают
OpenXR и реальные контроллеры.

Взаимодействия выполняются **курком** — `Trigger` (в XR Device Simulator это **ЛКМ**): взять/отпустить
предмет, нажать кнопку или UI. Клавиша **`G`** (`Grip`) — подсказка места установки: пока она
нажата, у подходящего свободного гнезда для взятого в руку или наведённого лучом механизма
появляется зелёное поле-окантовка с подписью («МЕСТО: РЫЧАГ», «ШЕСТЕРНИ», «БЛОК»).

| Действие | Клавиша |
| --- | --- |
| Взять / отпустить / нажать / UI | **ЛКМ** (курок `Trigger`) |
| Поле-окантовка места установки | удерживать **`G`** (`Grip`) |
| Следующий этап | `N` |
| Предыдущий этап | `B` |
| Начать сценарий заново | `F5` |

Клавиши работают через `ScenarioControls` после старта сценария; в шлеме этапы переключаются
автоматически по результатам действий, а также кнопкой «Испытание» (`btn_test`). Клавиша `R`
в симуляторе занята переключением режима мыши, поэтому сброс сценария вынесен на `F5`.

## 2. Версии и пакеты

- Unity **6000.2.6f2**
- XR Interaction Toolkit **3.7.0**
- OpenXR **1.18.1**
- XR Plug-in Management **4.7.0** — для Standalone назначен OpenXR loader и включены профили
  взаимодействия Oculus Touch, Meta Quest Touch Plus/Pro, Valve Index, HTC Vive, HP Reverb G2,
  Microsoft Motion Controller, KHR Simple, Hand Interaction, Hand Common Poses и Palm Pose
  (настраивается `XrProjectSetup.Apply()`, он вызывается из `BuildAll`)
- Input System, uGUI, TextMeshPro
- Video (`com.unity.modules.video`) — показ обучающего ролика через `VideoPlayer` в `RenderTexture`
- Render pipeline: **URP**; для Windows Standalone (и редактора) явно задан только **Direct3D 11**
  (Player Settings → Graphics APIs, `ProjectSettings/ProjectSettings.asset`). Direct3D 12 в Play Mode
  на этой конфигурации давал падение `d3d12: Device removed` при исчерпании Non-Local memory
  (см. раздел 8); валидатор проверяет, что настройка не сброшена
- Графика (настраивается `GraphicsProjectSetup.Apply()`, вызывается из `BuildAll`): Forward+,
  HDR, **MSAA 4x** в URP и **SMAA High** на камере игрока, Render Scale 1.0, мягкие тени 4096
  (High, 4 каскада, дистанция 30 м), SSAO, HDR-цветокоррекция; постобработка `Global Volume`
  через профиль `Data/Visual/VP_WorkshopPost.asset` (Tonemapping ACES, Bloom, Color Adjustments,
  White Balance, Vignette); у текстур анизотропия 8x и Trilinear, normal-карты импортированы
  как Normal Map; в качестве PC — VSync и Anti Aliasing 4x. Лишний проход Opaque Texture
  отключён (подробнее — раздел 7.3)

Сэмплы XRI лежат в `Assets/Samples/XR Interaction Toolkit/3.7.0`:
`Starter Assets` (XR Origin) и `XR Device Simulator`.

## 3. Управление в шлеме

- **Перемещение** — телепорт-луч (Starter Assets) или плавное перемещение, если включено в XR Origin.
- **Поворот** — snap turn на правом стике.
- **Взять/отпустить предмет** — луч и `Trigger` (курок).
- **Нажать кнопку или UI** — луч и `Trigger` (курок).
- **Поле-окантовка места установки** — удерживать `Grip` (G): вокруг подходящего свободного
  гнезда появляется рамка с подписью, куда ставить взятый (или наведённый лучом) механизм.
- **Положить деталь в гнездо** — отпустить её над слотом `socket_slot_1..3`; в гнезде деталь
  остаётся, а отпущенная мимо плавно возвращается на своё место (≈0,5 с).
- **Груз `item_load`** — берётся курком, но ограничен своим полем (жёлтая разметка «ПОЛЕ ГРУЗА»):
  его можно лишь слегка сдвинуть/приподнять, нельзя вытащить из поля или выкинуть; после
  отпускания возвращается на место.
- **Запустить испытание** — нажать `btn_test` перед верстаком курком.

Настройка XR хранится в `Assets/XR` (`XRGeneralSettingsPerBuildTarget.asset`,
`Settings/OpenXR Package Settings.asset`, `Loaders/OpenXRLoader.asset`) и воспроизводимо
пересоздаётся `XrProjectSetup.Apply()`. Предметы и кнопки лежат на слое `Items`, поэтому в
`WorkshopBuilder` маски дальнего (`CurveInteractionCaster`) и ближнего (`SphereInteractionCaster`)
захватов `NearFarInteractor` включают `Default + UI + Items` (без этого контроллеры не видели предметы).

Подсказки:

- Подсвеченные объекты — цель текущего этапа.
- Реплики помощника дублируются субтитрами над роботом и озвучиваются: голос идёт одновременно с текстом, а следующая реплика не появляется, пока не закончится записанная озвучка.
- На фоне постоянно играет тихая приглушённая музыка (Low Pass, громкость 0,16, зациклено).
- Экран робота показывает эмоции: нейтральное лицо в покое, улыбку на верный ответ, хмурые брови
  на ошибку, задумчивость и любопытство в подходящих репликах.
- Обучающий ролик после выбора режима пропускается кнопкой «Пропустить» (луч контроллера или мышь).
- Журнал и схема — на левой стене, индикаторы — над верстаком.

## 4. Сценарий

| Этап | Что происходит | Условие перехода |
| --- | --- | --- |
| **S01. Знакомство** | Помощник объясняет задачу; игрок берёт груз курком и убеждается, что он слишком тяжёл (груз ограничен полем «ПОЛЕ ГРУЗА» и не выносится) | Захват `item_load` |
| **S02. Рычаг** | В слот ставится один из двух рычагов, нажимается «Испытание» | Правильный исход `ok` (`lever_near`) |
| **S03. Шестерни и блоки** | В слот ставится пара шестерён или схема блоков | Правильный исход `ok` |
| **S04. Гипотеза** | На экране вопрос с тремя вариантами; ответ комментируется | Верный ответ / завершение вопроса |
| **S05. Сборка механизма** | В три слота ставятся детали; проверяются усилие, путь и скорость | Правильный исход `ok` |
| **S06. Перенос знания** | Новые условия: масса 50 кг, допустимое усилие 3000 Н, скорость 1,2 м/с, путь 3 м | Правильный исход `ok` |

Правила проверки (порядок важен):

1. `too_heavy` — требуемое усилие больше допустимого;
2. `too_fast` — скорость груза выше допустимой;
3. `too_far` — путь руки больше допустимого;
4. `ok` — все параметры в норме.

Формулы: `F = m·g·k`, `s = h/k`, `v = v_руки·k`.

## 5. Структура проекта

```
Assets/
  Tours/Tour_ENDI_EngineeringWorkshop/Ress/
    Art/
      Fonts/        FA_UI, FA_Title (TMP + исходные TTF с кириллицей)
      Models/Assistant/
                    SM_AssistantRobot.fbx (модель Neuro_Guide из NeuroBots_1),
                    Animations/Anim_Idle_1/Yes_1/No_1/Thinking_1/Curious_1/
                    Surprised_1/Delight_1/Laugh_1.anim,
                    AC_AssistantRobot.controller (idle + реакции)
      Shaders/      NeuroScreen.shader (Neuro/Animated Screen — экран эмоций)
      Textures/Assistant/
                    T_AssistantRobot_Albedo/Normal/Emission/MetallicSmoothness
                    (стиль Aqua Laboratory из NeuroBots_1),
                    T_AssistantRobot_ScreenEmotions (атлас эмоций 4×4)
    Materials Library/
      M_*           Wood, Metal, Accent, Danger, Button, Highlight, PlacementField и
                    LoadField (поля-окантовки), а также текстурированные M_Wood_Textured,
                    M_Crate, M_Gear, M_Lever, M_Rope, M_Ceiling, M_AssistantRobot
                    (синий корпус), M_AssistantRobot_Screen (экран эмоций)
    External Assets/
      Workshop1/    workshop.fbx, lever.fbx, woodbox.fbx, manipulator.fbx,
                    Real Rope.fbx, их текстуры и OriginalSampleScene.unity
    Audio/
      Voices/       AV_Robot_Full.mp3 (полная запись) и нарезанные реплики
                    AV_S01_L01.wav … AV_S06_END.wav
      Music/        AV_Music_Workshop.mp3 — тихий зацикленный фон
      SFX/          эффекты исходов
    Video/
      AV_Onboarding.webm          обучающий ролик (из sampleproject-main)
      RT_VideoTutorial.renderTexture  цель вывода VideoPlayer (1280×720)
    Data/
      Lines/        Lines_09 — все реплики помощника
      Stages/       Stage_S01…S06
      Parts/        Part_LeverNear, Part_LeverFar, Part_GearSmallBig, …
      Tasks/        Task_S01_Heavy, Task_S02_Lever, Task_S03_Gears, …
      Rules/        Rules_S02, Rules_S03, Rules_Lift, Rules_S06
      Questions/    Questions_09
      Results/      Result_09
      Visual/       VP_WorkshopPost.asset — профиль постобработки (ACES, Bloom, цветокоррекция)
    Prefabs/
      Assistant/    Assistant
      Interactables/SM_ItemLeverNear, SM_ItemLeverFar, SM_ItemGearSmallBig,
                    SM_ItemGearBigSmall, SM_ItemPulley2, SM_ItemLoad
      UI/           Screen_Base, Button_Option, Panel_Value, Screen_Indicator,
                    Screen_Journal, Screen_Question, Screen_Result, Screen_Video
    Scenes/         Main_Stage2…Main_Stage5
    Scripts/
      Core/         StageManager, StageData, StageFlow, ScenarioControls, LineLibrary
      Assistant/    AssistantController, Billboard, NeuroScreenEmotion,
                    NeuroAnimationEmotion
      Audio/        BackgroundMusic (тихий зацикленный фон с Low Pass)
      Highlight/    HighlightRegistry, HighlightTarget
      Interaction/  InteractionBus/Event/Relay, FilteredSocket, SocketRelay,
                    SlidingDrawer, ReturnToHome, FieldClampGrabTransformer,
                    PlacementField, PlacementFieldController, ToggleInteractable, Haptics
      Mechanics/    LiftMechanic, LoadMover, GearSpinner, MechanismAnimator,
                    MechanismData, OutcomePlayer, JournalService, …
      Player/       GameModeController, DesktopPlayerController, DesktopInteractor
      UI/           UIScreen, ScreenPlacer, QuestionScreen, JournalScreen, ResultScreen,
                    IntroVideoController, …
      Editor/       WorkshopBuilder, BuilderPaths, ProjectDataBuilder, ProjectValidator,
                    AssistantAssets, XrProjectSetup, GraphicsProjectSetup, ImportedAssetInspector,
                    ImportedPreview, ScenePreview, StageManagerEditor
  Samples/XR Interaction Toolkit/3.7.0/
  XR/               XRGeneralSettingsPerBuildTarget, OpenXR Package Settings, Loaders/OpenXRLoader
```

Таблица взаимодействий с ID и событиями: `Docs/interactions.md`.

Корневые объекты сцены: `Workshop` (импортированная модель `WorkshopEnvironment`,
верстак и интерактивные объекты), `LevelLighting` (направленный свет, четыре
точечных светильника и `Global Volume`), `Devices` (XR Origin и симулятор),
`Systems` (менеджеры и механики), `Screens` (экраны и эффекты),
`BackgroundMusic` (тихий зацикленный фоновый трек). Неподвижная
геометрия мастерской помечена Static; встроенный свет импортированной модели
удалён, всё освещение вынесено в `LevelLighting`.

В Build Settings добавлена только `Main_Stage5.unity` — это финальная сборка.
`Main_Stage2…4` — копии той же сцены для поэтапной приёмки.

## 6. Архитектура

- `StageManager` — единственный владелец текущего этапа. Читает `StageData`, шлёт события
  `StageEntered`, `StageExited`, `InteractionReceived`. Автозапуск отключён: S01 стартует после
  выбора режима в меню.
- `GameModeController` — стартовое меню и переключение режимов. В режиме ПК выключает
  `XR Device Simulator`, XR-контроллеры и locomotion, включает `DesktopPlayerController`
  и `DesktopInteractor`. В VR-режиме оставляет XR-контроллеры и включает `XR Device Simulator`
  только в редакторе и только когда гарнитура не активна (`XRSettings.isDeviceActive == false`);
  в сборке с OpenXR работают реальные контроллеры. После выбора режима запускает
  `IntroVideoController.Play(BeginScenario)`, а `StageManager.GoTo(0)` (S01) вызывает только по
  окончании или пропуске ролика.
- `IntroVideoController` — экран `Screen_Video`: ставит его перед игроком (`ScreenPlacer`),
  запускает `VideoPlayer` в `RenderTexture`, ловит `loopPointReached` и кнопку «Пропустить».
  Если ролик не назначен или воспроизведение не началось, экран сам закрывается и сценарий стартует.
- `DesktopPlayerController` — ходьба от первого лица на `CharacterController` из XR Origin:
  `WASD`, `Shift`, `Space`, обзор по ПКМ, `Esc` для курсора.
- `DesktopInteractor` — клики мышью по мировым объектам: деталь отправляется в ближайший
  подходящий `FilteredSocket`, слот вынимает деталь, кнопки и выдвижные ящики срабатывают по ЛКМ.
- `SlidingDrawer` — плавное открытие/закрытие ящика верстака; внутри лежат инструменты и детали.
- `ReturnToHome` — при отпускании предмета вне гнезда плавно возвращает его на исходное место
  (≈0,5 с); если предмет подобрало гнездо (`SocketPlaced`), он остаётся в нём. Повторный захват
  или `Respawn()` прерывают возврат; страховочный таймер возвращает «потерянные» предметы.
  Взаимодействие — `Trigger` (в `XRI Default Input Actions` действия `Select`/`Select Value`
  карт `XRI Left/Right Interaction` привязаны к `TriggerButton`/`Trigger`).
- `PlacementFieldController` + `PlacementField` — подсказка места установки: по удержанию `Grip`
  (G; в ПК/симуляторе — клавиша G) для взятого в руку или наведённого механизма показывается
  поле-окантовка (`FilteredSocket.SetPlacementHint`) его свободного гнезда с подписью; подписи —
  мировые Canvas без `GraphicRaycaster`, чтобы не перехватывать UI-луч. Grip больше не берёт предметы.
- `FieldClampGrabTransformer` — grab-transformer груза `item_load`: обрезает целевую позицию
  прямоугольным полем вокруг исходного места (видимая разметка `LoadField` «ПОЛЕ ГРУЗА»),
  поэтому груз можно лишь слегка сдвинуть, но нельзя вытащить из поля или выкинуть.
- `GearSpinner` / `MechanismAnimator` — вращение шестерён и шкива во время испытания;
  направление и скорость зависят от передаточного отношения и исхода.
- `AssistantController` — проигрывает реплики из `LineLibrary`, показывает субтитры, умеет `IsBusy`;
  перед каждой репликой запускает триггер реакции робота (`ReactionForLine`), а при сбросе возвращает `Idle`.
- `NeuroScreenEmotion` — эмоция экрана робота (атлас 4×4, `MaterialPropertyBlock`); `NeuroAnimationEmotion` —
  `StateMachineBehaviour` на состояниях `AC_AssistantRobot`, переключает эмоцию при входе в состояние.
- `HighlightRegistry` / `HighlightTarget` — включает и снимает подсветку по ID.
- `InteractionBus` — все действия объектов приходят сюда с ID; `StageManager` и механики подписаны на события.
- `LiftMechanic` — ключевая механика: слоты, детали, расчёт `F/s/v`, исход, индикаторы, вибрация.
- `OutcomePlayer` — проигрывает исход: реплика, эффект, журнал, вибрация.
- `JournalService` — хранит записи наблюдений; `JournalScreen` листает страницы.
- `QuestionRunner` / `QuestionScreen` — вопрос-гипотеза, варианты, обратная связь, повтор.
- `ResultScreen` — итог и статистика попыток.
- `ScreenPlacer` — ставит экран вопроса/итога перед игроком на 1.5 м.
- Экраны собраны по композиции шаблона `Screen_Base`; списки вариантов и панели
  значений — из префабов `Button_Option` и `Panel_Value`. Каждый экран — отдельный
  префаб, вставленный в сцену как prefab instance, а не копия объектов. Это не
  Unity prefab variants, а самостоятельные префабы одной композиции.

## 7. Данные и настройка

Все данные — отдельные ассеты, код их не хардкодит.

- Реплики: `Data/Lines/Lines_09.asset` (`id`, текст, аудио, пауза).
- Этапы: `Data/Stages/Stage_S01…S06` (ID, заголовок, реплики входа, подсветка, активные объекты).
- Детали: `Data/Parts/*` (`k` — коэффициент механизма, слот, префаб).
- Задачи: `Data/Tasks/*` (масса, высота, допустимые усилие/скорость/путь).
- Правила: `Data/Rules/*` (исход, реплика, эффект, запись в журнал).
- Вопросы: `Data/Questions/Questions_09.asset`.
- Итог: `Data/Results/Result_09.asset`.

Чтобы изменить баланс, правьте `k` у деталей и лимиты в `Task_*`; код менять не нужно.

### 7.1. Робот, озвучка, обучающий ролик и фоновый трек

- **Модель робота** — `Art/Models/Assistant/SM_AssistantRobot.fbx`, модель Neuro_Guide и анимации из `NeuroBots_1.unitypackage`. Текстуры стиля Aqua Laboratory (`T_AssistantRobot_Albedo/Normal/Emission/MetallicSmoothness`) дают голубовато-бирюзовую основу, поверх которой материал `M_AssistantRobot` задаёт синий оттенок (`_BaseColor` ≈ 0,55 / 0,72 / 1) и синее свечение (`_EmissionColor`). Масштаб подобран под рост 1,95 м, модель смотрит вдоль +Z (лицом к игроку).
- **Экран эмоций** — отдельный рендерер `Monitor_low` с материалом `M_AssistantRobot_Screen`: шейдер `Neuro/Animated Screen` (`Art/Shaders/NeuroScreen.shader`) и атлас 4×4 `T_AssistantRobot_ScreenEmotions`. Эмоцию переключает `NeuroScreenEmotion` (на корне модели) через `MaterialPropertyBlock`; на старте — `Neutral`.
- **Анимации** — в `Art/Models/Assistant/Animations/` лежат 8 клипов из NeuroBots_1: `Anim_Idle_1` (зациклен, `loopTime`) и реакции `Anim_Yes_1`, `Anim_No_1`, `Anim_Thinking_1`, `Anim_Curious_1`, `Anim_Surprised_1`, `Anim_Delight_1`, `Anim_Laugh_1`. Контроллер `AC_AssistantRobot.controller` (Generic, `Animator` на корне модели над `Rig_Neuro`) содержит состояние `Idle` по умолчанию и по состоянию на каждую реакцию с триггером-именем; из любого состояния работает `AnyState`-переход, обратно в `Idle` — по окончании клипа. На состояниях висит `NeuroAnimationEmotion`: `Idle` → `Neutral`, `Yes` → `Happy`, `No` → `Angry`, `Thinking` → `Thinking`, `Curious` → `Curious`, `Surprised` → `Surprised`, `Delight` → `Excited`, `Laugh` → `Laugh`.
- **Реакции в сценарии** — `AssistantController.ReactionForLine`: `*_OK` → `Yes`, `*_FAIL` → `No`, `S01_L01` → `Curious`, `S04_L02` → `Thinking`, `S06_END` → `Delight`; остальные реплики идут под `Idle`. Триггер срабатывает одновременно с началом реплики, через 0,92 длительности клипа робот возвращается в `Idle` и нейтральное лицо.
- **Озвучка** — полная запись `Audio/Voices/AV_Robot_Full.mp3` нарезается в `AV_<ID>.wav` (по одному клипу на реплику) скриптом `AssistantAssets.PrepareVoiceClips()`. Границы реплик заданы в `AssistantAssets.VoiceSpecs`; при замене записи удалите сгенерированные `AV_S*.wav` и `Library/AssistantVoiceSegments.txt`, затем пересоберите проект (`Tools/VR Workshop/Build All`). `ProjectDataBuilder` подставляет клипы в `Lines_09.asset`.
- **Границы реплик** — в записи «Да.» из `S04_OK` звучит до паузы перед «Нужно сочетать…», поэтому `AV_S04_L02` заканчивается на 83,40 с, а `AV_S04_OK` начинается с 83,48 с (клип начинается с «Да.»). Аналогично «Помните:» относится к `S06_L02`: `AV_S06_L01` заканчивается на 125,15 с, `AV_S06_L02` начинается с 125,20 с. Реплики входов этапов (`entryLineIds`) не содержат исходов `*_OK`/`*_FAIL`/`*_END`, а `S01_L03` («Груз слишком тяжёлый…») в S01 запускается только действием `Grabbed` груза `item_load` в `StageFlow.OnInteraction`, а не входом в этап. `ProjectValidator` сверяет длительность каждого клипа с границами `VoiceSpecs` (окно + запас 0,10 с), так что не пересобранные после правки границ клипы ловятся валидатором.
- **Синхронизация** — `AssistantController` показывает текст и запускает клип одновременно, затем ждёт окончания клипа (и паузы `pauseAfter`), и только после этого появляется следующая реплика.
- **Обучающий ролик** — `Video/AV_Onboarding.webm` из `sampleproject-main` (`Assets/MRTemplateAssets/Videos/OnboardingVideoMRT.webm`): 1280×720, 24 к/с, 22,46 с, без звуковой дорожки. Префаб `Prefabs/UI/Screen_Video` (Canvas World Space, масштаб 0.001, `ScreenPlacer`, `TrackedDeviceGraphicRaycaster` + `GraphicRaycaster`) содержит `VideoPlayer` (режим `RenderTexture`, цель `RT_VideoTutorial.renderTexture` 1280×720, `playOnAwake = false`), `RawImage` с этой RenderTexture и кнопку `ui_video_skip` «Пропустить». Ролик показывается после нажатия «3D с контроллерами» или «Обычное управление с ПК», когда меню уже скрыто, а управление выбранного режима включено; по `loopPointReached` или нажатию кнопки `IntroVideoController` закрывает экран и вызывает `GameModeController.BeginScenario()` → `StageManager.GoTo(0)`. Если ролика нет или воспроизведение не пошло, экран закрывается сам через 3 с страховки.
- **Фон** — объект `BackgroundMusic` в сцене: `AudioSource` с `AV_Music_Workshop.mp3` (loop, 2D, громкость 0.16) и `AudioLowPassFilter` (срез 1000 Гц). `BackgroundMusic` плавно поднимает громкость за 1.5 с и играет постоянно, не прерываясь при переходах этапов и рестарте.

### 7.2. Как добавить или изменить вопрос

1. Откройте `Data/Questions/Questions_09.asset` в инспекторе (или двойным щелчком).
2. В списке `_questions` нажмите `+` и заполните:
   - `id` — уникальный ID, например `S04_Q2`;
   - `prompt` — текст вопроса;
   - `options` — от 2 до 4 вариантов; у каждого заполните `text`, `correct`,
     `feedback` и при необходимости `lineId`;
   - `correctLineId` / `wrongLineId` — ID реплик помощника из `Lines_09.asset`;
   - `explanation` — пояснение после верного ответа.
3. Ровно один вариант должен иметь `correct = true`. Проверка доступна через
   контекстное меню компонента `QuestionSet` → «Проверить вопросы».
4. Проверьте реплики через контекстное меню `QuestionRunner` →
   «Проверить реплики вопросов»: все `lineId` должны существовать в `Lines_09`.
5. Чтобы показать вопрос в сценарии, вызовите `QuestionRunner.StartRun("S04_Q2")`
   из `onEnter` нужного этапа (или добавьте ID в существующий список через запятую).
   Экран вопроса появляется после того, как помощник договорит реплики этапа.
6. Тексты и варианты не дублируются в сцене: `QuestionScreen` читает их только из
   ассета, поэтому изменения видны в игре без правки Canvas.

Ответ блокируется после первого клика; при неверном ответе в режиме повторов
вариант гаснет, а текст показывает «Неверно». Верный ответ подсвечивается зелёным
и сопровождается словом «Верно». Кнопка «Далее» появляется после ответа.

### 7.3. Графика и производительность

**Почему картинка была «пиксельной».** В URP-ассете стоял `MSAA = 1` (фактически выключен),
у камеры игрока не было `UniversalAdditionalCameraData` с антиалиасингом (сглаживание `None`),
постобработка не была подключена (`Global Volume` ссылался на пустой `SampleSceneProfile`),
освещение было плоским (`AmbientMode.Flat`, 0.16/0.17/0.20), а у 171 текстуры стояли билинейная
фильтрация без анизотропии (`aniso = 1`) и не все normal-карты были импортированы как Normal Map
(`WoodBox/Material.001_normal`, `Rope_Rope_2_Normal`, `aiStandardSurface1_normal` и др. шли как
обычные цветные текстуры и не подключались к материалам). В результате рёбра геометрии и буквы
на мировых Canvas «лестнили», а материалы выглядели плоско.

**Что настроено** (`GraphicsProjectSetup.cs`, меню `Tools → VR Workshop → Apply Graphics Quality`,
вызывается первым шагом `WorkshopBuilder.BuildAll`; повторный вызов идемпотентен):

- `Assets/Settings/PC_RPAsset.asset`: `MSAA 4x`, `RenderScale 1.0`, HDR, мягкие тени
  `4096 / High / 4 каскада / 30 м`, HDR-цветокоррекция (LUT 32), SRP Batcher;
  отключён лишний проход `Opaque Texture` (нужен только depth — SSAO работает по DepthNormals);
- `Assets/Settings/PC_Renderer.asset`: Forward+ и SSAO (Intensity 0.55, Radius 0.45,
  DirectLightingStrength 0.3, High blur);
- камера игрока в каждой сцене (`XR Origin → Main Camera`): добавлен `UniversalAdditionalCameraData` —
  `Render Post Processing = On`, `Antialiasing = SMAA High`, Dithering, Stop NaN, маска Volume `All`;
- `Data/Visual/VP_WorkshopPost.asset` (назначен `Global Volume`): Tonemapping **ACES**,
  Bloom (threshold 1.0, intensity 0.3, scatter 0.65, high quality), Color Adjustments
  (postExposure +0.4, contrast +5, saturation +8), White Balance (+4), Vignette 0.12;
- `WorkshopBuilder.CreateRoom`: объёмный ambient `Trilight` (небо 0.32/0.37/0.44,
  горизонт 0.23/0.25/0.30, низ 0.17/0.17/0.18) вместо плоского — у потолка и пола появился объём;
- `ProjectSettings/QualitySettings.asset` (уровень **PC**): VSync = 1, Anti Aliasing = 4x
  (для built-in), анизотропная фильтрация = Force Enable, LOD bias = 2;
- текстуры `Workshop1` и `Art/Textures/Assistant`: `anisoLevel = 8`, `FilterMode.Trilinear`,
  normal-карты — `TextureImporterType.NormalMap` с выключенным sRGB;
- `BuilderPaths.GetOrCreateTexturedMaterial` получил параметр `normalPath`: материалы `M_Crate`,
  `M_Lever`, `M_Gear`, `M_Rope`, `M_Ceiling` теперь используют normal-карты (`_BumpMap`,
  ключ `_NORMALMAP`), поэтому рельеф досок, ящика, металла и каната читается при боковом свете.

**Производительность.** Замер в Play Mode (D3D11, VR-режим с симулятором, `Main_Stage5`, этап S01,
Game view 1101×506, VSync 1, RTX 2050):

| Состояние | avg кадра | FPS | draw calls / batches / setPass | треуг. |
| --- | --- | --- | --- | --- |
| до правок графики (MSAA off, без поста) | 3,7–4,2 мс | 238–270 | 617 / 584 / 39 | 177 888 |
| после правок (MSAA 4x + SMAA High + ACES/Bloom/SSAO) | 4,1–5,0 мс | 200–241 | 637 / 604 / 61 | 177 908 |

То есть полный набор сглаживания и постобработки при 637 draw calls стоит примерно
0,2–0,8 мс на кадр в разрешении Game view — запас по FPS остаётся большим, а VSync = 1 даёт
ровный каденс без «рваных» кадров. Что сделано, чтобы не просадить кадры:

- отключён проход Opaque Texture (в сцене он никем не использовался — только лишняя копия кадра);
- SSAO работает в одном проходе DepthNormals (`Source = DepthNormals`, `AfterOpaque = off`,
  `Downsample = off`), а не по отдельной depth-текстуре;
- `PlacementFieldController` обновляет список активных интеракторов один раз на нажатие `Grip`,
  а не каждый кадр (раньше `FindObjectsByType` вызывался в `Update` всё время удержания);
- включён SRP Batcher, статическая геометрия помечена Static (278 объектов);
- в `ReturnToHome` и `LoadMover` скорости кинематических тел не трогаются, пока тело кинематическое.

Если нужен запас на слабом железе, крутите в первую очередь `GraphicsProjectSetup.cs`:
`m_MSAA` (4 → 2), `antialiasingQuality` (High → Medium), `m_MainLightShadowmapResolution`
(4096 → 2048), `bloom.intensity`. После правки — `BuildAll` (или `Apply Graphics Quality`
и пересборка сцен) и `ValidateAll`.

## 8. Сборка сцены и проверка

Сцена и данные собираются редакторным скриптом:

- Меню **Tools → VR Workshop → Build All** — пересоздать материалы, префабы, данные и 4 сцены.
- Меню **Tools → VR Workshop → Validate Main Scenes** — проверить ссылки, UI-стек, этапы, подсветку.

Batchmode:

```powershell
Unity.exe -batchmode -nographics -quit `
  -projectPath "C:\...\VR_Workshop" `
  -executeMethod WorkshopBuilder.BuildAll `
  -logFile build.log
```

Валидация:

```powershell
Unity.exe -batchmode -nographics -quit `
  -projectPath "C:\...\VR_Workshop" `
  -executeMethod ProjectValidator.ValidateAll `
  -logFile validate.log
```

Валидатор, помимо ссылок, UI и механик, проверяет модель робота из NeuroBots_1 (материал тела
с текстурой, картами нормалей и свечения и синим оттенком, отдельный экран `Monitor_low` с шейдером
`Neuro/Animated Screen` и атласом эмоций, компонент `NeuroScreenEmotion`), `Animator` с зацикленным
`Anim_Idle_1` в состоянии по умолчанию и всеми семью клипами реакций с триггерами, наличие озвучки
у всех 26 реплик, фоновую музыку (loop, громкость не выше 0,25, Low Pass не выше 1500 Гц), а также
обучающий ролик: префаб `Screen_Video`, `VideoPlayer` с `AV_Onboarding.webm` 1280×720 в `RenderTexture`,
`RawImage`, кнопку `ui_video_skip` и то, что `GameModeController` запускает ролик до `_stages.GoTo(0)`.
Дополнительно проверяются исправления управления и реплик:

- S01: `entryLineIds` не содержит `S01_L03`, а исходы `*_OK`/`*_FAIL`/`*_END` не входят в реплики входа
  ни одного этапа (запускаются только действиями игрока);
- XR: OpenXR loader для Standalone, `InitManagerOnStart`, `automaticLoading`/`automaticRunning` и 12
  включённых профилей контроллеров; `InputActionManager` на XR Origin; `Enable UI Interaction` у
  `NearFarInteractor`/`XRRayInteractor`; маски `CurveInteractionCaster` и `SphereInteractionCaster`
  включают слой `Items` (а у дальнего луча — ещё `UI`); `GameModeController` включает симулятор
  только под `#if UNITY_EDITOR` и без активной гарнитуры;
- управление и поля: в `XRI Default Input Actions` действия `Select`, `Select Value` и `UI Press`
  карт `XRI Left/Right Interaction` привязаны к `Trigger` (без `Grip`); у всех шести предметов
  `ReturnToHome._returnOnRelease = true`; у `SM_ItemLoad` есть `FieldClampGrabTransformer`,
  `addDefaultGrabTransformers` выключен, трансформер входит в `startingSingleGrabTransformers`,
  а поле ненулевое и умеренное; у каждого `FilteredSocket` назначено скрытое поле-окантовка
  с `PlacementField`, рамкой и подписью без `GraphicRaycaster`; в сцене есть
  `PlacementFieldController` (3 гнезда и камера) и разметка `LoadField` с подписью;
- графика Windows: для `StandaloneWindows64` выключен автоматический выбор API и задан только
  `Direct3D11` (без D3D12);
- графика и постобработка: `MSAA 4x`, `RenderScale = 1`, `Opaque Texture` выключена,
  карта теней ≥ 4096, цветокоррекция в HDR; в `VP_WorkshopPost` включены Tonemapping ACES,
  Bloom и Color Adjustments; SSAO активен (Intensity ≥ 0,5); в качестве PC стоят Anti Aliasing 4x,
  VSync = 1, анизотропия Force Enable; у `Main Camera` в каждой сцене есть
  `UniversalAdditionalCameraData` с включённой постобработкой и SMAA, а `Global Volume`
  ссылается на `VP_WorkshopPost`; у ключевых текстур анизотропия 8x / Trilinear, normal-карта
  `WoodBox` импортирована как Normal Map;
- озвучка: длительность каждого клипа совпадает с `VoiceSpecs` (в пределах 0,02 с), то есть клипы
  пересобраны после правки границ.

Исправление падения в Play Mode после ответа на гипотезу (на S05, этап «Сборка подъёмного механизма»):
по логам `Crash_2026-12-22_...` падение происходило в D3D12 — `d3d12: failed to Close a command list
(8007000e)`, `Device removed reason (887a0001)` и `GfxDevice was not out of Non-Local memory`
(`CurrentUsage` почти равен `Budget` 16 ГБ) — отказ графического устройства D3D12, а не ошибка
сценария. Проект переведён на **Direct3D 11** (редактор стартует с `Version: Direct3D 11.0`), этот
путь D3D12 больше не используется; заодно убраны предупреждения `Setting linear/angular velocity of a
kinematic body` в `ReturnToHome` и `LoadMover`. Проверено: 4 сцены, 0 ошибок и 0 предупреждений;
стресс-прогоны Play Mode с активным Game view (движение камеры, лучи контроллеров, клики по UI,
подсветка, реплики/эффекты, переходы этапов, сборка и испытания в S05) держат GPU-память стабильно
(≈0,3 ГБ).

Проверка подъёма графики: `WorkshopBuilder.BuildAll` (вызывает `GraphicsProjectSetup.Apply()`),
затем `ProjectValidator.ValidateAll` — 4 сцены, 0 ошибок и 0 предупреждений (включая новые проверки
графики из списка выше). Play Mode (D3D11, VR-режим, Game view 1101×506): после выбора VR и пропуска
ролика стартует S01, у `Main Camera` `post=True`, `aa=SubpixelMorphologicalAntiAliasing`, `msaa=4`,
`colorSpace=Linear`; ошибок и исключений в логе нет; среднее время кадра 4,1–5,0 мс (200–241 FPS)
при 637 draw calls / 604 batches / 61 setPass; нажатие `G` (`Grip`) без наведённого механизма
не показывает поле-окантовку и не бросает исключений. Контрольные кадры `Docs/preview.png`,
`Docs/preview_bench.png`, `Docs/preview_ui.png` пересняты через `ScenePreview` с постобработкой,
SMAA и MSAA 4x.

Контрольные кадры (запускать без `-nographics`, иначе RenderTexture не создаётся):

```powershell
Unity.exe -batchmode -quit -projectPath "C:\...\VR_Workshop" `
  -executeMethod ScenePreview.Capture -logFile preview.log

Unity.exe -batchmode -quit -projectPath "C:\...\VR_Workshop" `
  -executeMethod ScenePreview.CaptureUi -logFile preview_ui.log
```

`ScenePreview.Capture` сохраняет общий вид сцены и крупный план верстака
(дополнительно в Temp пишутся виды левой и правой стены, рычагов и крана),
`ScenePreview.CaptureUi` — экран вопроса с реальными текстами на расстоянии 1,5 м.
Оба рендерят кадр с теми же настройками, что и камера игрока: HDR-постобработка (ACES/Bloom),
SMAA High и MSAA 4x, поэтому контрольные кадры в `Docs/preview*.png` показывают итоговую
картинку игры.
Последняя проверка после замены робота и добавления видео: 4 сцены, 0 ошибок и 0 предупреждений,
в каждой сцене 304 коллайдера (275 из них `MeshCollider`). Ролик проверяется в Play Mode без
`-nographics` (в `-nographics` `VideoPlayer` не выводит кадры): после выбора режима он играет
в `RenderTexture`, кнопка «Пропустить» нажимается через `EventSystem`/`GraphicRaycaster`,
после чего стартует S01; `Animator` робота без Avatar (Generic) проигрывает `Idle` и реакции,
эмоции экрана меняются (`Neutral` → `Happy`/`Angry`/`Curious`). Копии контрольных кадров лежат
в репозитории.

Проверка после исправлений (Play Mode в batchmode, VR-режим с симулятором, 38 проверок): `Button_VR`
включает режим VR и `XR Device Simulator` (в редакторе без гарнитуры), модальность активирует оба
`NearFarInteractor`; луч правого контроллера наводится на `ui_video_skip` и курком (`Trigger` = ЛКМ,
`UI Press`) нажимает «Пропустить» — стартует S01; в S01 звучат только `S01_L01` и `S01_L02`, затем
луч наводится на `item_load` (слой `Items`) и `Trigger` захватывает груз — `InteractionRelay` шлёт
`Grabbed`, звучит `S01_L03`. При попытке унести груз дальше его цель обрезается полем
(`FieldClampGrabTransformer`: смещение осталось 0,28 м, позиция внутри `WorldFieldBounds`), после
отпускания груз вернулся ровно в исходную точку, сценарий перешёл на S02. Для `item_lever_near`:
`Grip` (G) без курка предмет не берёт, но показывает поле-окантовку только `socket_slot_1`
(подпись на месте), после отпускания Grip поле скрывается; `Trigger` берёт рычаг, отпущенный в
воздухе — плавно возвращается на место (расстояние 0,000); удерживая его над гнездом и отпустив
курок, рычаг остаётся в `socket_slot_1` (`SocketPlaced`), поле занятого гнезда скрыто; повторный
захват курком вынимает его (`SocketRemoved`), а отпущенный — возвращается на место.
Распознавание речи по пересобранным клипам подтверждает: `AV_S04_L02` заканчивается без «Да»,
`AV_S04_OK` начинается с «Да, нужно сочетать рычаг и блоки…», `AV_S06_L01` — без «Помните»,
`AV_S06_L02` начинается с «Помните: усилие, путь и скорость связаны».

![Общий вид мастерской](Docs/preview.png)

![Крупный план верстака и текстур](Docs/preview_bench.png)

![Экран вопроса](Docs/preview_ui.png)

![Робот-помощник из NeuroBots_1 в мастерской](Docs/preview_robot.png)

![Обучающий ролик после выбора режима](Docs/preview_video.png)

## 9. Соответствие приёмке этапов 2–5

### Этап 2 — каркас
- [x] `LineLibrary`, `StageData`, `StageManager`, `AssistantController`, `Billboard`,
      `HighlightRegistry`, `HighlightTarget`, `StageManagerEditor`.
- [x] Данные `Lines_09`, `Stage_S01…S06`.
- [x] Префаб помощника: модель робота `SM_AssistantRobot` с зацикленной анимацией `idle`, субтитры и озвучка реплик.
- [x] Подсветка по ID и снятие при выходе из этапа.
- [x] Свет в корневом `LevelLighting`, неподвижная геометрия помечена Static.
- [x] Сценарий проходится по кнопке, этапы переключает только `StageManager`.

### Этап 3 — взаимодействия
- [x] XR Origin с телепортом, snap turn, тегом `MainCamera`, haptic-плеером.
- [x] XR Plug-in Management и OpenXR настроены (`XrProjectSetup.Apply()`): OpenXR loader для Standalone
      и профили контроллеров; `NearFarInteractor` видит слой `Items` дальним и ближним захватом,
      UI нажимается триггером (`UI Press`); симулятор включается только в редакторе без гарнитуры.
- [x] `InteractionEvent`, `InteractionBus`, `Haptics`, `InteractionRelay`, `ReturnToHome`.
- [x] Взаимодействия на курке (`Trigger`; в XR Device Simulator — ЛКМ); `Grip` (G) показывает
      поле-окантовку подходящего свободного гнезда (`PlacementFieldController` + `PlacementField`).
- [x] Отпущенный вне гнезда предмет плавно возвращается на место; груз `item_load` ограничен
      полем «ПОЛЕ ГРУЗА» (`FieldClampGrabTransformer`) и не выносится с арены.
- [x] `FilteredSocket` + `SocketRelay` для трёх слотов.
- [x] `ToggleInteractable` для кнопки «Испытание».
- [x] Объекты `item_load`, `item_lever_near/far`, `item_gear_small_big/big_small`, `item_pulley_2`.
- [x] Слоты `socket_slot_1..3`, кнопка `btn_test`.
- [x] Все действия приходят в `StageManager` с ID.
- [x] Таблица взаимодействий `Docs/interactions.md` совпадает со сценой.

### Этап 4 — механика
- [x] `Outcome`, `RuleTable`, `OutcomePlayer`, `JournalService`, `AttemptStats`, `EffectRegistry`.
- [x] `MechanismPart`, `LiftTask`, `MechanismData`, `PartHolder`, `LoadMover`, `LiftMechanic`.
- [x] Правила `Rules_S02`, `Rules_S03`, `Rules_Lift`, `Rules_S06`.
- [x] Индикаторы усилия/пути/скорости, груз, платформа, эффекты успеха/ошибки.
- [x] Вибрация на исход; реплики озвучены, фоновая музыка играет постоянно (см. раздел 7.1).

### Этап 5 — интерфейс
- [x] Один `EventSystem` с `XRUIInputModule`, `TrackedDeviceGraphicRaycaster` на всех Canvas.
- [x] Canvas в World Space, масштаб `0.001`, `Screen_Base` — 1000 × 600, Blocking Mask = All.
- [x] `UIScreen`, `ScreenPlacer`.
- [x] Экраны: вопрос, журнал, панель значений, итог.
- [x] Префабы `Screen_Base`, `Button_Option`, `Panel_Value`, `Screen_Question`,
      `Screen_Journal`, `Screen_Result`, `Screen_Indicator` в `Prefabs/UI`.
- [x] Журнал и схема размещены на левой стене, индикаторы — над верстаком,
      экран вопроса и итог появляются перед игроком через `ScreenPlacer`.
- [x] Заголовки 48–58 px, основной текст 36 px и больше, кнопки высотой 100–120 px.
- [x] Вопросы и итог читаются из ассетов.
- [x] Кнопки нажимаются лучом (`Enable UI Interaction` включён на обоих лучах).
- [x] Кириллический TMP-шрифт `FA_UI` / `FA_Title`.
- [x] Журнал, три индикатора, схема принципа, вопрос-гипотеза, итоговый экран.

### Доработки: робот, озвучка, музыка
- [x] 26 реплик озвучены: клипы `AV_<ID>.wav` назначены в `Lines_09`, текст и голос идут
      одновременно, следующая реплика ждёт окончания озвучки.
- [x] Фоновая композиция `AV_Music_Workshop.mp3` играет по кругу, тихо (0,16) и приглушённо
      (`AudioLowPassFilter`, 1000 Гц).

### Доработки: робот из NeuroBots_1 и обучающий ролик
- [x] Модель помощника заменена на `SM_AssistantRobot.fbx` (Neuro_Guide) из `NeuroBots_1.unitypackage`;
      текстуры стиля Aqua Laboratory, материал `M_AssistantRobot` с синим оттенком и свечением.
- [x] Статичная (idle) анимация `Anim_Idle_1` зациклена, добавлены подходящие реакции из того же
      пакета: `Yes`, `No`, `Thinking`, `Curious`, `Surprised`, `Delight`, `Laugh` с триггерами в
      `AC_AssistantRobot.controller`; робот реагирует на успех, ошибку и ключевые реплики.
- [x] Экран лица `Monitor_low` использует шейдер `Neuro/Animated Screen` и атлас эмоций 4×4;
      эмоции меняются вместе с состояниями анимации (`NeuroScreenEmotion` + `NeuroAnimationEmotion`).
- [x] Обучающий ролик `AV_Onboarding.webm` из `sampleproject-main` вставлен после выбора режима
      «с компьютера / с очков»: `Screen_Video` с `VideoPlayer` → `RenderTexture`, кнопка
      «Пропустить», автозапуск S01 по окончании ролика; работает лучом и мышью.

## 10. Отладочные инструменты

- `Tools → VR Workshop → Build All` — полная пересборка контента.
- `Tools → VR Workshop → Setup XR (OpenXR)` — повторно применить настройку XR Plug-in Management/OpenXR
  (вызывается и из `BuildAll`).
- `Tools → VR Workshop → Apply Graphics Quality` — повторно применить настройки графики
  (URP MSAA/SMAA/тени, пост-профиль `VP_WorkshopPost`, QualitySettings, анизотропия и normal-карты;
  вызывается и из `BuildAll`).
- `Tools → VR Workshop → Validate Main Scenes` — проверка сцен.
- Компонент `StageManager` в инспекторе: кнопки перехода на S01…S06, повтор, сброс.
- Клавиши `N` / `B` / `F5` в Play Mode.
- `ScenePreview.Capture` — общий контрольный кадр в `workshop_preview.png` (редактор).
- `ScenePreview.CaptureUi` — кадр экрана вопроса в `workshop_ui_preview.png` (редактор).

## 11. Репозиторий

- Ветка `main`, теги `stage-2`, `stage-3`, `stage-4`, `stage-5`.
- Теги указывают на финальный срез; для поэтапной проверки в репозитории лежат
  четыре сцены `Main_Stage2…Main_Stage5`.
- `.gitignore` исключает `Library`, `Temp`, `Logs`, `UserSettings` и сгенерированные
  IDE-файлы. В репозиторий входят `Assets`, `Packages`, `ProjectSettings`, `Docs`.

## 12. Известные ограничения

- Звуковые эффекты `SFX_*` не приложены (папка `Audio/SFX` пуста); реплики робота и фоновая
  музыка озвучены (см. раздел 7.1).
- Детали собраны из примитивов и импортированных моделей: `item_load` использует
  `woodbox.fbx`, рычаги — `lever.fbx`, окружение — `workshop.fbx`, кран —
  `manipulator.fbx`, бухта каната — `Real Rope.fbx`. Логика не зависит от визуала,
  префабы `SM_*` можно заменить без правки механики.
- Из `workshop1.unitypackage` используются перечисленные модели и их текстуры;
  `OriginalSampleScene.unity` оставлена как исходный референс. Неиспользуемые
  материалы `M_Floor`, `M_Wall`, `M_Metal_Textured` удалены. XRI-сэмплы остаются
  в стандартной `Assets/Samples` (их создаёт Package Manager).
- Обучающий ролик взят из `sampleproject-main` как есть: он на английском языке (надписи
  «Pinch to grab virtual objects near & far» и т.п.), 22,5 с, без звуковой дорожки; другого
  обучающего видео в исходном архиве нет. Субтитры/озвучка на русском остаются у реплик робота.
- В `Questions_09` три варианта ответа; четвёртый слот `Button_Option` в префабе
  есть, но скрывается в runtime, пока в ассете меньше четырёх вариантов.
- Экраны — отдельные префабы по композиции `Screen_Base`, не Unity prefab variants.
- Сценарий ограничен этапами 2–5; ТЗ этапов 6–7 в исходных материалах отсутствует.
- XR настроен для Standalone (Windows): OpenXR loader и профили контроллеров включены для
  `BuildTargetGroup.Standalone`; отдельные Android-настройки OpenXR не добавлялись.
- Проверка VR-режима выполнена в редакторе с XR Device Simulator (симулированные `XRSimulatedController`
  и `TrackedPoseDriver`); в физической гарнитуре прогон не выполнялся.
