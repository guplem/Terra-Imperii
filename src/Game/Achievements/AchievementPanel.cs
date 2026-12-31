using Godot;
using Terra.Game.Interface;
using Terra.Game.Play;
using Terra.Play.Achievements;
using Terra.Play.Keys;
using Terra.Play.Words;
using Terra.Sim.Achievements;
using Terra.Sim.Civilizations;

namespace Terra.Game.Achievements;

/// <summary>
/// The page of the achievements over the city. First what the player can get next, then one branch at a time. The time goes on. The
/// menu has <see cref="AchievementPage"/>, with all branches beside each other.
/// </summary>
internal sealed partial class AchievementPanel : PageFrame
{
    private const float PictureSize = 44;
    private const float MedalSize = 26;
    private const ulong Milliseconds = 500;

    private readonly PlayState _play;
    private readonly IconStudio _studio;

    // The numbers change in place, so nothing goes away below the mouse.
    private readonly List<Action<AchievementSheet>> _live = [];
    private Branch? _branch;
    private string _shape = "";
    private int[] _selected = [];
    private ulong _looked;

    public AchievementPanel(PlayState play, IconStudio studio)
    {
        (_play, _studio) = (play, studio);
        Visible = false;
    }

    public AchievementPanel()
        : this(null!, null!)
    {
    }

    protected override Texts Texts => _play.Texts;

    public void Refresh()
    {
        // The panel of a new selection has the same place. Without this, a click on a house does nothing.
        int[] selected = [.. _play.Selection.Items];
        var isNewSelection = IsOpen && selected.Except(_selected).Any();
        _selected = selected;
        if (_play.IsAchievementsOpen && (_play.Mode == Mode.Leading || isNewSelection))
        {
            _play.ClosePages();
        }
        var isNew = _play.IsAchievementsOpen && !IsOpen;
        IsOpen = _play.IsAchievementsOpen;
        if (!IsOpen)
        {
            return;
        }
        if (isNew || Time.GetTicksMsec() - _looked >= Milliseconds)
        {
            Look();
        }
        Put();
    }

    protected override void Again() => Look();

    private void Look()
    {
        _looked = Time.GetTicksMsec();
        var sheet = AchievementSheet.Of(_play.World, Texts);

        // The first time, it opens at the branch where the player is nearest. After that it stays where the player left it.
        _branch ??= sheet.Near is [var first, ..] ? AchievementKinds.Of(first.Achievement).Branch : Branch.Welfare;
        var shape = $"{_branch}|{sheet.Now.Words}|{string.Join(',', sheet.Near.Select(line => line.Achievement))}|{string.Join(',', sheet.Branches.Select(part => part.Title))}";
        if (shape != _shape && (_shape.Length == 0 || !Input.IsMouseButtonPressed(MouseButton.Left)))
        {
            _shape = shape;
            Build(sheet);
        }
        if (shape == _shape)
        {
            _live.ForEach(change => change(sheet));
        }
    }

    private void Build(AchievementSheet sheet)
    {
        Style.Clear(this);
        _live.Clear();
        var now = Line(sheet.Now);
        TipLayer.For(now, () => new(now.AccessibilityName));
        var page = Style.Column(
            7, Head(new Glyph(Sign.Laurel, 28, Style.TerracottaDark), Texts["menu.achievements"], now, _play.ToggleAchievements, Texts.KeyOf(KeyActions.Achievements), hasMore: false),
            new PartLine());
        if (sheet.Near.Count > 0)
        {
            var near = Style.Column(9, Style.Text(Texts["achievements.near"], Style.Small, Style.TerracottaDark));
            foreach (var line in sheet.Near)
            {
                near.AddChild(Near(line));
            }
            page.AddChild(near);
            page.AddChild(new PartLine());
        }
        page.AddChild(Style.Row(0, new Steps(
            [.. sheet.Branches.Select(part => new Step(part.Title, () => Choose(part.Branch), $"Branch{part.Branch}", () => new(AchievementWords.Name(Texts, part.Branch), Texts[part.IsWon ? "achievements.complete" : "achievements.brief"])))],
            sheet.Branches.ToList().FindIndex(part => part.Branch == _branch))));
        page.AddChild(Rest(Style.Column(4, [.. sheet.Branches.First(part => part.Branch == _branch).Lines.Select(Row)])));
        AddChild(page);
    }

    private void Choose(Branch branch)
    {
        _branch = branch;

        // The step is a part of what goes away, so its click ends first.
        Callable.From(Again).CallDeferred();
    }

    // The picture, the name, what to do, and how much of it is there.
    private HBoxContainer Near(AchievementLine line)
    {
        const float room = Wide - PictureSize - Style.Near;
        var help = Style.Paragraph(line.Text, room, Style.Small, Style.SoftInk);
        var words = Style.Column(0, Style.Text(line.Name, Style.Lead), help);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var row = Style.Row(Style.Near, AchievementSigns.Picture(_studio, Culture.PeopleOf(_play.World), line.Achievement, PictureSize), words);
        (row.Name, row.AccessibilityName) = ($"Near{line.Achievement}", $"{line.Name}: {line.Text}");
        if (line.Way.Most > 1)
        {
            var bar = new Meter(null, canWarn: false);
            words.AddChild(bar);
            Live(line.Achievement, now =>
            {
                Style.Say(help, now.Text, room);
                bar.Set(now.Way);
            });
        }
        return row;
    }

    private HBoxContainer Row(AchievementLine line)
    {
        var name = Style.Text(line.Name, Style.Body, line.IsDone ? Style.Good : Style.Ink);
        (name.SizeFlagsHorizontal, name.SizeFlagsVertical) = (SizeFlags.ExpandFill, SizeFlags.ShrinkCenter);
        var count = Style.Text("", Style.Small, Style.SoftInk);
        count.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var row = Style.Row(Style.Near, new Medal(MedalSize, line.IsDone), name, count);
        row.Name = $"Achievement{line.Achievement}";
        var shown = line;
        Live(line.Achievement, now =>
        {
            shown = now;
            count.Text = now is { IsDone: false, Way.Most: > 1 } ? now.Way.Text : "";
            row.AccessibilityName = $"{now.Name}. {now.Text} {now.State}";
        });
        return TipLayer.For(row, () => new(shown.Name, shown.State.Length > 0 ? $"{shown.Text}\n{shown.State}" : shown.Text));
    }

    private void Live(Achievement achievement, Action<AchievementLine> change) => _live.Add(sheet =>
    {
        if (sheet.Branches.SelectMany(part => part.Lines).FirstOrDefault(line => line.Achievement == achievement) is { } now)
        {
            change(now);
        }
    });
}
