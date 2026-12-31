using Godot;
using Terra.Game.History;
using Terra.Game.Interface;
using Terra.Game.Play;
using Terra.Play.Keys;
using Terra.Play.Knowledge;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;

namespace Terra.Game.Knowledge;

/// <summary>
/// The page of the knowledge. It shows one group at a time: what the city can learn now, what it knows, or what comes
/// later. The part below explains the chosen piece. The time goes on.
/// </summary>
internal sealed partial class KnowledgePanel : PageFrame
{
    private const float Gap = Wide - (2 * PieceTile.Wide);
    private const float CommandWide = 74;
    private const float PictureSize = 24;

    // Two lines of words keep their room, so the commands stay below the finger when the player chooses another piece.
    private const float WordsHigh = 42;
    private const ulong Milliseconds = 500;
    private static readonly Nearness[] Groups = [Nearness.Near, Nearness.Known, Nearness.Far];

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private readonly Dictionary<Piece, PieceTile> _tiles = [];
    private StateLine _now = new();
    private Nearness _group;
    private string _shape = "";
    private string _told = "";
    private int _helper;
    private ulong _looked;
    private int[] _selected = [];
    private Piece _shown;
    private VBoxContainer _about = new();

    public KnowledgePanel(PlayState play, IconStudio studio)
    {
        (_play, _studio) = (play, studio);
        Visible = false;
        AddChild(_now);
        AddChild(_about);
    }

    public KnowledgePanel()
        : this(null!, null!)
    {
    }

    protected override Texts Texts => _play.Texts;

    /// <summary>Changes the words and the tiles in place, so a click never loses its button.</summary>
    public void Refresh()
    {
        // The panel of a new selection has the same place. Without this, a click on a house does nothing.
        int[] selected = [.. _play.Selection.Items];
        var isNewSelection = IsOpen && selected.Except(_selected).Any();
        _selected = selected;
        if (_play.IsKnowledgeOpen && (_play.Mode == Mode.Leading || isNewSelection))
        {
            _play.ClosePages();
        }
        var isNew = _play.IsKnowledgeOpen && !IsOpen;
        IsOpen = _play.IsKnowledgeOpen;
        if (!IsOpen)
        {
            return;
        }
        if (isNew || _shown != _play.Piece || Time.GetTicksMsec() - _looked >= Milliseconds)
        {
            Look(isNew || _shown != _play.Piece);
        }
        Put();
    }

    protected override void Again() => Look(false);

    private void Look(bool isNewPiece)
    {
        (_looked, _shown) = (Time.GetTicksMsec(), _play.Piece);
        var sheet = KnowledgeSheet.Of(_play.World, Texts, _play.Clock.Waiting);
        var chosen = sheet.Cards.FirstOrDefault(card => card.Piece == _shown);
        if (isNewPiece && chosen is not null)
        {
            // The page opens at the group of the piece.
            _group = chosen.Nearness;
        }
        PieceCard[] cards = [.. sheet.Cards.Where(card => card.Nearness == _group).OrderBy(card => card.Realm)];
        var shape = $"{_group}{HasRest}{sheet.NeedsSchool}{string.Join(',', sheet.Cards.Select(card => $"{card.Piece}{card.Nearness}"))}";
        if (shape != _shape)
        {
            _shape = shape;
            Build(sheet, cards);
        }
        if (_helper != sheet.Now.Helper || _now.AccessibilityName != sheet.Now.More)
        {
            _helper = sheet.Now.Helper;
            Tell(_now, sheet.Now, LinkOf(sheet.Now.Helper));
        }
        foreach (var card in cards)
        {
            _tiles[card.Piece].Show(card, card.Piece == _shown);
        }
        if (cards.Length > 0)
        {
            About(chosen, sheet.NeedsSchool);
        }
        else
        {
            Nothing();
        }
    }

    private WordButton? LinkOf(int school) => _play.World.TryGet<Building>(new(school), out var place)
        ? StateLine.Link(_studio.Of(place), BuildingWords.Name(_play.World, Texts, place), () => _play.Show([school])) : null;

