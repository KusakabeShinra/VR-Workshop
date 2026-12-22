# Таблица взаимодействий — «Инженерная мастерская» (группа 09)

Документ относится к сцене
`Assets/Tours/Tour_ENDI_EngineeringWorkshop/Ress/Scenes/Main_Stage5.unity`
(и её копиям `Main_Stage2…4`). Все ID совпадают с полями `Object Id`
компонента `InteractionRelay` и `Socket Id` компонента `SocketRelay`.

## 1. Как читать таблицу

| Столбец | Что в нём |
| --- | --- |
| **ID** | Идентификатор объекта в шине `InteractionBus` |
| **Объект** | Что это в сцене |
| **Как взаимодействует** | Взять, поставить в гнездо, нажать, только показать |
| **Компоненты** | Что стоит на объекте |
| **Куда / с чем** | Гнездо, кнопка, механика |
| **События** | Что уходит в `InteractionBus` |
| **Этапы** | В каких этапах сценария объект участвует |

Шина событий — `InteractionBus.Raise(...)`. Все события получает
`StageManager` и пишет в лог строку `[StageManager] S0X: <событие>`.
Механики (`LiftMechanic`, `StageFlow`) подписываются на те же события.

## 2. Соглашение об ID

| Что | Формат | Примеры в проекте |
| --- | --- | --- |
| Берущийся предмет | `item_` + имя | `item_load`, `item_lever_near` |
| Гнездо | `socket_` + имя | `socket_slot_1` |
| Кнопка в мире | `btn_` + имя | `btn_test` |
| Кнопка на экране | `ui_` + имя | `ui_option_a`, `ui_continue` |
| ID подсветки | `hl_` + ID объекта | `hl_item_load`, `hl_socket_slot_1` |
| Только оформление | без ID | стены, верстак, платформа |

`hl_*` — внутренние ID `HighlightTarget`/`HighlightRegistry`; в `InteractionBus`
они не отправляются. ID `item_*`, `socket_*`, `btn_test` зафиксированы
требованиями этапа 3, поэтому сохраняются в нижнем регистре, хотя объекты
сцены названы в UpperCamelCase по ТЗ оформления.

## 3. События

| Событие | Когда возникает | Кто отправляет | Кто обрабатывает |
| --- | --- | --- | --- |
| `Grabbed` | Игрок взял предмет курком (`Trigger`) | `InteractionRelay` на `XRGrabInteractable` | `StageManager`, `StageFlow` (S01) |
| `Released` | Игрок отпустил предмет вне гнезда — предмет плавно возвращается на место (`ReturnToHome`) | `InteractionRelay` | `StageManager` |
| `Activated` | Курок у предмета в руке (курок же — `Select`; механиками событие не используется) | `InteractionRelay` | `StageManager` |
| `Pressed` | Нажата курком кнопка в мире или кнопка UI | `InteractionRelay` / `UIButtonRelay` | `StageManager`, `LiftMechanic` (`btn_test`) |
| `SocketPlaced` | Предмет встал в гнездо | `SocketRelay` | `StageManager`, `LiftMechanic` |
| `SocketRemoved` | Предмет вынут из гнезда | `SocketRelay` | `StageManager`, `LiftMechanic` |
| `SocketRejected` | В гнездо пытаются вставить предмет другого вида | `SocketRelay` | `StageManager` |

`InteractionRelay` игнорирует выбор предмета сокетом, чтобы не присылать
ложные `Grabbed`/`Released`; события гнезда приходят только от `SocketRelay`.
У `SocketRejected` есть пауза 1 с, чтобы не спамить вибрацией и логом.

Управление в VR: `Trigger` — выбор/захват/нажатие (в XR Device Simulator это ЛКМ);
`Grip` (G; в ПК/симуляторе — клавиша G) — только подсказка места установки: пока она
удерживается, `PlacementFieldController` включает `FilteredSocket.SetPlacementHint(true)`
у подходящего свободного гнезда для взятого или наведённого механизма (зелёная
рамка-окантовка с подписью «МЕСТО: …»). Предмет, отпущенный не в гнезде, через
`ReturnToHome` плавно возвращается на исходное место; в гнезде остаётся.

## 4. Интерактивные объекты сцены

