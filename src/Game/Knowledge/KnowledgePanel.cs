using Godot;
using Terra.Game.Interface;
using Terra.Game.Play;
using Terra.Play.Keys;
using Terra.Play.Knowledge;
using Terra.Play.Words;
using Terra.Sim.Civilizations;
using Terra.Sim.Knowledge;

namespace Terra.Game.Knowledge;

/// <summary>
/// The page of the knowledge: what the city knows, what it can learn next, and who knows it. The four families stand
/// beside each other, and the part below explains the chosen piece. The time goes on.
/// </summary>
internal sealed partial class KnowledgePanel : MarblePlate
{
    private const float LeastTop = 62;
    private const float Side = 14;
    private const float Gap = 10;
    private const float Whole = (4 * PieceTile.Wide) + (3 * Gap);
    private const float EndWide = 210;

    // The part below keeps this height, so the tiles do not move when the player chooses another piece.
    private const float DetailHigh = 150;
    private const ulong Milliseconds = 500;

    private readonly PlayState _play;
    private readonly Dictionary<Piece, PieceTile> _tiles = [];
    private readonly Label _summary = Style.Text("", Style.Body, Style.SoftInk);
    private readonly Label _school = Style.Paragraph("", 0);
    private readonly VBoxContainer _about = Style.Column(6);
    private readonly VBoxContainer _does = Style.Column(6);
    private WordButton? _build;
    private string _told = "";
    private string _offered = "";
    private ulong _looked;
    private int[] _selected = [];
    private Piece _shown;

    public KnowledgePanel(PlayState play)
        : base(14)
    {
        _play = play;
        Visible = false;

        // When the player never opens the page, nobody would free the parts that it keeps.
        foreach (var part in Kept)
        {
            AddChild(part);
        }
    }

    public KnowledgePanel()
        : this(null!)
    {
    }

    private Texts Texts => _play.Texts;

