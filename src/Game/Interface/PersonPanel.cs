using Godot;
using Terra.Play.Fights;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Game.Interface;

/// <summary>
/// The part for one person. Above stands who it is, what the person does and why, beside the body and the mood. Below
/// stand the load, the work and the home, each in its own place.
/// </summary>
internal sealed partial class SelectionPanel
{
    private const float NowWide = 350;
    private const float NowHigh = 118;
    private const float YearsWide = 100;
    private const float MindWide = 294;

    // In metres. Who is nearer is almost there, and the number would only count down.
    private const int Near = 2;
    private const float GoalPicture = 26;
    private const int MostReasons = 3;

    private readonly List<Action> _mind = [];

    // It stays for the next person, so the player can read the lives of a whole family.
    private bool _showsStory;

    private Control Person(int id)
    {
        // The people of a test have no needs, so they have no mood and no home.
        if (NeedWords.Bars(World, id).Count == 0)
        {
            return Card(Portrait(id), () => PersonWords.Name(World, Texts, id), () => PersonWords.Doing(World, Texts, id));
        }
        return Style.Column(
            Style.Near,
            Style.Row(12, Framed(Portrait(id), 84), Now(id), new PartLine(true), Mind(id)),
            new PartLine(),
            Style.Row(12, Carries(id), new PartLine(true), Work(id), new PartLine(true), Kin(id)));
    }

    // The name, the action, the reason, and then the place where the person goes with the next step.
    private VBoxContainer Now(int id)
    {
        var entity = new Entity(id);
        var years = Live(Style.Text("", Style.Small, Style.SoftInk), () => World.TryGet<Citizen>(entity, out var citizen) ? Texts["years", Body.Age(citizen, World.Now)] : "");
        years.SizeFlagsVertical = SizeFlags.ShrinkEnd;
        // An Egyptian child has a long name, with the name of the father. It gets a second line, and not a wider panel.
        var called = PersonWords.Name(World, Texts, id);
        var wide = Style.Title.GetStringSize(called, fontSize: Style.Part).X + 1;
        var name = Style.Paragraph(called, Mathf.Min(wide, NowWide - YearsWide), Style.Part, Style.TerracottaDark, true);
        var doing = Style.Paragraph("", NowWide, Style.Lead);
        var why = Style.Paragraph("", NowWide, Style.Body, Style.SoftInk);
        var way = Style.Row(10);
        var (tick, shown) = (-1L, (PersonNow?)null);
        _live.Add(() =>
        {
            // Between two actions there is a moment with none. The words of the last one stay then, so they do not blink.
            if (tick == World.Now || !World.Has<Citizen>(entity) || (shown is not null && !World.Has<Doing>(entity)))
            {
                return;
            }
            tick = World.Now;
            var now = PersonNow.Of(World, Texts, id);

            // The end of the walk is only for the line on the ground. Here it says that the person walks.
            now = now with { At = now.At is null ? null : new Position(0, 0) };
            if (now == shown)
            {
                return;
            }
            (doing.Text, why.Text, why.Visible) = (now.Doing, now.Why, now.Why.Length > 0);
            if (shown is null || (now with { Doing = "", Why = "" }) != (shown with { Doing = "", Why = "" }))
            {
                Way(way, now, shown);
            }
            shown = now;
        });
        var words = Style.Column(2, Style.Row(Style.Near, name, years), doing, why, way);
        words.CustomMinimumSize = new(NowWide, NowHigh);
        return words;
    }