| ID | Объект | Как взаимодействует | Компоненты | Куда / с чем | События | Этапы |
| --- | --- | --- | --- | --- | --- | --- |
| `item_load` | Тяжёлый груз у платформы (`LoadPlatform`) | Берётся курком, но ограничен полем «ПОЛЕ ГРУЗА»: можно лишь слегка сдвинуть/приподнять, вытащить или выкинуть нельзя; после отпускания возвращается на место | `XRGrabInteractable`, `FieldClampGrabTransformer`, `InteractionRelay`, `ReturnToHome`, `HighlightTarget` | Платформа `LoadPlatform`, поле `LoadField` | `Grabbed`, `Released` | S01 |
| `item_lever_near` | Рычаг, опора ближе к грузу | Берётся курком (`Trigger`) и ставится в гнездо; при удержании Grip (G) показывается поле-окантовка его гнезда; отпущенный мимо плавно возвращается на место | `XRGrabInteractable`, `PartHolder`, `InteractionRelay`, `ReturnToHome`, `HighlightTarget` | `socket_slot_1` | `Grabbed`, `Released`, `SocketPlaced`, `SocketRemoved` | S02, S05, S06 |
| `item_lever_far` | Рычаг, опора дальше от груза | То же | То же | `socket_slot_1` | То же | S02, S05, S06 |
| `item_gear_small_big` | Пара шестерён, ведущая меньше | То же | То же | `socket_slot_2` | То же | S03, S05, S06 |
| `item_gear_big_small` | Пара шестерён, ведущая больше | То же | То же | `socket_slot_2` | То же | S03, S05, S06 |
| `item_pulley_2` | Схема блоков с двумя несущими участками | То же | То же | `socket_slot_3` | То же | S03, S05, S06 |
| `socket_slot_1` | Гнездо рычагов | Принимает только рычаги | `FilteredSocket` (наследник `XRSocketInteractor`), `PlacementField` (поле-окантовка с подписью, скрыто до Grip), `SocketRelay`, `HighlightTarget` на площадке | `item_lever_near`, `item_lever_far` | `SocketPlaced`, `SocketRemoved`, `SocketRejected` | S02, S05, S06 |
| `socket_slot_2` | Гнездо шестерён | Принимает только пары шестерён | То же | `item_gear_small_big`, `item_gear_big_small` | То же | S03, S05, S06 |
| `socket_slot_3` | Гнездо блоков | Принимает только схемы блоков | То же | `item_pulley_2` | То же | S03, S05, S06 |
| `btn_test` | Кнопка «Испытание» перед верстаком | Нажимается курком (`Trigger`) / ЛКМ; колпачок наклоняется | `XRSimpleInteractable`, `InteractionRelay`, `ToggleInteractable`; `HighlightTarget` на основании (`hl_btn_test`) | Запускает `LiftMechanic` | `Pressed` | S02, S03, S05, S06 |
| `screen_indicator` | Экран с усилием, путём руки и скоростью груза | Только показывает; три `ValueDisplay` | `ValueDisplay` × 3, `TMP_Text` | `LiftMechanic`, `OutcomePlayer.Played` | нет | S01–S06 |
| `screen_journal` | Журнал наблюдений на левой стене | Читается, листается кнопками | `JournalScreen`, `TMP_Text` × 6 | `ui_journal_prev`, `ui_journal_next` | нет | S02–S06 |
| `screen_scheme` | Схема принципа на левой стене | Только показывает | `TMP_Text` (статичная панель) | — | нет | S04 (подсвечен), виден всегда |
| `screen_question` | Экран вопроса-гипотезы | Выбор варианта экранными кнопками | `QuestionScreen`, `ScreenPlacer`, `CanvasGroup`, 4 × `Button_Option` | `ui_option_a…d`, `ui_continue` | `Pressed` от кнопок | S04 |
| `screen_result` | Итоговый экран | Показывает результат и статистику | `ResultScreen`, `ScreenPlacer`, `CanvasGroup` | `ui_restart` | нет | S06 (по завершении) |
| `HUD_Stage` | Верхний HUD с номером и названием этапа | Только показывает | `TMP_Text` | `StageManager`/`ScenarioPresenter` | нет | S01–S06 |
| `Canvas_Subtitles` | Субтитры помощника | Только показывает | `TMP_Text`, `Billboard` | `AssistantController` | нет | S01–S06 |

Остальные объекты мастерской (импортированное окружение `workshop.fbx`, верстак,
платформа, лампы, шестерённая декорация и кран) не интерактивны и не имеют ID
в `InteractionBus`.

## 5. Кнопки на экранах

Экранные кнопки — это uGUI `Button`, а не XRI-интеракторы. Они не входят
в таблицу мировых предметов, но их ID также уходят в `InteractionBus`
через `UIButtonRelay` (событие `Pressed`), а сами экраны дополнительно
подписаны на `Button.onClick`.