    private void Build(KnowledgeSheet sheet, PieceCard[] cards)
    {
        Style.Clear(this);
        _tiles.Clear();
        (_told, _helper) = ("", -1);
        _now = Line(sheet.Now);
        TipLayer.For(_now, () => new(_now.AccessibilityName));
        var grid = Style.Quiet(new GridContainer { Columns = 2 });
        grid.AddThemeConstantOverride("h_separation", (int)Gap);
        grid.AddThemeConstantOverride("v_separation", 0);
        foreach (var card in cards)
        {
            var tile = new PieceTile(card is { Nearness: Nearness.Near, Count: { } count } ? StatisticSigns.Picture(_studio, count.Statistic, PieceTile.SignSize) : null, Books.Opens(Culture.Of(_play.World), PieceKinds.Of(card.Piece)).Count > 0, chosen => _play.OpenKnowledge(chosen.Piece)) { Name = $"Piece{card.Piece}" };
            _tiles[card.Piece] = tile;
            grid.AddChild(tile);
        }
        var steps = new Steps([.. Groups.Select(group => new Step(
            Texts[$"knowledge.{group}", sheet.Cards.Count(card => card.Nearness == group)],
            () =>
            {
                // The part below then explains a piece of this group.
                (_group, _shape) = (group, "");
                if (sheet.Cards.Where(card => card.Nearness == group).OrderBy(card => card.Realm).FirstOrDefault() is { } first)
                {
                    _play.OpenKnowledge(first.Piece);
                }
                Callable.From(Again).CallDeferred();
            }, $"Group{group}", () => new(Texts[$"knowledge.state.{group}"])))], Array.IndexOf(Groups, _group))
        { SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        AddChild(Style.Column(
            6, Head(new Glyph(Sign.Knowledge, 28, Style.TerracottaDark), Texts["knowledge.title"], _now, _play.ToggleKnowledge, Texts.KeyOf(KeyActions.Knowledge)),
            new PartLine(), steps, grid, new PartLine(), _about = Style.Column(5)));
    }

    // What the piece gives, what it costs, and what the player can do with it now.
    private void About(PieceCard? card, bool needsSchool)
    {
        var told = card is null ? "" : $"{card}|{string.Join('|', card.Count?.Parts ?? [])}|{string.Join('|', card.Ways)}|{string.Join('|', card.Needs)}|{needsSchool}|{HasRest}";
        if (told == _told || card is null || Input.IsMouseButtonPressed(MouseButton.Left))
        {
            return;
        }
        _told = told;
        Style.Clear(_about);
        var name = Style.Text(card.Name, Style.Name, Style.TerracottaDark, true);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _about.AddChild(name);
        var first = KnowledgeWords.First(Texts, card);
        var words = Style.Column(3, Style.Paragraph(card.Gives, Wide));
        words.CustomMinimumSize = new(Wide, WordsHigh);
        if (first is not null)
        {
            words.AddChild(Style.Row(6, new Glyph(Sign.Warning, 16, Style.Care), Style.Paragraph(first, Wide - 24, Style.Small, Style.Care)));
        }
        if (card.Count is { } count)
        {
            words.AddChild(Count(count));
        }
        _about.AddChild(words);
        if (HasRest)
        {
            // Who brought it, or all ways to learn it.
            string?[] rest = [card.Story, .. card.Ways];
            _about.AddChild(Rest(Style.Column(3, [.. rest.Where(line => line is { Length: > 0 }).Select(line => Style.Paragraph(line!, Wide, Style.Small, Style.SoftInk))])));
        }
        var row = new CommandRow();
        row.Set([.. Offers(card, needsSchool)]);
        if (row.GetChildCount() > 1)
        {
            _about.AddChild(new PartLine());
            _about.AddChild(row);
        }
    }

    // An empty group has no piece to explain, so the last one goes away.
    private void Nothing()
    {
        if (_told != "-")
        {
            _told = "-";
            Style.Clear(_about);
            _about.AddChild(Style.Paragraph(Texts["knowledge.nothing"], Wide, Style.Body, Style.SoftInk));
        }
    }

    // What brings the piece and how far it is. When the school helped, both parts have their own number, so nobody mixes them.
    private VBoxContainer Count(PieceCount count)
    {
        var name = Style.Text(count.Name);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var number = Style.Text(count.Number);
        number.AddThemeFontOverride("font", Style.Strong);
        var bar = new CountBar();
        bar.Set(count.Way);
        var all = Style.Column(4, Style.Row(Style.Near, StatisticSigns.Picture(_studio, count.Statistic, PictureSize), name, number), bar);
        (all.Name, all.AccessibilityName) = ("PieceCount", $"{count.Name}: {count.Number}");
        if (count.Parts.Count > 0)
        {
            all.AddChild(Style.Row(Style.Apart, [.. count.Parts.Select(part => Style.Row(Style.Tight, new CountSample(part.Source), Style.Text(part.Words, Style.Small, Style.SoftInk)))]));
        }
        foreach (var line in ((string?[])[count.Lesson, count.Idle]).OfType<string>().Where(line => line.Length > 0))
        {
            all.AddChild(Style.Paragraph(line, Wide, Style.Small, Style.SoftInk));
        }
        return all;
    }

    private IEnumerable<CommandButton> Offers(PieceCard card, bool needsSchool)
    {
        // Where no practice helps, the button stays gray at its place, so the next one never moves below the pointer.
        if (card.Practice is null && card.Count is { } count)
        {
            yield return new(Sign.Wish, Texts["verb.Practice"], "", () => { }, CommandWide) { Name = "PracticeOff", IsOff = true, Tip = () => new(Texts["knowledge.practice"], KnowledgeWords.First(Texts, card) ?? count.Lesson) };
        }
        if (card.Practice is { } practice)
        {
            yield return new(Sign.Wish, Texts["verb.Practice"], "", () => _play.Practice(practice), CommandWide)
            {
                Name = "Practice",
                IsActive = card.IsPracticed,
                Tip = () => new($"{Texts[$"practice.{practice}"]}: {Texts[card.IsPracticed ? "knowledge.practiced" : "knowledge.practice"]}",
                    $"{Texts[card.IsPracticed ? "knowledge.practiced.help" : "knowledge.practice.help"]}{(needsSchool ? $" {Texts["knowledge.practice.later"]}" : "")}"),
            };
        }
        if (needsSchool)
        {
            yield return new(Sign.Build, Texts["verb.Build"], "", _play.PlaceSchool, CommandWide) { Name = "BuildSchool", Tip = () => new(Texts["knowledge.build-school"], Texts["knowledge.no-school"]) };
        }
    }
}