    // The button of the goal stays while only the metres change, because the finger of the player can be on it.
    private void Way(HBoxContainer row, PersonNow now, PersonNow? before)
    {
        string Far() => now.Metres > Near ? Texts["now.metres", now.Metres] : "";
        if (before is not null && (now with { Doing = "", Why = "", Metres = 0 }) == (before with { Doing = "", Why = "", Metres = 0 }) && row.FindChild("Metres", true, false) is Label metres)
        {
            metres.Text = Far();
            metres.Visible = now.Metres > Near;
            return;
        }
        Style.Clear(row);
        if (now.Place.Length > 0)
        {
            var goal = now.Goal;
            var inside = Style.Row(6);
            if (now.At is not null)
            {
                inside.AddChild(new Glyph(Sign.Right, 13, Style.SoftInk));
            }
            if (PictureOf(goal) is { } picture)
            {
                inside.AddChild(TopBar.Picture(picture, GoalPicture));
            }
            inside.AddChild(Style.Text(TopBar.Capital(now.Place), Style.Body));
            var far = Style.Text(Far(), Style.Small, Style.SoftInk);
            (far.Name, far.Visible) = ("Metres", now.Metres > Near);
            inside.AddChild(far);
            row.AddChild(TipLayer.For(new WordButton(inside, () => _play.GoTo([goal])) { Name = "Goal" }, () => new(TopBar.Capital(now.Place), Texts["now.goal.help"])));
        }
        if (now.Then.Length > 0)
        {
            var then = Style.Text(Texts["then", now.Then], Style.Small, Style.SoftInk);
            then.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            (then.SizeFlagsHorizontal, then.SizeFlagsVertical) = (SizeFlags.ExpandFill, SizeFlags.ShrinkCenter);
            row.AddChild(then);
        }
    }

    private Texture2D? PictureOf(int thing) =>
        World.TryGet<Building>(new(thing), out var building) ? _studio.Of(building)
        : World.TryGet<Pile>(new(thing), out var pile) ? _studio.Of(pile.Good)
        : World.TryGet<Sim.Wilds.Wild>(new(thing), out var wild) ? _studio.Of(wild.Kind.Good)
        : World.Has<Sim.Terrain.Tree>(new(thing)) ? _studio.Of(Good.Wood)
        : World.TryGet<Terra.Sim.Farming.Plot>(new(thing), out var plot) && World.TryGet<Building>(new(plot.Farm), out var farm) ? _studio.Of(farm)
        : World.TryGet<Terra.Sim.Lives.Grave>(new(thing), out var grave) ? _studio.Of(grave)
        : World.Has<Terra.Sim.Transport.Carrier>(new(thing)) ? _studio.OfCart()
        : null;

    // One line, in the order of the danger: food, water, sleep and warmth.
    private HBoxContainer Bars(int id)
    {
        var row = Style.Row(Style.Near);
        foreach (var (first, sign) in NeedWords.Bars(World, id).Zip((Sign[])[Sign.Food, Sign.Water, Sign.Sleep, Sign.Warmth]))
        {
            var bar = Meter.Of(sign);
            NeedBar Now() => NeedWords.Bars(World, id).FirstOrDefault(need => need.Name == first.Name) ?? first;
            _mind.Add(() => bar.Set(MeterState.Of(Now().Share, Now().Level)));
            row.AddChild(TipLayer.For(bar, () => new($"{Texts[first.Title]}: {Now().Share * 100:F0} %", sign == Sign.Warmth ? $"{Texts[Now().Help]} {NeedWords.Clothes(World, Texts, id)}".TrimEnd() : Texts[Now().Help])));
        }
        return row;
    }

    private Label Health(int id)
    {
        var label = Style.Text("", Style.Body, Style.Bad);
        _mind.Add(() =>
        {
            label.Text = FightWords.Wound(World, Texts, id) ?? NeedWords.Health(World, Texts, id);
            label.Visible = label.Text.Length > 0;
        });
        return label;
    }

