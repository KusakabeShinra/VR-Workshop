using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class ProjectDataBuilder
{
    public static LineLibrary LineLibrary { get; private set; }
    public static StageData[] Stages { get; private set; }
    public static MechanismPart LeverNear { get; private set; }
    public static MechanismPart LeverFar { get; private set; }
    public static MechanismPart GearSmallBig { get; private set; }
    public static MechanismPart GearBigSmall { get; private set; }
    public static MechanismPart Pulley2 { get; private set; }
    public static LiftTask TaskHeavy { get; private set; }
    public static LiftTask TaskLever { get; private set; }
    public static LiftTask TaskGears { get; private set; }
    public static LiftTask TaskPulley { get; private set; }
    public static LiftTask TaskMain { get; private set; }
    public static LiftTask TaskTransfer { get; private set; }
    public static RuleTable RulesLift { get; private set; }
    public static RuleTable RulesS02 { get; private set; }
    public static RuleTable RulesS03 { get; private set; }
    public static RuleTable RulesS06 { get; private set; }
    public static QuestionSet Questions { get; private set; }
    public static ResultData Result { get; private set; }

    public static void Build()
    {
        BuilderPaths.EnsureAllFolders();
        CreateLines();
        CreateStages();
        CreateParts();
        CreateTasks();
        CreateRules();
        CreateQuestions();
        CreateResult();
        AssetDatabase.SaveAssets();
    }

    private static T GetOrCreate<T>(string path) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
        }
        return asset;
    }

    private static void CreateLines()
    {
        LineLibrary = GetOrCreate<LineLibrary>(BuilderPaths.Data + "/Lines/Lines_09.asset");
        var lines = new List<LineEntry>
        {
            Line("S01_L01", "Добро пожаловать в инженерную мастерскую. Нам нужно поднять тяжёлый груз на платформу."),
            Line("S01_L02", "Сначала попробуйте поднять груз руками. Возьмите его за ручки."),
            Line("S01_L03", "Груз слишком тяжёлый. Человеку не хватит силы, поэтому нужен механизм."),
            Line("S01_OK", "Верно: без механизма груз не поднять."),
            Line("S01_FAIL", "Попробуйте ещё раз: сила рук ограничена."),

            Line("S02_L01", "Первый опыт — рычаг. Поставьте один из рычагов в слот и нажмите «Испытание»."),
            Line("S02_L02", "Сравните два рычага: чем ближе опора к грузу, тем меньше усилие, но больше путь руки."),
            Line("S02_OK", "Отлично. Рычаг с опорой ближе к грузу уменьшает требуемое усилие."),
            Line("S02_FAIL", "Подъём не удался. Проверьте, какой рычаг установлен, и сравните индикаторы."),

            Line("S03_L01", "Теперь шестерни и блоки. Установите пару шестерён или схему блоков и запустите испытание."),
            Line("S03_L02", "Шестерни меняют скорость и направление, а блоки уменьшают усилие, увеличивая путь."),
            Line("S03_OK", "Верно. Механизм не создаёт энергию: выигрыш в силе оплачивается путём."),
            Line("S03_FAIL", "Проверьте деталь в слоте. Слот принимает только свой вид механизма."),

            Line("S04_L01", "Посмотрите на схему принципа: слева усилие руки, справа груз."),
            Line("S04_L02", "Сформулируйте гипотезу: какое сочетание механизмов поднимет тяжёлый груз без опасного ускорения?"),
            Line("S04_OK", "Да. Нужно сочетать рычаг и блоки: усилие остаётся допустимым, а путь — реальным."),
            Line("S04_FAIL", "Не совсем. Учитывайте одновременно усилие, путь и скорость."),

            Line("S05_L01", "Основная задача. Соберите механизм из деталей: усилия должно хватить, а путь руки — остаться в пределах."),
            Line("S05_L02", "Одной детали недостаточно, а слишком много деталей увеличат путь. Проверьте индикаторы перед запуском."),
            Line("S05_OK", "Груз на платформе. Механизм подобран верно."),
            Line("S05_FAIL", "Подъём не удался. Посмотрите, какой параметр вышел за предел, и замените деталь."),

            Line("S06_L01", "Перенос знания. Условия изменились: подберите механизм снова."),
            Line("S06_L02", "Помните: усилие, путь и скорость связаны."),
            Line("S06_OK", "Задание выполнено. Вы научились подбирать механизм под задачу."),
            Line("S06_FAIL", "Проверьте расчёт и попробуйте другое сочетание."),
            Line("S06_END", "Сценарий завершён. Вы можете повторить опыт или перейти к следующей задаче.")
        };

        LineLibrary.SetLines(lines);
        EditorUtility.SetDirty(LineLibrary);
    }

    private static LineEntry Line(string id, string text) => new()
    {
        id = id,
        text = text,
        audio = AssetDatabase.LoadAssetAtPath<AudioClip>(
            BuilderPaths.Ress + "/Audio/Voices/AV_" + id + ".wav"),
        pauseAfter = 0.35f
    };

    private static void CreateStages()
    {
        Stages = new[]
        {
            Stage("S01", "Знакомство с задачей", new[] { "S01_L01", "S01_L02", "S01_L03" },
                new[] { "hl_item_load" }),
            Stage("S02", "Опыт с рычагом", new[] { "S02_L01", "S02_L02" },
                new[] { "hl_item_lever_near", "hl_item_lever_far", "hl_socket_slot_1", "hl_btn_test",
                        "hl_indicator" }),
            Stage("S03", "Опыт с шестернями и блоками", new[] { "S03_L01", "S03_L02" },
                new[] { "hl_item_gear_small_big", "hl_item_gear_big_small", "hl_item_pulley_2",
                        "hl_socket_slot_2", "hl_socket_slot_3", "hl_btn_test", "hl_indicator" }),
            Stage("S04", "Объяснение принципа", new[] { "S04_L01", "S04_L02" },
                new[] { "hl_scheme" }),
            Stage("S05", "Сборка подъёмного механизма", new[] { "S05_L01", "S05_L02" },
                new[] { "hl_socket_slot_1", "hl_socket_slot_2", "hl_socket_slot_3", "hl_btn_test",
                        "hl_indicator" }),
            Stage("S06", "Перенос знания", new[] { "S06_L01", "S06_L02" },
                new[] { "hl_socket_slot_1", "hl_socket_slot_2", "hl_socket_slot_3", "hl_btn_test",
                        "hl_indicator" })
        };
    }

    private static StageData Stage(string id, string title, string[] lines, string[] highlights)
    {
        var stage = GetOrCreate<StageData>(BuilderPaths.Data + "/Stages/Stage_" + id + ".asset");
        stage.stageId = id;
        stage.title = title;
        stage.entryLineIds = lines;
        stage.highlightIds = highlights;
        EditorUtility.SetDirty(stage);
        return stage;
    }

    private static void CreateParts()
    {
        LeverNear = Part("Part_LeverNear", "lever_near", "Рычаг, опора ближе к грузу", 0.5f);
        LeverFar = Part("Part_LeverFar", "lever_far", "Рычаг, опора дальше от груза", 2f);
        GearSmallBig = Part("Part_GearSmallBig", "gear_small_big", "Пара шестерён, ведущая меньше", 0.5f);
        GearBigSmall = Part("Part_GearBigSmall", "gear_big_small", "Пара шестерён, ведущая больше", 2f);
        Pulley2 = Part("Part_Pulley2", "pulley_2", "Блок с двумя несущими участками", 0.5f);
    }

    private static MechanismPart Part(string fileName, string id, string displayName, float multiplier)
    {
        var part = GetOrCreate<MechanismPart>(BuilderPaths.Data + "/Parts/" + fileName + ".asset");
        part.partId = id;
        part.displayName = displayName;
        part.effortMultiplier = multiplier;
        EditorUtility.SetDirty(part);
        return part;
    }

    private static void CreateTasks()
    {
        TaskHeavy = Task("Task_S01_Heavy", "s01_heavy", 100f, 2f, 300f, 0.5f, 0.4f, 10f);
        TaskLever = Task("Task_S02_Lever", "s02_lever", 50f, 2f, 300f, 0.5f, 0.5f, 5f);
        TaskGears = Task("Task_S03_Gears", "s03_gears", 50f, 2f, 1200f, 0.5f, 0.5f, 5f);
        TaskPulley = Task("Task_S03_Pulley", "s03_pulley", 50f, 2f, 1200f, 0.5f, 0.5f, 5f);
        TaskMain = Task("Task_S05_Main", "s05_main", 100f, 2f, 300f, 0.5f, 0.4f, 10f);
        TaskTransfer = Task("Task_S06_Transfer", "s06_transfer", 50f, 2f, 3000f, 0.5f, 1.2f, 3f);
    }

    private static LiftTask Task(string fileName, string id, float mass, float height, float maxEffort,
        float handSpeed, float maxLoadSpeed, float maxHandPath)
    {
        var task = GetOrCreate<LiftTask>(BuilderPaths.Data + "/Tasks/" + fileName + ".asset");
        task.taskId = id;
        task.loadMass = mass;
        task.height = height;
        task.maxEffort = maxEffort;
        task.handSpeed = handSpeed;
        task.maxLoadSpeed = maxLoadSpeed;
        task.maxHandPath = maxHandPath;
        EditorUtility.SetDirty(task);
        return task;
    }

    private static void CreateRules()
    {
        RulesS02 = BuildRules("Rules_S02", "S02");
        RulesS03 = BuildRules("Rules_S03", "S03");
        RulesLift = BuildRules("Rules_Lift", "S05");
        RulesS06 = BuildRules("Rules_S06", "S06");
    }

    private static RuleTable BuildRules(string fileName, string prefix)
    {
        var table = GetOrCreate<RuleTable>(BuilderPaths.Data + "/Rules/" + fileName + ".asset");
        string ok = prefix + "_OK";
        string fail = prefix + "_FAIL";
        var rows = new List<RuleTable.Row>
        {
            Rule("ok", OutcomeKind.Correct, ok, "effect_success",
                "Подъём выполнен: груз на платформе."),
            Rule("too_heavy", OutcomeKind.Wrong, fail, "effect_failure",
                "Груз не поднялся: требуется слишком большое усилие."),
            Rule("too_fast", OutcomeKind.Wrong, fail, "effect_danger",
                "Подъём остановлен: опасная скорость груза."),
            Rule("too_far", OutcomeKind.Wrong, fail, "effect_failure",
                "Груз не достиг платформы: не хватает хода механизма.")
        };

        var fallback = new Outcome
        {
            kind = OutcomeKind.Wrong,
            lineId = fail,
            effectId = "effect_failure",
            journalText = "Неизвестная комбинация деталей."
        };
        table.SetRows(rows, fallback);
        EditorUtility.SetDirty(table);
        return table;
    }

    private static RuleTable.Row Rule(string key, OutcomeKind kind, string lineId, string effectId, string journal)
        => new()
        {
            a = "lift",
            b = key,
            outcome = new Outcome
            {
                kind = kind,
                lineId = lineId,
                effectId = effectId,
                journalText = journal
            }
        };

    private static void CreateQuestions()
    {
        Questions = GetOrCreate<QuestionSet>(BuilderPaths.Data + "/Questions/Questions_09.asset");
        var question = new QuestionData
        {
            id = "S04_Q1",
            prompt = "Какое сочетание механизмов позволит поднять тяжёлый груз с приемлемым усилием, не создавая опасного ускорения?",
            correctLineId = "S04_OK",
            wrongLineId = "S04_FAIL",
            explanation = "Нужно сочетать механизмы: выигрыш в силе всегда увеличивает путь."
        };
        question.options = new List<AnswerOption>
        {
            new()
            {
                text = "Рычаг с опорой ближе к грузу и блок с двумя несущими участками",
                correct = true,
                feedback = "Верно: усилие уменьшается, а путь остаётся в допустимых пределах.",
                lineId = "S04_OK"
            },
            new()
            {
                text = "Только рычаг с опорой дальше от груза",
                correct = false,
                feedback = "Усилие возрастёт, груз останется на месте.",
                lineId = "S04_FAIL"
            },
            new()
            {
                text = "Только пара шестерён с большой ведущей шестернёй",
                correct = false,
                feedback = "Скорость груза станет опасной.",
                lineId = "S04_FAIL"
            }
        };
        Questions.SetQuestions(new[] { question });
        EditorUtility.SetDirty(Questions);
    }

    private static void CreateResult()
    {
        Result = GetOrCreate<ResultData>(BuilderPaths.Data + "/Results/Result_09.asset");
        Result.title = "Задание выполнено";
        Result.subtitle = "Инженерный механизм собран, груз поднят на платформу.";
        Result.showStats = true;
        EditorUtility.SetDirty(Result);
    }
}
