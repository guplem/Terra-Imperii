using Godot;
using Terra.Play.Fights;
using Terra.Play.Pets;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Game.Interface;

/// <summary>The part for one person: the body, the mood with its reasons, the family and the home.</summary>
internal sealed partial class SelectionPanel
{
    private const float PersonWide = 236;
    private const float MoodWide = 232;
    private const int MostReasons = 5;
    private const int MostRelatives = 6;

    private HBoxContainer Person(int id)
    {
        var entity = new Entity(id);
        var citizen = World.Get<Citizen>(entity);
        var hands = Style.Row(6);
        var before = "";
        _live.Add(() =>
        {
            var held = World.TryGet<Hands>(entity, out var now) ? now : Hands.Empty;
            var text = Texts["hands", PersonWords.Hands(World, Texts, id)];
            if (text == before)
            {
                return;
            }
            before = text;
            Style.Clear(hands);
            if (held.Load != Good.None)
            {
                hands.AddChild(TopBar.Picture(_studio.Of(held.Load), 24));
            }
            else if (held.Tool != Good.None)
            {
                hands.AddChild(TopBar.Picture(_studio.Of(held.Tool), 24));
            }
            hands.AddChild(Style.Text(text, Style.Body, Style.SoftInk));
        });
        var skill = new SkillLine();
        _live.Add(() =>
        {
            var best = PersonWords.BestSkill(World, id);
            skill.Set(best is { } known ? Texts[$"skill.{known.Skill}"] : Texts["skill.none"], best?.Level / 1000f);
        });
        TipLayer.For(skill, () => new(Texts["body"], Texts["body.values", citizen.Strength, citizen.Speed, citizen.Fitness, Body.MostWeight(citizen, World.Now)], Texts[PersonWords.BestSkill(World, id)?.Skill == Skill.Fighting ? "skill.help.Fighting" : "skill.help"]));
        var card = Card(
            Portrait(id),
            () => $"{PersonWords.Name(World, Texts, id)}",
            () => PersonWords.Doing(World, Texts, id),
            PersonWide,
            Live(Style.Paragraph("", PersonWide, Style.Body, Style.SoftInk), () => $"{PersonWords.Job(World, Texts, id)} · {Texts["years", Body.Age(citizen, World.Now)]}"),
            hands,
            skill);

        // The people of a test have no needs, so they have no mood and no home.
        return NeedWords.Bars(World, id).Count == 0 ? card
            : Style.Row(12, Style.Column(8, card, Relatives(id), PetsOf(() => PetList.With(World, id)), Story(id)), new PartLine(true), Style.Column(7, Bars(id), Health(id), Wetness(id), Mood(id)));
    }

    private GridContainer Bars(int id)
    {
        var grid = Style.Quiet(new GridContainer { Columns = 2 });
        grid.AddThemeConstantOverride("h_separation", 14);
        grid.AddThemeConstantOverride("v_separation", 6);
        foreach (var (first, sign) in NeedWords.Bars(World, id).Zip((Sign[])[Sign.Food, Sign.Water, Sign.Sleep, Sign.Warmth]))
        {
            var bar = new NeedLine(sign);
            NeedBar Now() => NeedWords.Bars(World, id).FirstOrDefault(need => need.Name == first.Name) ?? first;
            _live.Add(() => bar.Set(Now().Share, Now().Level));
            grid.AddChild(TipLayer.For(bar, () => new($"{Texts[first.Title]}: {Now().Share * 100:F0} %", sign == Sign.Warmth ? $"{Texts[Now().Help]} {NeedWords.Clothes(World, Texts, id)}".TrimEnd() : Texts[Now().Help])));
        }
        return grid;
    }

    private Label Health(int id)
    {
        var label = Live(Style.Text("", Style.Body, Style.Bad), () => FightWords.Wound(World, Texts, id) ?? NeedWords.Health(World, Texts, id));
        _live.Add(() => label.Visible = label.Text.Length > 0);
        return label;
    }

    private Label Wetness(int id)
    {
        var label = Live(Style.Paragraph("", MoodWide, Style.Body, Style.SoftInk), () => NeedWords.Wetness(World, Texts, id));
        _live.Add(() => label.Visible = label.Text.Length > 0);
        return label;
    }