    private Control[] Kept => [_summary, _school, _about, _does];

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
            (_looked, _shown) = (Time.GetTicksMsec(), _play.Piece);
            Show(KnowledgeSheet.Of(_play.World, Texts, _play.Clock.Waiting));
        }
        ResetSize();
        var screen = GetViewportRect().Size;
        var top = Mathf.Max(LeastTop, TopBar.End + 6);
        Scale = Vector2.One * Mathf.Min(1, Mathf.Min((screen.X - (2 * Side)) / Size.X, (screen.Y - top - 6) / Size.Y));
        Position = new(Side, top);
    }

    private void Show(KnowledgeSheet sheet)
    {
        // A piece of another people comes only with a trade, and then the page gets one tile more.
        if (!sheet.Cards.Select(card => card.Piece).ToHashSet().SetEquals(_tiles.Keys))
        {
            Build(sheet);
        }
        _summary.Text = sheet.Summary;
        _school.Text = sheet.School;
        _school.CustomMinimumSize = new(Whole - (sheet.NeedsSchool ? EndWide + Gap : 0), 0);
        _school.AddThemeColorOverride("font_color", sheet.Level == Level.Good ? Style.Ink : Style.Of(sheet.Level));
        if (_build is not null)
        {
            _build.Visible = sheet.NeedsSchool;
        }
        foreach (var card in sheet.Cards)
        {
            _tiles[card.Piece].Show(card, card.Piece == _shown);
        }
        if (sheet.Cards.FirstOrDefault(card => card.Piece == _shown) is { } chosen)
        {
            About(chosen);
            Offer(chosen, sheet.NeedsSchool);
        }
    }

    private void Build(KnowledgeSheet sheet)
    {
        // These parts live as long as the page, so they leave the old one before it goes away.
        foreach (var part in Kept)
        {
            part.GetParent()?.RemoveChild(part);
        }
        Style.Clear(this);
        _tiles.Clear();
        var columns = Style.Row((int)Gap);
        foreach (var realm in sheet.Cards.GroupBy(card => card.Realm).OrderBy(group => group.Key))
        {
            var column = Style.Column(5, Style.Text(Texts[$"realm.{realm.Key}"], Style.Name, Style.Ink, true));
            column.CustomMinimumSize = new(PieceTile.Wide, 0);
            foreach (var card in realm)
            {
                var tile = new PieceTile(Books.Opens(Culture.Of(_play.World), PieceKinds.Of(card.Piece)).Count > 0, chosen => _play.OpenKnowledge(chosen.Piece)) { Name = $"Piece{card.Piece}" };
                _tiles[card.Piece] = tile;
                column.AddChild(tile);
            }
            columns.AddChild(column);
        }
        _build = Button("BuildSchool", Sign.Build, Texts["knowledge.build-school"], _play.PlaceSchool);
        _school.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _school.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _about.CustomMinimumSize = new(Whole - EndWide - Gap, DetailHigh);
        _does.CustomMinimumSize = new(EndWide, 0);
        AddChild(Style.Column(
            8, Head(), Style.Row((int)Gap, _school, _build), new PartLine(), columns, Legend(), new PartLine(),
            Style.Row((int)Gap, _about, _does)));
    }

    private HBoxContainer Head()
    {
        _summary.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _summary.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var close = new SlotButton(28, "", _play.ToggleKnowledge, sign: Sign.Close) { IsBare = true, Tip = () => new(Texts["command.close"], Key: Texts.KeyOf(KeyActions.Knowledge)) };
        close.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return Style.Row(12, new Glyph(Sign.Knowledge, 30, Style.TerracottaDark), Style.Text(Texts["knowledge.title"], Style.Head, Style.TerracottaDark, true), _summary, close);
    }

    // The same signs as on the tiles.
    private HBoxContainer Legend()
    {
        var all = Style.Row(6);
        foreach (var (sign, color, name) in ((Sign, Color, string)[])[(Sign.Done, Style.Good, "known"), (Sign.Knowledge, Style.TerracottaDark, "near"), (Sign.KeepBuilding, Style.BronzeDark, "opens")])
        {
            all.AddChild(new Glyph(sign, 16, color) { SizeFlagsVertical = SizeFlags.ShrinkCenter });
            all.AddChild(Style.Text($"{Texts[$"knowledge.legend.{name}"]}   ", Style.Small, Style.SoftInk));
        }
        return all;
    }

    // What the piece gives, who knows it, and how to learn it.
    private void About(PieceCard card)
    {
        var isKnown = card.Nearness == Nearness.Known;
        (string? Text, Color Color, int Size)[] lines =
        [
            (card.Gives, Style.Ink, Style.Body), (card.Story, Style.SoftInk, Style.Small), (card.Who?.Text, card.Who?.IsInDanger == true ? Style.Care : Style.Ink, Style.Small),
            (KnowledgeWords.First(Texts, card), Style.TerracottaDark, Style.Small),
            .. card.Ways.Select(way => ((string?)way, Style.Ink, Style.Small)),
        ];
        var state = Texts[$"knowledge.state.{card.Nearness}"] + (!isKnown && card.Share > 0 ? $". {Texts["knowledge.share", (int)(card.Share * 100)]}" : "");
        var told = $"{card.Name}|{state}|{string.Join('|', lines)}";
        if (told == _told)
        {
            return;
        }
        _told = told;
        Style.Clear(_about);
        var name = Style.Text(card.Name, Style.Name, Style.TerracottaDark, true);

        // Without its width, the text has one letter in each line for a moment, and the whole page jumps.
        var wide = Mathf.Ceil(Style.TitleOf(Style.Name).GetStringSize(card.Name, fontSize: Style.Name).X);
        var small = Style.Paragraph(state, Whole - EndWide - Gap - 12 - wide, Style.Small, isKnown ? Style.Good : Style.SoftInk);
        small.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _about.AddChild(Style.Row(10, name, small));
        foreach (var (text, color, size) in lines.Where(line => line.Text is { Length: > 0 }))
        {
            _about.AddChild(Style.Paragraph(text!, Whole - EndWide - Gap, size, color));
        }
    }

    // What the player can do with the piece now. The button stays the same one while its meaning is the same.
    private void Offer(PieceCard card, bool needsSchool)
    {
        var offered = $"{card.Piece}|{card.Nearness}|{card.IsWish}|{needsSchool}|{string.Join(',', card.Who?.People ?? [])}";
        if (offered == _offered)
        {
            return;
        }
        _offered = offered;
        Style.Clear(_does);
        if (card.Who is { People.Count: > 0 } who)
        {
            _does.AddChild(Button("ShowHolders", Sign.Person, Texts["knowledge.show"], () => _play.Show(who.People), "knowledge.show.help"));
        }
        else if (card.IsWish)
        {
            _does.AddChild(Style.Row(6, new Glyph(Sign.Wish, 20, Style.Terracotta), Style.Paragraph(Texts[needsSchool ? "knowledge.wished.later" : "knowledge.wished"], EndWide - 26, Style.Small)));
        }
        else if (card.Nearness != Nearness.Known && card.IsTaught)
        {
            _does.AddChild(Button("Wish", Sign.Wish, Texts["knowledge.wish"], () => _play.Wish(card.Piece), "knowledge.wish.help"));
        }
    }

    private WordButton Button(string name, Sign sign, string text, Action press, string help = "")
    {
        var inside = Style.Row(8, new Glyph(sign, 20, Style.TerracottaDark), Style.Text(text));
        inside.Alignment = BoxContainer.AlignmentMode.Center;
        var button = new WordButton(inside, press) { Name = name, CustomMinimumSize = new(EndWide, 0), SizeFlagsVertical = SizeFlags.ShrinkBegin };
        return help.Length > 0 ? TipLayer.For(button, () => new(text, Texts[help])) : button;
    }
}
