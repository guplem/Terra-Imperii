using Godot;
using Terra.Play.Goods;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Game.Interface;

/// <summary>What the line below a name says.</summary>
/// <param name="Words">At most five words, or nothing.</param>
/// <param name="Level">Low waits, and bad is a danger.</param>
/// <param name="More">The whole sentence, for a tip.</param>
/// <param name="Helper">The place that can help, or 0.</param>
/// <param name="HelperName">Its name, when it is another one than that of the building.</param>
internal sealed record Now(string Words, Level Level = Level.Good, string More = "", int Helper = 0, string HelperName = "");

/// <summary>The frame of each panel of a selection: the head with its line, the parts below it, and the rest behind the arrow.</summary>
internal sealed partial class SelectionPanel
{
    private const float Wide = CommandRow.Room;
    private const float PictureSide = 66;
    private const float AfterPicture = 12;
    private const float MoreSide = 26;
    private const float AgeWide = 34;

    // The top bar and a little land stay free above an open panel.
    private const float OverPanel = 84;
    private const float LeastMore = 90;

    // The arrow stays open for the next thing of the same kind, so the player can read the lives of a whole family.
    private bool _showsPerson;
    private bool _showsThing;

    /// <summary>A panel with nothing special in its head.</summary>
    private VBoxContainer Card(int id, Texture2D picture, Func<string> title, params Control[] parts) => Card(id, picture, title, () => new(""), null, null, parts);

    /// <param name="id">A click on the picture goes there.</param>
    /// <param name="picture">Who or what it is.</param>
    /// <param name="title">Its name.</param>
    /// <param name="now">The line below the name.</param>
    /// <param name="beside">A small part of the head at the right, such as the mood.</param>
    /// <param name="more">What the arrow opens, or null for no arrow.</param>
    /// <param name="parts">All that stands below the head.</param>
    private VBoxContainer Card(int id, Texture2D picture, Func<string> title, Func<Now> now, Control? beside, Func<Control>? more, params Control[] parts) =>
        Card(id, picture, title, now, beside, more, null, parts);

    /// <param name="after">A few small letters behind the name, such as the age. Below a long name, they get a line of their own.</param>
    private VBoxContainer Card(int id, Texture2D picture, Func<string> title, Func<Now> now, Control? beside, Func<Control>? more, Label? after, params Control[] parts)
    {
        var room = Wide - PictureSide - AfterPicture - (more is null ? 0 : MoreSide + AfterPicture) - (beside is null ? 0 : beside.GetCombinedMinimumSize().X + AfterPicture);

        // An Egyptian child has a long name, with the name of the father. It gets a second line, and not a wider panel.
        // A short one is no wider than its letters, so the age stands right behind it.
        var called = title();
        var letters = Mathf.Ceil(Style.Title.GetStringSize(called, fontSize: Style.Part).X) + 1;
        var small = after is null ? 0 : Mathf.Max(AgeWide, after.GetCombinedMinimumSize().X + Style.Near);
        var isBelow = small > AgeWide && letters + small > room;
        var wide = after is null || isBelow ? room : Mathf.Min(letters, room - small);
        Control name = Live(Style.Paragraph(called, wide, Style.Part, Style.TerracottaDark, true), title);
        if (after is not null)
        {
            name = isBelow ? Style.Column(0, name, after) : Style.Row(Style.Near, name, after);
        }
        var words = Style.Column(1, name, Line(now, room));
        (words.SizeFlagsHorizontal, words.SizeFlagsVertical) = (SizeFlags.ExpandFill, SizeFlags.ShrinkCenter);
        var head = Style.Row((int)AfterPicture, new Tile(picture, () => _play.GoTo([id]), PictureSide) { Name = "Picture" }, words);
        head.CustomMinimumSize = new(0, PictureSide);
        if (beside is not null)
        {
            beside.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            head.AddChild(beside);
        }
        var card = Style.Column(Style.Near, head);
        if (more is not null)
        {
            head.AddChild(Arrow(id));
            if (ShowsMore(id))
            {
                card.AddChild(Rest(more()));
            }
        }
        foreach (var part in parts)
        {
            card.AddChild(part);
        }
        return card;
    }

    private bool ShowsMore(int id) => Terra.Play.Selections.Kind.Of(World, id).IsPerson ? _showsPerson : _showsThing;

    private SlotButton Arrow(int id)
    {
        var isOpen = ShowsMore(id);
        return new SlotButton(MoreSide, "", () =>
        {
            if (Terra.Play.Selections.Kind.Of(World, id).IsPerson)
            {
                _showsPerson = !isOpen;
            }
            else
            {
                _showsThing = !isOpen;
            }

            // The arrow is a part of what goes away, so its click ends first.
            Callable.From(Again).CallDeferred();
        }, sign: isOpen ? Sign.Less : Sign.More)
        {
            Name = "More",
            SizeFlagsVertical = SizeFlags.ShrinkBegin,
            AccessibilityName = Texts[isOpen ? "panel.less" : "panel.more"],
            Tip = () => new(Texts[isOpen ? "panel.less" : "panel.more"]),
        };
    }

