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

Сценарий начинается с S01 только после выбора режима. До этого `ScenarioControls` не переключает этапы.

### Режим ПК

| Действие | Клавиша |
| --- | --- |
| Движение | `WASD` |
| Бег | `Shift` |
| Прыжок | `Space` |
| Обзор | удерживать **ПКМ**, вести мышь |
| Взаимодействие | **ЛКМ** по детали, слоту, кнопке или ящику |
| Отпустить курсор | `Esc` |

ЛКМ по детали отправляет её в ближайший подходящий слот, ЛКМ по слоту вынимает деталь.
Кнопка «Испытание» нажимается кликом, ящик верстака открывается и закрывается кликом.
Окружение, верстак и ящики имеют коллайдеры, поэтому игрок не проходит сквозь них.

### VR-режим в редакторе

В режиме «3D с контроллерами» работает **XR Device Simulator** (клавиша `R` переключает режим мыши,
`\` — захват/освобождение курсора). Полная подсказка есть в панели симулятора в Play Mode.

| Действие | Клавиша |
| --- | --- |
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
- XR Plug-in Management **4.7.0**
- Input System, uGUI, TextMeshPro
- Render pipeline: **URP**

Сэмплы XRI лежат в `Assets/Samples/XR Interaction Toolkit/3.7.0`:
`Starter Assets` (XR Origin) и `XR Device Simulator`.

## 3. Управление в шлеме

- **Перемещение** — телепорт-луч (Starter Assets) или плавное перемещение, если включено в XR Origin.
- **Поворот** — snap turn на правом стике.
- **Взять предмет** — луч/захват контроллера, кнопка `Grip`.
- **Нажать кнопку или UI** — луч и `Trigger`.
- **Положить деталь в гнездо** — отпустить её над слотом `socket_slot_1..3`.
- **Запустить испытание** — нажать кнопку `btn_test` перед верстаком.

Подсказки:

- Подсвеченные объекты — цель текущего этапа.
- Реплики помощника дублируются субтитрами над роботом и озвучиваются: голос идёт одновременно с текстом, а следующая реплика не появляется, пока не закончится записанная озвучка.
- На фоне постоянно играет тихая приглушённая музыка (Low Pass, громкость 0,16, зациклено).
- Журнал и схема — на левой стене, индикаторы — над верстаком.

## 4. Сценарий

| Этап | Что происходит | Условие перехода |
| --- | --- | --- |
| **S01. Знакомство** | Помощник объясняет задачу; игрок берёт груз руками и убеждается, что он слишком тяжёл | Захват `item_load` |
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
                    SM_AssistantRobot.fbx (модель робота с анимациями),
                    AC_AssistantRobot.controller (зацикленный idle)
      Textures/Assistant/
                    T_AssistantRobot_BaseColor/Normal/Metallic/Roughness,
                    T_AssistantRobot_MetallicSmoothness
    Materials Library/
      M_*           Wood, Metal, Accent, Danger, Button, Highlight, а также
                    текстурированные M_Wood_Textured, M_Crate, M_Gear, M_Lever,
                    M_Rope, M_Ceiling, M_AssistantRobot
    External Assets/
      Workshop1/    workshop.fbx, lever.fbx, woodbox.fbx, manipulator.fbx,
                    Real Rope.fbx, их текстуры и OriginalSampleScene.unity
    Audio/
      Voices/       AV_Robot_Full.mp3 (полная запись) и нарезанные реплики
                    AV_S01_L01.wav … AV_S06_END.wav
      Music/        AV_Music_Workshop.mp3 — тихий зацикленный фон
      SFX/          эффекты исходов
    Data/
      Lines/        Lines_09 — все реплики помощника
      Stages/       Stage_S01…S06
      Parts/        Part_LeverNear, Part_LeverFar, Part_GearSmallBig, …
      Tasks/        Task_S01_Heavy, Task_S02_Lever, Task_S03_Gears, …
      Rules/        Rules_S02, Rules_S03, Rules_Lift, Rules_S06
      Questions/    Questions_09
      Results/      Result_09
    Prefabs/
      Assistant/    Assistant
      Interactables/SM_ItemLeverNear, SM_ItemLeverFar, SM_ItemGearSmallBig,
                    SM_ItemGearBigSmall, SM_ItemPulley2, SM_ItemLoad
      UI/           Screen_Base, Button_Option, Panel_Value, Screen_Indicator,
                    Screen_Journal, Screen_Question, Screen_Result
    Scenes/         Main_Stage2…Main_Stage5
    Scripts/
      Core/         StageManager, StageData, StageFlow, ScenarioControls, LineLibrary
      Assistant/    AssistantController, Billboard
      Audio/        BackgroundMusic (тихий зацикленный фон с Low Pass)
      Highlight/    HighlightRegistry, HighlightTarget
      Interaction/  InteractionBus/Event/Relay, FilteredSocket, SocketRelay,
                    SlidingDrawer, ReturnToHome, ToggleInteractable, Haptics
      Mechanics/    LiftMechanic, LoadMover, GearSpinner, MechanismAnimator,
                    MechanismData, OutcomePlayer, JournalService, …
      Player/       GameModeController, DesktopPlayerController, DesktopInteractor
      UI/           UIScreen, ScreenPlacer, QuestionScreen, JournalScreen, ResultScreen, …
      Editor/       WorkshopBuilder, BuilderPaths, ProjectDataBuilder, ProjectValidator,
                    AssistantAssets, ImportedAssetInspector, ImportedPreview, ScenePreview,
                    StageManagerEditor
  Samples/XR Interaction Toolkit/3.7.0/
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
  и `DesktopInteractor`. В VR-режиме оставляет XR-контроллеры и симулятор.
- `DesktopPlayerController` — ходьба от первого лица на `CharacterController` из XR Origin:
  `WASD`, `Shift`, `Space`, обзор по ПКМ, `Esc` для курсора.
- `DesktopInteractor` — клики мышью по мировым объектам: деталь отправляется в ближайший
  подходящий `FilteredSocket`, слот вынимает деталь, кнопки и выдвижные ящики срабатывают по ЛКМ.
- `SlidingDrawer` — плавное открытие/закрытие ящика верстака; внутри лежат инструменты и детали.
- `GearSpinner` / `MechanismAnimator` — вращение шестерён и шкива во время испытания;
  направление и скорость зависят от передаточного отношения и исхода.
- `AssistantController` — проигрывает реплики из `LineLibrary`, показывает субтитры, умеет `IsBusy`.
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

### 7.1. Робот, озвучка и фоновый трек

- **Модель робота** — `Art/Models/Assistant/SM_AssistantRobot.fbx` (модель и текстуры из `stylized-robot-low-poly-game-ready`). Материал `M_AssistantRobot` использует BaseColor, Normal и собранную из Metallic + Roughness карту MetallicSmoothness.
- **Анимация** — клип `Armature|idol` зациклен (`loopTime` + `loopPose`) через контроллер `AC_AssistantRobot.controller`; `Animator` стоит на модели внутри префаба `Assistant`.
- **Озвучка** — полная запись `Audio/Voices/AV_Robot_Full.mp3` нарезается в `AV_<ID>.wav` (по одному клипу на реплику) скриптом `AssistantAssets.PrepareVoiceClips()`. Границы реплик заданы в `AssistantAssets.VoiceSpecs`; при замене записи удалите сгенерированные `AV_S*.wav` и `Library/AssistantVoiceSegments.txt`, затем пересоберите проект (`Tools/VR Workshop/Build All`). `ProjectDataBuilder` подставляет клипы в `Lines_09.asset`.
- **Синхронизация** — `AssistantController` показывает текст и запускает клип одновременно, затем ждёт окончания клипа (и паузы `pauseAfter`), и только после этого появляется следующая реплика.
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

Валидатор, помимо ссылок, UI и механик, проверяет Animator робота с зацикленным клипом,
наличие озвучки у всех 26 реплик, а также фоновую музыку (loop, громкость не выше 0,25,
Low Pass не выше 1500 Гц).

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
Последняя проверка build45 + validate45: 4 сцены, 0 ошибок и 0 предупреждений,
в каждой сцене 304 коллайдера (275 из них `MeshCollider`). Контрольные кадры сняты без
красного тонирования (в `CaptureUi` включён только Canvas вопроса). Копии кадров лежат
в репозитории.

![Общий вид мастерской](Docs/preview.png)

![Крупный план верстака и текстур](Docs/preview_bench.png)

![Экран вопроса](Docs/preview_ui.png)

![Робот-помощник в мастерской](Docs/preview_robot.png)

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
- [x] `InteractionEvent`, `InteractionBus`, `Haptics`, `InteractionRelay`, `ReturnToHome`.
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
- [x] Модель помощника заменена на `SM_AssistantRobot.fbx` из `stylized-robot-low-poly-game-ready`;
      применены текстуры BaseColor / Normal / Metallic / Roughness, материал `M_AssistantRobot`.
- [x] Встроенная анимация `Armature|idol` зациклена через `AC_AssistantRobot.controller`.
- [x] 26 реплик озвучены: клипы `AV_<ID>.wav` назначены в `Lines_09`, текст и голос идут
      одновременно, следующая реплика ждёт окончания озвучки.
- [x] Фоновая композиция `AV_Music_Workshop.mp3` играет по кругу, тихо (0,16) и приглушённо
      (`AudioLowPassFilter`, 1000 Гц).

## 10. Отладочные инструменты

- `Tools → VR Workshop → Build All` — полная пересборка контента.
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
- В `Questions_09` три варианта ответа; четвёртый слот `Button_Option` в префабе
  есть, но скрывается в runtime, пока в ассете меньше четырёх вариантов.
- Экраны — отдельные префабы по композиции `Screen_Base`, не Unity prefab variants.
- Сценарий ограничен этапами 2–5; ТЗ этапов 6–7 в исходных материалах отсутствует.
