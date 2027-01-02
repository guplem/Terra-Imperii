using Godot;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Transport;
using Terra.Sim.Work;

namespace Terra.Game.Interface;

/// <summary>
/// The part for one person: who it is, the needs, what is wrong, and then the load, the work and the
/// family. What they do stands in the list above it (<see cref="Steps"/>). The reason, the mood, the skill and the story are behind the arrow.
/// </summary>
internal sealed partial class SelectionPanel
{
    private const float FaceSide = 34;

    // In metres. Who is nearer is almost there, and the number would only count down.
    private const int NearGoal = 2;

    private VBoxContainer Person(int id)
    {
        // The people of a test have no needs, so they have no mood and no home.
        if (NeedWords.Bars(World, id).Count == 0)
        {
            return Card(id, Portrait(id), () => PersonWords.Name(World, Texts, id), () => new(PersonWords.Doing(World, Texts, id)), null, null);
        }
        return Card(
            id, Portrait(id), () => PersonWords.Name(World, Texts, id), () => new(""), MoodFace(id), () => Life(id), Age(id),
            Bars(id), Hope(id), Troubles(id), new PartLine(), Belongings(id), Pinned(id));
    }

    private Label Age(int id)
    {
        int Years() => World.TryGet<Citizen>(new(id), out var citizen) ? Body.Age(citizen, World.Now) : 0;
        var years = TipLayer.For(Live(Style.Text("", Style.Small, Style.SoftInk), () => $"{Years()}"), () => new(Texts["years", Years()]));
        years.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return years;
    }

    // Between two actions there is a moment with none. The words of the last one stay then, so they do not blink.
    private Func<Now> DoingOf(int id)
    {
        var entity = new Entity(id);
        var (tick, shown) = (-1L, new Now(""));
        return () =>
        {
            if (tick == World.Now || !World.Has<Citizen>(entity) || (shown.Words.Length > 0 && !World.Has<Doing>(entity)))
            {
                return shown;
            }
            tick = World.Now;
            var now = PersonNow.Of(World, Texts, id);
            var lines = new[] { $"{now.Doing}{(now.Metres > NearGoal ? $" ({Texts["now.metres", now.Metres]})" : "")}", now.Why, now.Then.Length > 0 ? Texts["then", now.Then] : "" };
            return shown = new(now.Brief, More: string.Join('\n', lines.Where(line => line.Length > 0)), Helper: now.Goal, HelperName: TopBar.Capital(now.Link));
        };
    }

    private Glyph MoodFace(int id)
    {
        var face = new Glyph(Sign.Happy, FaceSide) { Name = "Mood" };
        _live.Add(() =>
        {
            var level = MoodWords.LevelOf(Terra.Sim.Moods.Mood.Of(World, new(id)).Value);
            (face.Sign, face.Color) = (Style.FaceOf(level), Style.Of(level));
        });
        return TipLayer.For(face, () => new(
            Texts["mood.title", MoodWords.Name(Texts, Terra.Sim.Moods.Mood.Of(World, new(id)).Value)],
            string.Join('\n', MoodWords.Reasons(World, id).Select(reason => $"{(reason.Value > 0 ? "+" : "-")} {Texts[reason.Key]}").Append(Texts["mood.help"]))));
    }

    // One line, in the order of the danger: food, water, sleep and warmth.
    private HBoxContainer Bars(int id)
    {
        var row = Style.Row(20);
        foreach (var (first, sign) in NeedWords.Bars(World, id).Zip((Sign[])[Sign.Food, Sign.Water, Sign.Sleep, Sign.Warmth]))
        {
            var bar = Meter.Of(sign);
            NeedBar Now() => NeedWords.Bars(World, id).FirstOrDefault(need => need.Name == first.Name) ?? first;
            _live.Add(() => bar.Set(MeterState.Of(Now().Share, Now().Level)));
            row.AddChild(TipLayer.For(bar, () => new($"{Texts[first.Title]}: {Now().Share * 100:F0} %", sign == Sign.Warmth ? $"{Texts[Now().Help]} {NeedWords.Clothes(World, Texts, id)}".TrimEnd() : Texts[Now().Help])));
        }
        return row;
    }

    // What the person saves for. Most people have no such dream, and then there is no line.
    private VBoxContainer Hope(int id)
    {
        (Terra.Play.Panels.MeterState Way, string Words, string More)? Now() => World.Has<Citizen>(new(id)) ? Terra.Play.Money.CoinWords.Dream(World, Texts, new(id)) : null;
        var bar = new Meter(TopBar.Picture(_studio.Of(Good.Clothes), 22), canWarn: false) { Name = "Dream" };
        var line = Style.Column(0, Live(Style.Text("", Style.Small, Style.SoftInk), () => Now()?.Words ?? ""), bar);
        _live.Add(() =>
        {
            line.Visible = Now() is not null;
            if (Now() is { } dream)
            {
                bar.Set(dream.Way);
            }
        });
        return TipLayer.For(line, () => Now() is { } dream ? new(dream.Words, dream.More) : new(""));
    }

