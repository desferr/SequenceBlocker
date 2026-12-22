using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Model.Frames;
using SequenceBlocker.Core.Services;
using static SequenceBlocker.Tests.Samples.SampleHelpers;

namespace SequenceBlocker.Tests.Samples;

internal static class StressDiagram
{
    public const int Width = 8;
    public const int Height = 66;

    public const int ExpectedFrameCount = 17;
    public const int ExpectedDeepestFrameLevel = 8;
    public const int ExpectedMaxActivityDepth = 8;
    public const int ExpectedOpenEndedArrows = 4;
    public const int ExpectedDepthIssues = 1;

    private const int Client = 0, Service = 1, Cache = 2, Db = 3, Queue = 4, Job = 5, External = 6;
    private const int Last = Height - 1;

    private const string VeryLongMethod =
        "оченьƒлинное»м€ћетода оторый¬ызывает—ам—еб€√лубоко и≈щЄќдин–азƒл€ѕроверкиѕереносаѕодписи—амовызова";

    private const string VeryLongCondition =
        "очень длинное условие первой ветки, которое заведомо не поместитс€ по ширине рамки alt " +
        "и поэтому об€зано быть обрезано многоточием в конце строки, а не вылезти за границы";

    public static Diagram Build()
    {
        var diagram = Diagram.CreateEmpty("—тресс-тест", Width, Height,
            " раевые случаи рендера: вложенность, длинные и пустые подписи, вис€чие стрелки.");
        var e = new DiagramEditor(diagram);

        BuildObjects(e);
        BuildClient(e);
        BuildService(e);
        BuildCache(e);
        BuildDatabase(e);
        BuildQueue(e);
        BuildJob(e);
        BuildExternal(e);
        BuildFrames(e);
        BuildMainFrame(diagram);

        return diagram;
    }

    private static void BuildObjects(DiagramEditor e)
    {
        Put(e, Client, 1, Lifeline.Start(new ObjectInfo(" лиент", "")));
        Put(e, Service, 1, Lifeline.Start(new ObjectInfo("—ервис", "svc")));
        Put(e, Cache, 1, Lifeline.Start(new ObjectInfo(" эш", "c")));
        Put(e, Db, 1, Lifeline.Start(new ObjectInfo("ќченьƒлинноеЌазвание лассаЅазыƒанных", "db")));
        Put(e, Queue, 1, Lifeline.Start(new ObjectInfo("ќчередь", "")));
        Put(e, External, 1, Lifeline.Start(new ObjectInfo("¬нешн€€—истема", "ext")));
    }

    private static void BuildClient(DiagramEditor e)
    {
        var messages = new Dictionary<int, Message[]>
        {
            [4] = [M(MessageType.ToRight, "запрос", "идентификатор", "токен", "параметры", "фильтры")],
            [26] = [M(MessageType.ToRight, "сквозной"), M(MessageType.FromRight, "итог")],
            [40] = [new Message(MessageType.InlineToRight, "ping", null, "флаг")],
            [55] = [M(MessageType.ToRight, "в никуда")],
            [61] = [M(MessageType.ToRight, "")],
            [62] = [new Message(MessageType.InlineToRight, "выполнить—ложнуюќперацию—Ќесколькимиѕараметрами", ["первый", "второй", "третий"], "ответ")],
            [64] = [new Message(MessageType.InlineFromRight)]
        };
        ActivityColumn(e, Client, 2, Last - 1, messages);
        Put(e, Client, Last, Lifeline.End());
    }