| ID | Где | Компоненты | Что делает | Событие |
| --- | --- | --- | --- | --- |
| `ui_option_a` … `ui_option_d` | `Screen_Question` | `Button`, `UIButtonRelay` | Выбор варианта; `QuestionScreen` подсвечивает верный/неверный ответ | `Pressed` |
| `ui_continue` | `Screen_Question` | `Button`, `UIButtonRelay` | Закрывает вопрос и завершает этап S04 | `Pressed` |
| `ui_journal_prev` | `Screen_Journal` | `Button`, `UIButtonRelay` | Предыдущая страница журнала | `Pressed` |
| `ui_journal_next` | `Screen_Journal` | `Button`, `UIButtonRelay` | Следующая страница журнала | `Pressed` |
| `ui_restart` | `Screen_Result` | `Button` | Скрывает итог и вызывает `StageManager.Restart()` | нет (прямой `onClick`) |

Четвёртый слот `ui_option_d` существует в префабе всегда; если в ассете
вопроса меньше четырёх вариантов, лишняя кнопка скрывается в `QuestionScreen.Show`.

## 6. Что читает механика

`LiftMechanic` подписан на события `InteractionBus`:

- `SocketPlaced` / `SocketRemoved` — пересчитывает усилие, путь и скорость
  по деталям, которые сейчас стоят в `socket_slot_1…3`; значения берутся
  из `PartHolder.part.effortMultiplier`.
- `Pressed` с `objectId == "btn_test"` — запускает испытание: `LoadMover`
  двигает груз, `Rules_*` выбирает исход, `OutcomePlayer` проигрывает
  реплику/эффект/журнал/вибрацию.

`StageManager` только логирует события и передаёт их дальше; переход между
этапами выполняет `StageFlow`:

- S01 — по `Grabbed` предмета `item_load`;
- S02, S03, S05, S06 — по корректному исходу (`OutcomeKind.Correct`);
- S04 — по завершении вопроса (`QuestionRunner.Completed`).

| Этап | Задача | Правильный набор | Проверяемые пределы |
| --- | --- | --- | --- |
| S02 | Рычаг | `item_lever_near` (k = 0,5) | Усилие, путь |
| S03 | Шестерни/блоки | `item_gear_small_big` или `item_pulley_2` (k = 0,5) | Усилие, скорость, путь |
| S05 | Сборка | две детали с k = 0,5 | Усилие, путь; три детали дают `too_far` |
| S06 | Перенос | `item_lever_far` (k = 2) при новых условиях | Масса 50 кг, усилие 3000 Н, скорость 1,2 м/с, путь 3 м |

Правила проверяются по порядку: `too_heavy` → `too_fast` → `too_far` → `ok`.
Формулы: `F = m·g·k`, `s = h/k`, `v = v_руки·k`.

## 7. Цепочка для проверки по логу

Пример для S02 (точный формат `StageManager`):

```text
[StageManager] S02: взят предмет item_lever_near
[StageManager] S02: предмет item_lever_near в гнезде socket_slot_1
[StageManager] S02: нажато btn_test
[StageManager] S02: предмет item_lever_near вынут из гнезда socket_slot_1
[Journal] S02: Рычаг, опора ближе к грузу: усилие 490 Н, путь руки 4.0 м. ...
```

Числа в журнале зависят от задачи и коэффициента детали; проверяйте
их по индикатору и ассетам `Data/Tasks/*`.

## 8. Где менять

- Список допустимых ID гнезда — `WorkshopBuilder.CreateWorkbench`
  (`socket.SetAllowedIds(...)`) и подпись поля-окантовки (`hintLabel` в `CreateSocket`);
  после правки выполните **Tools → VR Workshop → Build All**.
- Привязки «выбор/нажатие на курок» — `Select`/`Select Value` карт `XRI Left/Right Interaction`
  в `XRI Default Input Actions.inputactions` (должны быть `{TriggerButton}`/`{Trigger}`);
  подсказка по Grip — `PlacementFieldController` (клавиша G и `GripButton` контроллеров).
- Поле груза — `LoadFieldOffset`/`LoadFieldHalfExtents` в `WorkshopBuilder.BuildLoadPrefab`
  (`FieldClampGrabTransformer`) и разметка `CreateLoadFieldMarker`.
- ID предмета/гнезда — `Configure(...)` в `WorkshopBuilder` и префабы
  `Prefabs/Interactables/SM_Item*.prefab`.
- Обработку событий — `StageManager.OnInteraction`, `LiftMechanic.Handle`,
  `StageFlow`.
- Проверка целостности — **Tools → VR Workshop → Validate Main Scenes**
  (`ProjectValidator.ValidateAll`).
