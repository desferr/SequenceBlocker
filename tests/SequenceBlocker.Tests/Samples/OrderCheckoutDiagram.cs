using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Model.Frames;
using SequenceBlocker.Core.Services;

namespace SequenceBlocker.Tests.Samples;

internal static class OrderCheckoutDiagram
{
    public const int Width = 6;
    public const int Height = 33;

    // Столбцы
    private const int Customer = 0, Shop = 1, Order = 2, Warehouse = 3, Payment = 4, Mail = 5;

    private static readonly Message[] None = [];

    public static Diagram Build()
    {
        var diagram = Diagram.CreateEmpty("Оформление заказа", Width, Height,
            "Покупатель оформляет заказ: проверка, резерв на складе, оплата, уведомление.");
        var e = new DiagramEditor(diagram);

        BuildObjects(e);
        BuildCustomer(e);
        BuildShop(e);
        BuildOrder(e);
        BuildWarehouse(e);
        BuildPayment(e);
        BuildMail(e);
        BuildFrames(e);
        BuildMainFrame(diagram);

        return diagram;
    }

    private static void BuildObjects(DiagramEditor e)
    {
        Put(e, Customer, 1, Lifeline.Start(new ObjectInfo("Покупатель", "")));
        Put(e, Shop, 1, Lifeline.Start(new ObjectInfo("Магазин", "")));
        Put(e, Warehouse, 1, Lifeline.Start(new ObjectInfo("Склад", "")));
        Put(e, Payment, 1, Lifeline.Start(new ObjectInfo("Шлюз", "pg")));
        Put(e, Mail, 1, Lifeline.Start(new ObjectInfo("Почта", "")));
    }

    private static void BuildCustomer(DiagramEditor e)
    {
        var messages = new Dictionary<int, Message[]>
        {
            [2] = [M(MessageType.ToRight, "оформить", "корзина")],
            [14] = [M(MessageType.FromRight, "товара нет")],
            [31] = [M(MessageType.FromRight, "заказ")]
        };
        ActivityColumn(e, Customer, 2, 31, messages);
    }

    private static void BuildShop(DiagramEditor e)
    {
        var messages = new Dictionary<int, Message[]>
        {
            [2] = [M(MessageType.FromLeft, "оформить", "корзина"),
                   M(MessageType.AddDepth, "проверитьКорзину")],
            [3] = [M(MessageType.RemoveDepth, "корзина корректна")],

            [5] = [M(MessageType.AddDepth, "применитьПромокод", "код")],
            [6] = [M(MessageType.RemoveDepth, "скидка")],

            [8] = [M(MessageType.ToRight, "рассчитатьДоставку", "адрес")],
            [9] = [M(MessageType.FromRight, "стоимость")],

            [10] = [new Message(MessageType.InlineSelf, "сумма", ["корзина"], "итог")],

            [12] = [M(MessageType.ToRight, "зарезервировать", "позиция"),
                    M(MessageType.FromRight, "результат")],
            [14] = [M(MessageType.ToLeft, "товара нет")],

            [17] = [new Message(MessageType.Create)],

            [18] = [M(MessageType.ToRight, "списать", "сумма")],
            [19] = [M(MessageType.AddDepthFromRight, "запроситьПодтверждение", "сумма")],
            [20] = [M(MessageType.RemoveDepthFromRight, "сумма верна"), new Message(MessageType.InlineFromRight)],
            [21] = [M(MessageType.FromRight, "результат"), new Message(MessageType.InlineToRight, "проверитьСтатус", ["сумма"], "статус")],
            [22] = [new Message(MessageType.InlineToRight, "обновитьОстатки", ["позиции"], "остаток")],

            [25] = [M(MessageType.ToRight, "пометитьОплаченным"),
                    M(MessageType.FromRight, "ок")],
            [26] = [M(MessageType.ToRight, "отправитьПодтверждение", "заказ")],
            [29] = [M(MessageType.ToRight, "снятьРезерв", "позиции")],

            [31] = [M(MessageType.ToLeft, "заказ")]
        };
        ActivityColumn(e, Shop, 2, 31, messages);
    }

    private static void BuildOrder(DiagramEditor e)
    {
        Put(e, Order, 17, Lifeline.Newborn(new ObjectInfo("Заказ", "o")));
        Lifelines(e, Order, 18, 22);
        Put(e, Order, 23, Lifeline.Standard(new Message(MessageType.InlineFromRight)));
        Lifelines(e, Order, 24, 24);
        Act(e, Order, 25, ActivityType.Single,
            M(MessageType.FromLeft, "пометитьОплаченным"),
            M(MessageType.ToLeft, "ок"));
        Lifelines(e, Order, 26, 32);
    }