    private static void BuildService(DiagramEditor e)
    {
        var m = new Dictionary<int, Message[]>
        {
            [4] = [M(MessageType.FromLeft, "запрос", "идентификатор", "токен", "параметры", "фильтры")],

            [8] = [M(MessageType.ToRight, "рассчитатьƒоставку", "адрес")],
            [9] = [M(MessageType.AddDepth, "внутри")],
            [10] = [M(MessageType.RemoveDepth, "")],
            [12] = [M(MessageType.FromRight, "стоимость")],

            [14] = [M(MessageType.ToRight, "прочитать", "ключ"), M(MessageType.FromRight, "значение")],
            [15] = [M(MessageType.ToRight, "запрос Ѕазе", "sql"), M(MessageType.FromRight, "строки")],
            [16] = [M(MessageType.FromRight, "готово")],

            [24] = [M(MessageType.AddDepth, "пересекает границу сегмента alt")],
            [25] = [M(MessageType.RemoveDepth, "ок")],

            [29] = [M(MessageType.ToRight, "ссылка"), M(MessageType.FromRight, "итог")],

            [32] = [new Message(MessageType.Create)],

            [34] = [new Message(MessageType.InlineSelf, "проверить÷елостность", ["идентификатор", "режим"], "результатѕроверки")],

            [54] = [new Message(MessageType.InlineToRight, "записать", ["событие"], "лог")],

            [60] = [M(MessageType.AddDepth, "вложенный")],
            [61] = [M(MessageType.FromLeft, "")],
            [62] = [new Message(MessageType.InlineSelf, "посчитать"), new Message(MessageType.InlineFromLeft)],
            [63] = [M(MessageType.RemoveDepth, "результат")],
            [64] = [new Message(MessageType.InlineToLeft, "подтвердить", null, "ок")]
        };

        string[] calls = ["уровень1", "уровень2", VeryLongMethod, "уровень4", "", "уровень6", "уровень7", "уровень8"];
        for (int i = 0; i < calls.Length; i++)
            m[37 + i] = [M(MessageType.AddDepth, calls[i])];

        for (int i = 0; i < 8; i++)
            m[45 + i] = [M(MessageType.RemoveDepth, i % 3 == 1 ? "" : $"возврат{8 - i}")];

        m[45] = [M(MessageType.RemoveDepth, "возврат8"), new Message(MessageType.Create)];

        ActivityColumn(e, Service, 2, Last - 1, m);
        Put(e, Service, Last, Lifeline.End());
    }

    private static void BuildCache(DiagramEditor e)
    {
        Lifelines(e, Cache, 2, 13);
        Act(e, Cache, 14, ActivityType.Single,
            M(MessageType.FromLeft, "прочитать", "ключ"), M(MessageType.ToLeft, "значение"));
        Lifelines(e, Cache, 15, 31);
        Put(e, Cache, 32, Lifeline.End());

        Put(e, Cache, 45, Lifeline.Newborn(new ObjectInfo(" эш", "c2")));
        Lifelines(e, Cache, 46, 49);
        Put(e, Cache, 50, Lifeline.Standard(new Message(MessageType.InlineFromRight)));
        Lifelines(e, Cache, 51, Last - 1);
        Put(e, Cache, Last, Lifeline.End());
    }

    private static void BuildDatabase(DiagramEditor e)
    {
        Lifelines(e, Db, 2, 14);
        Act(e, Db, 15, ActivityType.Single,
            M(MessageType.FromLeft, "запрос Ѕазе", "sql"), M(MessageType.ToLeft, "строки"));
        Lifelines(e, Db, 16, 25);
        Act(e, Db, 26, ActivityType.Single,
            M(MessageType.FromLeft, "сквозной"), M(MessageType.ToLeft, "итог"));

        Lifelines(e, Db, 27, 39);
        Put(e, Db, 40, Lifeline.Standard(new Message(MessageType.InlineFromLeft)));
        Lifelines(e, Db, 41, 62);

        Act(e, Db, 63, ActivityType.Single, M(MessageType.AddDepth, "в пустоту"));
        Lifelines(e, Db, 64, Last - 1);
        Put(e, Db, Last, Lifeline.End());
    }

    private static void BuildQueue(DiagramEditor e)
    {
        Lifelines(e, Queue, 2, 15);
        Act(e, Queue, 16, ActivityType.Single, M(MessageType.ToLeft, "готово"));
        Lifelines(e, Queue, 17, 58);
        Act(e, Queue, 59, ActivityType.Single, M(MessageType.ToLeft, "возврат в никуда"));
        Lifelines(e, Queue, 60, Last - 1);
        Put(e, Queue, Last, Lifeline.End());
    }