    // Builds the panel of the same selection again.
    private void Again()
    {
        if (IsInstanceValid(this) && IsInsideTree())
        {
            _shape = default;
            Refresh();
        }
    }

    // What the arrow opens. It is as high as it must be, and a long one gets a scroll.
    private ScrollPart Rest(Control inside)
    {
        var scroll = new ScrollPart(inside) { Name = "Rest", SizeFlagsVertical = SizeFlags.ShrinkBegin };
        _live.Add(() =>
        {
            var others = GetCombinedMinimumSize().Y - scroll.CustomMinimumSize.Y;
            var most = Mathf.Max(LeastMore, GetViewportRect().Size.Y - others - OverPanel - (_play.Steps.Count > 0 ? StepsRoom : 0));
            var high = Mathf.Min(inside.GetCombinedMinimumSize().Y, most);
            if (!Mathf.IsEqualApprox(scroll.CustomMinimumSize.Y, high))
            {
                scroll.CustomMinimumSize = new(0, high);
            }
        });
        return scroll;
    }

    private StateLine Line(Func<Now> now, float room)
    {
        var line = new StateLine { Name = "Now", Room = room };
        TipLayer.For(line, () => now() is { More.Length: > 0 } state ? new(state.More) : new(now().Words));
        var helper = 0;
        _live.Add(() =>
        {
            var state = now();
            line.Set(state.Words, state.Level);
            line.AccessibilityName = state.More.Length > 0 ? state.More : state.Words;
            if (helper == state.Helper)
            {
                return;
            }
            helper = state.Helper;
            var name = state.HelperName.Length > 0 ? state.HelperName : World.TryGet<Building>(new(helper), out var place) ? BuildingWords.Name(World, Texts, place) : "";
            var goal = state.Helper;
            line.LinkTo(goal != 0 && name.Length > 0
                ? StateLine.Link(PictureOf(goal), name, state.HelperName.Length > 0 ? () => _play.GoTo([goal]) : () => Visit(goal)) : null);
        });
        return line;
    }

    // Two columns of meters.
    private static GridContainer Two()
    {
        var grid = Style.Quiet(new GridContainer { Columns = 2 });
        grid.AddThemeConstantOverride("h_separation", 24);
        grid.AddThemeConstantOverride("v_separation", 0);
        return grid;
    }

    private CountList Counts(Func<IReadOnlyList<GoodCount>> find)
    {
        var list = new CountList(_studio, find);
        _live.Add(list.Refresh);
        return list;
    }

    // Only what is wrong: a red triangle and at most four words. The whole sentence is in the tip.
    private HFlowContainer Reasons(Func<IReadOnlyList<(string Words, string More, bool IsDanger)>> find)
    {
        // Two long ones in Spanish need two lines.
        var row = Style.Quiet(new HFlowContainer());
        row.AddThemeConstantOverride("h_separation", Style.Apart);
        row.AddThemeConstantOverride("v_separation", 0);
        var before = "";
        _live.Add(() =>
        {
            var reasons = find();
            var now = string.Join('|', reasons.Select(reason => reason.Words));
            row.Visible = reasons.Count > 0;
            if (now == before)
            {
                return;
            }
            before = now;
            Style.Clear(row);
            foreach (var (words, more, isDanger) in reasons)
            {
                row.AddChild(TipLayer.For(Style.Row(6, new Glyph(isDanger ? Sign.Danger : Sign.Down, isDanger ? 17 : 13, Style.Bad), Style.Text(words)), () => new(more)));
            }
        });
        return row;
    }

    private Texture2D? PictureOf(int thing) =>
        World.TryGet<Building>(new(thing), out var building) ? _studio.Of(building)
        : World.TryGet<Pile>(new(thing), out var pile) ? _studio.Of(pile.Good)
        : World.TryGet<Sim.Wilds.Wild>(new(thing), out var wild) ? _studio.Of(wild.Kind.Good)
        : World.Has<Sim.Terrain.Tree>(new(thing)) ? _studio.Of(Good.Wood)
        : World.TryGet<Terra.Sim.Farming.Plot>(new(thing), out var plot) && World.TryGet<Building>(new(plot.Farm), out var farm) ? _studio.Of(farm)
        : World.TryGet<Terra.Sim.Lives.Grave>(new(thing), out var grave) ? _studio.Of(grave)
        : World.Has<Terra.Sim.Transport.Carrier>(new(thing)) ? _studio.OfCart(World, thing)
        : null;

    // A sentence below the head, for a thing that has only a sentence.
    private Label Say(Func<string?> text) => Until(Style.Paragraph("", Wide, Style.Body), text);

    private static Control Push() => Style.Quiet(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });

    // The player wants to see the place or the person, and not only its panel.
    private void Visit(int thing)
    {
        _play.Selection.Click(thing, false);
        _play.GoTo([thing]);
    }
}
