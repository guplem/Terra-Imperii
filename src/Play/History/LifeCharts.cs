using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;

namespace Terra.Play.History;

/// <summary>The charts of each page, with the values that belong together.</summary>
internal static class LifeCharts
{
    public static IReadOnlyList<Chart> Of(World world, Texts texts, LifePage page, Past past)
    {
        var words = new LifeSentences(world, texts, past);
        return page switch
        {
            LifePage.People => [
                Make("People", words.People(), head: Head(now => now.People), lines: [
                    Line("all", 0, now => now.People), Line("adults", 1, now => now.Adults), Line("children", 2, now => now.Children), Line("old", 3, now => now.Old)]),
                Make("Moves", words.Moves(), [], [
                    Bars("born", true, 0, now => now.Log.Born), Bars("arrived", true, 1, now => now.Log.Arrived),
                    Bars("died", false, 2, now => LifeSentences.Deaths(now.Log)), Bars("left", false, 3, now => now.Log.Left)])],
            // What is in the pots of an evening has no line of its own: the food in it left the stores before.
            LifePage.Food => [
                Make("Food", words.Food(), [Line("days", 0, now => now.FoodDays)], unit: 100, head: words.FoodHead()),
                .. GoodKinds.Foods.Where(food => food != Good.Stew).Select(Goods), Goods(Good.Wood)],
            LifePage.Work => [
                Make("Work", words.Work(), head: Head(now => now.Workers), lines: [Line("workers", 0, now => now.Workers), Line("free", 1, now => now.Free), Line("idle", 2, now => now.Idle)])],
            _ => [Make("Mood", words.Mood(), [Line("mood", 0, now => now.Mood)], head: words.MoodHead())],
        };

        Line Line(string name, int look, Func<Sample, int> value) => new(texts[$"life.line.{name}"], look, past.Line(value));

        Bars Bars(string name, bool isUp, int look, Func<Sample, int> total) => new(texts[$"life.line.{name}"], isUp, look, past.Steps(total));

        Chart Make(string name, (string Text, Level Level) sentence, IReadOnlyList<Line> lines, IReadOnlyList<Bars>? bars = null, int unit = 1, ChartHead? head = null) =>
            new(name, texts[$"life.chart.{name}"], sentence.Text, sentence.Level, lines, bars ?? [], unit) { Head = head };

        ChartHead Head(Func<Sample, int> value) => new($"{value(past.Now)}", past.Change(value), $"{Math.Abs(past.Change(value))}");

        // What a neighbor brings or takes counts too, because the line of the stock shows it.
        Chart Goods(Good good) => Make($"{good}", words.Stock(good), [Line("stock", 0, now => now.Stock[good])], [
            Bars(past.Change(now => now.Goods.Got[good]) == 0 ? "made" : "came", true, 1, now => now.Goods.Made[good] + now.Goods.Got[good]), Bars(past.Change(now => now.Goods.Given[good]) == 0 ? "used" : "went", false, 2, now => now.Goods.Used[good] + now.Goods.Given[good])], head: Head(now => now.Stock[good]));
    }
}