    private static void BuildJob(DiagramEditor e)
    {
        Put(e, Job, 32, Lifeline.Newborn(new ObjectInfo("«адача", "t")));
        Lifelines(e, Job, 33, Last - 1);
        Put(e, Job, Last, Lifeline.End());
    }

    private static void BuildExternal(DiagramEditor e)
    {
        Lifelines(e, External, 2, 49);
        Act(e, External, 50, ActivityType.Single, new Message(MessageType.InlineToLeft, "записать¬ эш", ["ключ"], "кэшќбновлЄн"));
        Lifelines(e, External, 51, 56);
        Act(e, External, 57, ActivityType.Single, M(MessageType.FromLeft, "из ниоткуда"));
        Lifelines(e, External, 58, Last - 1);
        Put(e, External, Last, Lifeline.End());
    }

    private static void BuildFrames(DiagramEditor e)
    {
        AddFrame(e, new LoopFrame(CellAt(e, 0, 3), CellAt(e, 6, 20), "дл€ каждого запроса"));
        AddFrame(e, new OptFrame(CellAt(e, 0, 4), CellAt(e, 6, 19), "кэш включЄн"));
        AddFrame(e, new LoopFrame(CellAt(e, 0, 5), CellAt(e, 5, 18), "пока есть попытки"));
        AddFrame(e, new OptFrame(CellAt(e, 0, 6), CellAt(e, 5, 17), "соединение открыто"));
        AddFrame(e, new BreakFrame(CellAt(e, 1, 7), CellAt(e, 5, 16), "таймаут"));
        AddFrame(e, new OptFrame(CellAt(e, 1, 8), CellAt(e, 2, 12), "есть данные"));
        AddFrame(e, new OptFrame(CellAt(e, 1, 9), CellAt(e, 2, 11), "формат корректен"));
        AddFrame(e, new LoopFrame(CellAt(e, 1, 10), CellAt(e, 2, 10), "по одной записи из очень длинного списка"));

        AddFrame(e, new RefFrame(CellAt(e, 3, 8), CellAt(e, 4, 12),
            "рассчитатьƒоставку", "—ервис", ["адрес"], "стоимость"));

        AddFrame(e, new AltFrame(CellAt(e, 0, 22), CellAt(e, 6, 33), [3, 6, 9],
            [VeryLongCondition, "", "x", "оплата прошла"]));
        AddFrame(e, new OptFrame(CellAt(e, 2, 26), CellAt(e, 4, 26), "условие в одну строку"));
        AddFrame(e, new RefFrame(CellAt(e, 3, 29), CellAt(e, 4, 29),
            "проверить÷елостность»¬осстановитьƒанные»з–езервной опии", "—ервис",
            ["идентификатор", "режим"], "–езультатѕроверки"));

        AddFrame(e, new LoopFrame(CellAt(e, 0, 36), CellAt(e, 2, 48), "пока глубина меньше предела"));

        AddFrame(e, new OptFrame(CellAt(e, 6, 57), CellAt(e, 6, 57), "очень длинное условие в крошечной рамке"));

        AddFrame(e, new BreakFrame(CellAt(e, 0, 60), CellAt(e, 2, 61), "ошибка"));
        AddFrame(e, new LoopFrame(CellAt(e, 3, 60), CellAt(e, 6, 61), "пока очередь не пуста"));
    }

    private static void BuildMainFrame(Diagram diagram)
    {
        var main = diagram.Canvas.MainFrame!;
        main.Name = "выполнить—ложнуюќперацию—Ќесколькимиѕараметрами";
        main.CalledBy = "ќченьƒлинный¬ызывающий омпонент—истемы";
        main.ResultType = "—ложный–езультатќперации";
        main.SetArguments(
        [
            new Argument("первыйѕараметр", "“ипѕервогоѕараметра"),
            new Argument("второйѕараметр", "“ип¬торогоѕараметра"),
            new Argument("третийѕараметр", "“ип“ретьегоѕараметра"),
            new Argument("четвЄртыйѕараметр", "“ип„етвЄртогоѕараметра")
        ]);
    }
}