    private static void BuildWarehouse(DiagramEditor e)
    {
        Lifelines(e, Warehouse, 2, 11);
        Act(e, Warehouse, 12, ActivityType.Single,
            M(MessageType.FromLeft, "зарезервировать", "позиция"),
            M(MessageType.ToLeft, "результат"));
        Lifelines(e, Warehouse, 13, 28);
        Act(e, Warehouse, 29, ActivityType.Single,
            M(MessageType.FromLeft, "снятьРезерв", "позиции"));
        Lifelines(e, Warehouse, 30, 31);
        Put(e, Warehouse, 32, Lifeline.End());
        Lifelines(e, Warehouse, 13, 21);
        Put(e, Warehouse, 22, Lifeline.Standard(new Message(MessageType.InlineFromLeft)));
        Lifelines(e, Warehouse, 23, 28);
    }

    private static void BuildPayment(DiagramEditor e)
    {
        Lifelines(e, Payment, 2, 17);
        Act(e, Payment, 18, ActivityType.Start, M(MessageType.FromLeft, "списать", "сумма"));
        Act(e, Payment, 19, ActivityType.Standard,
            M(MessageType.AddDepthToLeft, "запроситьПодтверждение", "сумма"));
        Act(e, Payment, 20, ActivityType.Standard, M(MessageType.RemoveDepthToLeft, "сумма верна"), new Message(MessageType.InlineToLeft, "уведомить", ["сумма"], "ответ"));
        Act(e, Payment, 21, ActivityType.End, M(MessageType.ToLeft, "результат"), new Message(MessageType.InlineFromLeft));
        Put(e, Payment, 22, Lifeline.End());
    }

    private static void BuildMail(DiagramEditor e)
    {
        Lifelines(e, Mail, 2, 25);
        Act(e, Mail, 26, ActivityType.Single,
            M(MessageType.FromLeft, "отправитьПодтверждение", "заказ"));
        Lifelines(e, Mail, 27, 31);
        Put(e, Mail, 32, Lifeline.End());
        Lifelines(e, Mail, 2, 22);
        Act(e, Mail, 23, ActivityType.Single, new Message(MessageType.InlineToLeft, "уведомить", ["заказ"], "доставлено"));
        Lifelines(e, Mail, 24, 25);
    }

    private static void BuildFrames(DiagramEditor e)
    {
        AddFrame(e, new OptFrame(C(e, 1, 5), C(e, 2, 7), "указан промокод"));

        AddFrame(e, new RefFrame(C(e, 3, 8), C(e, 4, 9),
            "рассчитатьДоставку", "Магазин", ["адрес"], "стоимость"));

        AddFrame(e, new LoopFrame(C(e, 0, 11), C(e, 3, 16), "для каждой позиции корзины"));
        AddFrame(e, new BreakFrame(C(e, 0, 13), C(e, 1, 15), "товара нет в наличии"));

        AddFrame(e, new AltFrame(C(e, 1, 24), C(e, 5, 30),
            [4], ["оплата прошла", "оплата отклонена"]));
    }

    private static void BuildMainFrame(Diagram diagram)
    {
        var main = diagram.Canvas.MainFrame!;
        main.Name = "оформитьЗаказ";
        main.CalledBy = "Покупатель";
        main.ResultType = "Заказ";
        main.SetArguments([new Argument("корзина", "Корзина")]);
    }

    private static Message M(MessageType type, string name, params string[] args) => new(type, name, args);

    private static Cell C(DiagramEditor e, int x, int y) => e.Canvas.GetCell(x, y);

    private static void Put(DiagramEditor e, int x, int y, Block block)
    {
        var r = e.SetBlock(x, y, block);
        if (!r.IsSuccess)
            throw new InvalidOperationException($"Образец OrderCheckout, клетка ({x}, {y}): {r.Error}");
    }

    private static void Act(DiagramEditor e, int x, int y, ActivityType type, params Message[] messages)
        => Put(e, x, y, new Activity(type, 0, messages));

    private static void Lifelines(DiagramEditor e, int x, int y0, int y1)
    {
        for (int y = y0; y <= y1; y++)
            Put(e, x, y, Lifeline.Standard());
    }

    private static void ActivityColumn(DiagramEditor e, int x, int y0, int y1,
        Dictionary<int, Message[]> messages)
    {
        for (int y = y0; y <= y1; y++)
        {
            var type = y == y0 ? ActivityType.Start
                     : y == y1 ? ActivityType.End
                     : ActivityType.Standard;
            Act(e, x, y, type, messages.GetValueOrDefault(y) ?? None);
        }
    }

    private static void AddFrame(DiagramEditor e, Frame frame)
    {
        var r = e.AddFrame(frame);
        if (!r.IsSuccess)
            throw new InvalidOperationException($"Образец OrderCheckout, фрейм {frame.FrameType}: {r.Error}");
    }
}