    private HFlowContainer Troubles(int id) => Reasons(() => [.. PersonTroubles.Of(World, Texts, id, _play.Wood).Select(trouble => (trouble.Words, trouble.More, trouble.IsDanger))]);

    // Behind the arrow: why the person does this, the mood with all reasons, the work, the body and the life.
    private VBoxContainer Life(int id)
    {
        var entity = new Entity(id);
        var now = DoingOf(id);
        var body = Live(Style.Paragraph("", Wide, Style.Small, Style.SoftInk), () => World.TryGet<Citizen>(entity, out var citizen)
            ? string.Join(" · ", new[]
            {
                PersonWords.BestSkill(World, id) is { Level: >= SomeSkill } best ? Texts["work.skill", Texts[$"skill.{best.Skill}"], best.Level / 10] : "",
                Carriers.Led(World, entity) is null ? Texts["hands.weight", World.Get<Hands>(entity).Weight + Terra.Sim.Homes.Basket.WeightOf(Terra.Sim.Homes.Basket.Of(World, entity)), Body.MostWeight(citizen, World.Now)] : "",
            }.Where(part => part.Length > 0)) : "");
        TipLayer.For(body, () => World.TryGet<Citizen>(entity, out var citizen)
            ? new(Texts["body"], Texts["body.values", citizen.Strength, citizen.Speed, citizen.Fitness, Body.MostWeight(citizen, World.Now)], Texts[PersonWords.BestSkill(World, id)?.Skill == Skill.Fighting ? "skill.help.Fighting" : "skill.help"])
            : new(""));
        return Style.Column(
            6, Say(() => now().More), Purse(entity), MoodTitle(id), AllReasons(id),

            // The work of these hours has a line of its own above the own job.
            Say(() => HasTwo() ? PersonWords.ForNow(World, Texts, entity) : null),
            Style.Row(Style.Near, Live(Style.Text(""), () => !World.Has<Citizen>(entity) ? "" : HasTwo() ? PersonWords.OwnAndHome(World, Texts, entity) : PersonWords.Job(World, Texts, id))), Say(() => Terra.Play.Money.PayMood.Moved(World, Texts, entity)), body,
            StoryTitle(id, _live), Story(id, Wide, _live));

        bool HasTwo() => World.Has<Citizen>(entity) && PlaceParts.ForNow(World, entity) != 0 && PersonWords.Own(World, Texts, entity).Length > 0;
    }

    private CoinRow Purse(Entity person)
    {
        var purse = new CoinRow(() => World.Has<Citizen>(person) ? Terra.Play.Money.CoinWords.Purse(World, Texts, person) : null, Texts["purse.title"]) { Name = "Purse" };
        _live.Add(purse.Refresh);
        return purse;
    }

    private HBoxContainer MoodTitle(int id)
    {
        var words = Live(Style.Text("", Style.Name, Style.TerracottaDark, true), () => Texts["mood.title", MoodWords.Name(Texts, Terra.Sim.Moods.Mood.Of(World, new(id)).Value)]);
        return TipLayer.For(Style.Row(7, words), () => new(Texts["mood"], Texts["mood.help"]));
    }

    // Two columns, the strongest first.
    private GridContainer AllReasons(int id)
    {
        var grid = Two();
        var before = "";
        _live.Add(() =>
        {
            var wetness = NeedWords.Wetness(World, Texts, id);
            var now = $"|{Terra.Sim.Moods.Mood.Of(World, new(id)).Reasons}|{wetness}";
            if (now == before)
            {
                return;
            }
            before = now;
            Style.Clear(grid);
            if (wetness.Length > 0)
            {
                grid.AddChild(TipLayer.For(Style.Row(7, new Glyph(Sign.Water, 13, Style.SoftInk), Style.Text(Texts["need.wet"], Style.Small)), () => new(Texts["need.wet"], wetness)));
            }
            foreach (var reason in MoodWords.Reasons(World, id))
            {
                var isGood = reason.Value > 0;
                grid.AddChild(Style.Row(7, new Glyph(isGood ? Sign.Up : Sign.Down, 13, isGood ? Style.Good : Style.Bad), Style.Paragraph(Texts[reason.Key], ReasonWide, Style.Small)));
            }
        });
        return grid;
    }

    private const float ReasonWide = 172;
}