    // The face, the wish to go away, and then the reasons with the strongest first.
    private VBoxContainer Mood(int id)
    {
        var list = Style.Column(2);
        list.CustomMinimumSize = new(MoodWide, 0);
        var before = "";
        _live.Add(() =>
        {
            var mood = Terra.Sim.Moods.Mood.Of(World, new(id));
            var isLeaving = MoodWords.ThinksOfLeaving(World, id);
            var now = $"{mood.Value}|{mood.Reasons}|{isLeaving}";
            if (now == before)
            {
                return;
            }
            before = now;
            Style.Clear(list);
            var level = MoodWords.LevelOf(mood.Value);
            var head = Style.Row(7, new Glyph(Style.FaceOf(level), 24, Style.Of(level)), Style.Text(Texts["mood.title", MoodWords.Name(Texts, mood.Value)], Style.Name, Style.Ink, true));
            list.AddChild(TipLayer.For(head, () => new(Texts["mood"], Texts["mood.help"])));
            if (isLeaving)
            {
                var warning = Style.Row(7, new Glyph(Sign.Warning, 17, Style.Bad), Style.Text(Texts["mood.leaving"], Style.Body, Style.Bad));
                list.AddChild(TipLayer.For(warning, () => new(Texts["mood.leaving"], Texts["mood.leaving.help"])));
            }
            var reasons = MoodWords.Reasons(World, id);
            foreach (var reason in reasons.Take(MostReasons))
            {
                var isGood = reason.Value > 0;
                list.AddChild(Style.Row(7, new Glyph(isGood ? Sign.Up : Sign.Down, 13, isGood ? Style.Good : Style.Bad), Style.Text(Texts[reason.Key], Style.Body)));
            }
            if (reasons.Count == 0)
            {
                list.AddChild(Style.Text(Texts["mood.none"], Style.Body, Style.SoftInk));
            }
            else if (reasons.Count > MostReasons)
            {
                var rest = string.Join('\n', reasons.Skip(MostReasons).Select(reason => $"{(reason.Value > 0 ? "+" : "-")} {Texts[reason.Key]}"));
                list.AddChild(TipLayer.For(Style.Text(Texts["notice.more", reasons.Count - MostReasons], Style.Small, Style.SoftInk), () => new(Texts["mood"], rest)));
            }
        });
        return list;
    }

    // The home first, and then a face for each relative. A click selects it.
    private HBoxContainer Relatives(int id)
    {
        var row = Style.Row(5);
        var before = "";
        _live.Add(() =>
        {
            var home = FamilyWords.HomeOf(World, id);
            var family = FamilyWords.Of(World, id);
            var now = $"{home}|{string.Join(',', family.Select(relative => relative.Id))}";
            if (now == before)
            {
                return;
            }
            before = now;
            Style.Clear(row);
            if (home != 0 && World.TryGet<Building>(new(home), out var building))
            {
                row.AddChild(new SlotButton(42, "", () => _play.Selection.Click(home, false), _studio.Of(building))
                {
                    Name = "Home",
                    Tip = () => new(Texts["home"], BuildingWords.Name(World, Texts, building)),
                });
            }
            else
            {
                row.AddChild(Style.Row(5, new Glyph(Sign.Bed, 20, Style.Bad), Style.Text(Texts["home.none"], Style.Body, Style.Bad)));
            }
            foreach (var (relative, number) in family.Take(MostRelatives).Select((relative, number) => (relative, number)))
            {
                var face = Face(relative.Id, 42, Texts[$"kin.{relative.Kin}"]);
                face.Name = $"Relative{number}";
                row.AddChild(face);
            }
            if (family.Count > MostRelatives)
            {
                row.AddChild(Style.Text($"+{family.Count - MostRelatives}", Style.Body, Style.SoftInk));
            }
            else if (family.Count == 0)
            {
                row.AddChild(Style.Text(Texts["kin.none"], Style.Small, Style.SoftInk));
            }
        });
        return row;
    }
}