    // The face, the wish to go away, and then the reasons with the strongest first. The story of the life takes the same place.
    private VBoxContainer Mind(int id)
    {
        var parts = Style.Column(5);
        parts.CustomMinimumSize = new(MindWide, NowHigh);
        void Build()
        {
            Style.Clear(parts);
            _mind.Clear();
            if (_showsStory)
            {
                parts.AddChild(Style.Row(Style.Near, StoryTitle(id, _mind), Push(), Tab("mood")));
                parts.AddChild(Story(id, MindWide, _mind));
            }
            else
            {
                parts.AddChild(Bars(id));
                parts.AddChild(Health(id));
                parts.AddChild(Style.Row(Style.Near, MoodTitle(id), Push(), Tab("story")));
                parts.AddChild(Reasons(id));
            }
        }
        WordButton Tab(string key) => new(Style.Text(Texts[key], Style.Small, Style.SoftInk), () =>
        {
            // The button is a part of what goes away, so its click ends first.
            _showsStory = !_showsStory;
            Callable.From(() =>
            {
                // Another selection can come before that.
                if (IsInstanceValid(parts) && parts.IsInsideTree())
                {
                    Build();
                }
            }).CallDeferred();
        })
        {
            Name = "StoryTab",
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        Build();
        _live.Add(() => _mind.ForEach(update => update()));
        return parts;
    }

    private static Control Push() => Style.Quiet(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });

    private HBoxContainer MoodTitle(int id)
    {
        var head = Style.Row(7);
        var before = int.MinValue;
        _mind.Add(() =>
        {
            var mood = Terra.Sim.Moods.Mood.Of(World, new(id)).Value;
            if (mood != before)
            {
                before = mood;
                Style.Clear(head);
                var level = MoodWords.LevelOf(mood);
                head.AddChild(new Glyph(Style.FaceOf(level), 24, Style.Of(level)));
                head.AddChild(Style.Text(Texts["mood.title", MoodWords.Name(Texts, mood)], Style.Name, Style.Ink, true));
            }
        });
        return TipLayer.For(head, () => new(Texts["mood"], Texts["mood.help"]));
    }

    private VBoxContainer Reasons(int id)
    {
        var list = Style.Column(2);
        var before = "";
        _mind.Add(() =>
        {
            var isLeaving = MoodWords.ThinksOfLeaving(World, id);
            var wetness = NeedWords.Wetness(World, Texts, id);
            var now = $"{Terra.Sim.Moods.Mood.Of(World, new(id)).Reasons}|{isLeaving}|{wetness}";
            if (now == before)
            {
                return;
            }
            before = now;
            Style.Clear(list);
            if (isLeaving)
            {
                var warning = Style.Row(7, new Glyph(Sign.Warning, 17, Style.Bad), Style.Text(Texts["mood.leaving"], Style.Body, Style.Bad));
                list.AddChild(TipLayer.For(warning, () => new(Texts["mood.leaving"], Texts["mood.leaving.help"])));
            }
            var most = MostReasons;
            if (wetness.Length > 0)
            {
                // It takes the place of one reason, so the panel keeps its size.
                most--;
                list.AddChild(TipLayer.For(Style.Row(7, new Glyph(Sign.Water, 13, Style.SoftInk), Style.Text(Texts["need.wet"], Style.Body)), () => new(Texts["need.wet"], wetness)));
            }
            var reasons = MoodWords.Reasons(World, id);

            // One reason alone behind "1 more" would only hide it.
            var shown = reasons.Count > most ? most - 1 : reasons.Count;
            foreach (var reason in reasons.Take(shown))
            {
                var isGood = reason.Value > 0;
                list.AddChild(Style.Row(7, new Glyph(isGood ? Sign.Up : Sign.Down, 13, isGood ? Style.Good : Style.Bad), Style.Text(Texts[reason.Key], Style.Body)));
            }
            if (reasons.Count == 0)
            {
                list.AddChild(Style.Text(Texts["mood.none"], Style.Body, Style.SoftInk));
            }
            else if (reasons.Count > shown)
            {
                var rest = string.Join('\n', reasons.Skip(shown).Select(reason => $"{(reason.Value > 0 ? "+" : "-")} {Texts[reason.Key]}"));
                list.AddChild(TipLayer.For(Style.Text(Texts["notice.more", reasons.Count - shown], Style.Small, Style.SoftInk), () => new(Texts["mood"], rest)));
            }
        });
        return list;
    }
}
