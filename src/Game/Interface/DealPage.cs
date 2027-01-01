using Godot;
using Terra.Game.Play;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Words;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;

namespace Terra.Game.Interface;

/// <summary>
/// The one window for each deal with a neighbor: what we offer and what we ask for, or what their messenger offers and asks for. It takes
/// the place of the page of the neighbor. <see cref="SquarePart"/> shows what goes on after the send.
/// </summary>
internal sealed partial class DealPage : PageFrame
{
    private const float FlagSize = 34;
    private const int Gap = 8;
    private const float SideWide = (Wide - 26 - (2 * Gap)) / 2;
    private const float ButtonWide = (Wide - Gap) / 2;
    private const float PictureSize = 34;
    private const float StepSide = 22;
    private const float NumberWide = 26;
    private const int Columns = 4;
    private const int TileGap = 6;
    private const int BoardEdge = 9;
    private const float TileWide = (Wide - (2 * BoardEdge) - ((Columns - 1) * TileGap)) / Columns;
    private const int TicksBetweenLooks = 40;

    // After so many ticks without the order in the list, the rules refused it.
    private const int TicksToLeave = 60;

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private (int, DealParts, DealParts, string?, bool?, int?, string?, bool, string?) _seen;
    private long _seenAt = long.MinValue;
    private DealDraft? _sent;
    private long _sentAt;
    private string _shape = "";

    public DealPage(PlayState play, IconStudio studio)
    {
        (_play, _studio) = (play, studio);
        Visible = false;

        // The lines of a new page get their height a moment later. The page takes its place then, and not with the next look:
        // else its buttons move away below a finger that comes down in between.
        MinimumSizeChanged += Put;
    }

    public DealPage()
        : this(null!, null!)
    {
    }

    protected override Texts Texts => _play.Texts;

    private Sim.Core.World World => _play.Whole;

    /// <summary>Builds the page again only when a word changed. The rules answer some times in a second, and after each click.</summary>
    public void Refresh()
    {
        // The panel of the square shows the order now.
        if (_sent?.IsOrdered(World) == true)
        {
            _sent = null;
            _play.ClosePages();
        }
        else if (_sent is not null && World.Now - _sentAt > TicksToLeave)
        {
            _sent = null;
        }
        var offer = _play is { IsOfferOpen: true, Neighbor: { } city } ? DealRows.Waiting(World, city) : null;
        if (_play.IsOfferOpen && offer is null)
        {
            _play.CloseDeals(); // The messenger is gone.
        }
        IsOpen = _play.IsDealsOpen;
        if (!IsOpen)
        {
            _seenAt = long.MinValue;
            return;
        }
        var draft = _play.Draft;

        // The square can be ready or taken down at any moment.
        var now = (draft.City, draft.Gives, draft.Gets, DealGuess.Obstacle(World, Texts, draft), _play.Board, offer, draft.Limit, _sent is not null, DealRows.Leaves(World, Texts, draft.City, draft.IsPresent));
        // A new page takes the button away below a finger that is still down, and the click gets lost.
        if (!Input.IsMouseButtonPressed(MouseButton.Left) && (now != _seen || _seenAt == long.MinValue || Math.Abs(World.Now - _seenAt) > TicksBetweenLooks))
        {
            (_seen, _seenAt) = (now, World.Now);
            if (offer is not null && DealRows.Theirs(World, Texts, draft.City) is { } theirs)
            {
                Look(draft.City, $"{theirs.Person};{string.Join('|', theirs.Gives.Concat(theirs.Gets))};{string.Join('|', theirs.Have)};{string.Join('|', theirs.Yes.Effects.Concat(theirs.No.Effects))};{theirs.Obstacle};{theirs.NeedsSquare}", page => Theirs(page, theirs));
            }
            else
            {
                var (guess, board) = (DealGuess.Of(World, Texts, draft), _play.Board is { } side ? DealBoard.Of(World, Texts, draft, side) : null);
                Look(draft.City, $"{draft.Gives};{draft.Gets};{now.Item4};{guess};{_play.Board};{_sent is not null};{DealRows.Leaves(World, Texts, draft.City, draft.IsPresent)};{string.Join('|', board ?? [])}", page => Ours(page, draft, guess, now.Item4, board));
            }
        }
        Put();
    }

    protected override void Again() => _seenAt = long.MinValue;

    private void Look(int city, string words, Action<VBoxContainer> fill)
    {
        var (level, mood) = RelationWords.Mood(World, Texts, city);
        var shape = $"{city};{level};{mood};{words}";
        if (shape == _shape)
        {
            return;
        }
        _shape = shape;
        Style.Clear(this);
        var face = Style.Row(5, new Glyph(Style.FaceOf(level), 21, Style.Of(level)) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, Style.Text(mood, Style.Small, Style.Of(level)));
        var page = Style.Column(Gap, Head(
            new FlagSign(NeighborNews.FlagOf(World, city), FlagSize), NeighborNews.Name(World, Texts, city), Line(new("", Level.Good, "")), _play.CloseDeals, "Esc", face, hasMore: false));
        page.AddChild(new PartLine());
        fill(page);
        AddChild(page);
    }

    // Our new deal.
    private void Ours(VBoxContainer page, DealDraft draft, GuessLine guess, string? obstacle, IReadOnlyList<DealCard>? board)
    {
        Control[] Side(bool isOffer) => List(Texts[isOffer ? "deal.title.offer" : "deal.title.ask"],
        [
            .. DealWords.Cards(World, Texts, draft.Side(isOffer), isOffer ? draft.Us : draft.City).Select(card => OurCard(draft, card, isOffer)),
            TipLayer.For(new AddPlace(Texts["deal.add"], SideWide, _play.Board == isOffer, () => _play.Board = _play.Board == isOffer ? null : isOffer) { Name = isOffer ? "AddGive" : "AddGet" }, () => new(Texts["deal.add"], Texts["deal.add.help"])),
        ]);
        page.AddChild(Beside(Side(true), Side(false)));
        if (board is not null)
        {
            page.AddChild(Board(draft, board, _play.Board == true));
            return;
        }
        Keeps(page, DealWords.Keeps(Texts, draft.Gives));
        page.AddChild(Guess(guess));
        page.AddChild(new PartLine());
        var (word, help) = draft.IsPresent ? ("deal.send.present", "deal.send.present.help") : ("deal.send.messenger", "deal.send.help");
        var leaves = DealRows.Leaves(World, Texts, draft.City, draft.IsPresent);
        var send = DealLook.Button("SendDeal", Texts["deal.send"], obstacle ?? leaves ?? Texts[word], ButtonWide, () => Send(draft), true, obstacle is not null || _sent is not null);
        var cancel = DealLook.Button("CancelDeal", Texts["deal.cancel"], "", ButtonWide, () =>
        {
            draft.Clear();
            _play.CloseDeals();
        });
        page.AddChild(Style.Row(Gap,
            TipLayer.For(send, () => new(Texts["deal.send"], obstacle ?? Texts[help], DealWords.Cost(World, Texts, draft) ?? "")),
            TipLayer.For(cancel, () => new(Texts["deal.cancel"], Texts["deal.cancel.help"]))));
    }

    // Their messenger waits for the answer.
    private void Theirs(VBoxContainer page, TheirOffer offer)
    {
        if (offer.Words.Length > 0)
        {
            var words = Style.Paragraph(offer.Words, Wide, Style.Lead);
            words.AddThemeFontOverride("font", Style.Title);
            page.AddChild(words);
        }
        Control[] Side(string title, IReadOnlyList<DealCard> cards) => List(Texts[title], cards.Count == 0 ? [Style.Text(TopBar.Capital(Texts["deal.part.nothing"]), Style.Body, Style.SoftInk)] : [.. cards.Select(card => Card(card, Amount(card)))]);
        page.AddChild(Beside(Side("deal.title.they-offer", offer.Gives), Side("deal.title.they-ask", offer.Gets)));
        Keeps(page, offer.Keeps);
        foreach (var line in offer.Have)
        {
            Control sign = line.Part is { } part ? DealLook.Picture(_studio, part, 24) : new Glyph(Sign.Warning, 19, Style.Care);
            page.AddChild(Style.Row(Gap, sign, Style.Paragraph(line.Text, Wide - 34, Style.Body, line.IsShort ? Style.Care : null)));
        }
        page.AddChild(new PartLine());
        if (offer.Risk.Length > 0)
        {
            page.AddChild(Style.Paragraph(offer.Risk, Wide, Style.Small, Style.SoftInk));
        }
        if (offer.NeedsSquare)
        {
            page.AddChild(DealLook.Gold("BuildSquare", Texts["step.Square"], Sign.Build, _play.BuildSquare, new(Texts["step.Square"], Texts["refusal.NeedsSquare"])));
        }

        // The button itself says what the answer does. A tip alone comes too late.
        WordButton Answer(AnswerCard answer, string key, string? obstacle, bool isMain) => TipLayer.For(
            DealLook.Button($"Answer{answer.Choice}", Texts[key], obstacle ?? (answer.Effects.Count > 0 ? string.Join(", ", answer.Effects.Select(effect => effect.Text)) : Texts[$"{key}.line"]), ButtonWide, () => Reply(offer.Person, answer.Choice), isMain, obstacle is not null),
            () => new(Texts[key], obstacle ?? answer.Result, string.Join('\n', answer.Effects.Select(effect => effect.Text))));
        page.AddChild(Style.Row(Gap, Answer(offer.Yes, "deal.accept", offer.Obstacle, true), Answer(offer.No, "deal.refuse", null, false)));
    }

    // Close to the cards of the deal, because it is about one of them.
    private static void Keeps(VBoxContainer page, string words)
    {
        if (words.Length > 0)
        {
            page.AddChild(Style.Paragraph(words, Wide, Style.Small, Style.SoftInk));
        }
    }

    private void Reply(int person, Choice choice)
    {
        _play.Reply(person, choice);
        _play.CloseDeals();
    }

    private static Control[] List(string title, IReadOnlyList<Control> cards) => [Style.Text(title, Style.Body, Style.TerracottaDark), .. cards];

    // Both sides line up, also when one card is higher than the other. The arrows stand beside the first cards.
    private static VBoxContainer Beside(Control[] left, Control[] right)
    {
        var all = Style.Column(6);
        for (var i = 0; i < Math.Max(left.Length, right.Length); i++)
        {
            var arrows = DealLook.Arrows();
            all.AddChild(Style.Row(Gap, Cell(left, i), i == 1 ? arrows : Style.Quiet(new Control { CustomMinimumSize = new(arrows.CustomMinimumSize.X, 0) }), Cell(right, i)));
        }
        return all;
    }

    private static VBoxContainer Cell(Control[] side, int row)
    {
        var cell = Style.Column(0, row < side.Length ? [side[row]] : []);
        cell.CustomMinimumSize = new(SideWide, 0);
        return cell;
    }

    private static Label? Amount(DealCard card) => card.IsGoods ? Strong($"{card.Amount}") : null;

    private static Label Strong(string words)
    {
        var label = Style.Text(words, Style.Lead);
        label.AddThemeFontOverride("font", Style.Strong);
        label.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return label;
    }

    // The picture, the name and what stands at its right end. Its tip says what it means.
    private PanelContainer Card(DealCard card, Control? end)
    {
        var room = SideWide - 14 - PictureSize - 6 - (end is null ? 0 : end.GetCombinedMinimumSize().X + 6);
        var words = Style.Column(-2, Style.Paragraph(card.Name, room, card.IsGoods ? Style.Small : Style.Body));
        words.Alignment = BoxContainer.AlignmentMode.Center;
        words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (card.Line.Length > 0)
        {
            words.AddChild(Style.Paragraph(card.Line, room, Style.Mark, Style.SoftInk));
        }
        var row = Style.Row(6, DealLook.Picture(_studio, card.Part, PictureSize), words);
        if (end is not null)
        {
            row.AddChild(end);
        }
        return TipLayer.For(DealLook.Box(row, 6), () => new(card.Line.Length > 0 ? $"{card.Name}: {card.Line}" : card.Name, card.Text));
    }

    private Control OurCard(DealDraft draft, DealCard card, bool isOffer)
    {
        var id = $"{(isOffer ? "Give" : "Get")}{card.Id}";
        if (!card.IsGoods)
        {
            var one = Card(card, new SlotButton(StepSide, "", () => draft.Remove(isOffer, card.Part), sign: Sign.Close) { Name = $"Out{id}", IsBare = true, SizeFlagsVertical = SizeFlags.ShrinkCenter, Tip = () => new(Texts["deal.out"]) });
            return card.Part.Kind == DealKind.Peace ? Style.Column(3, one, Lengths(draft, card.Part.Seasons)) : one;
        }
        SlotButton Step(string name, Sign sign, int by) => new(StepSide, "", () => draft.Change(isOffer, card.Part, by), sign: sign)
        {
            Name = $"{name}{id}",
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            Tip = () => by < 0 && card.Part.Loads == 1 ? new(Texts["deal.out"]) : new($"{(by < 0 ? "−" : "+")}{card.Part.Load.Amount}"),
        };
        var number = Amount(card)!;
        number.HorizontalAlignment = HorizontalAlignment.Center;
        number.CustomMinimumSize = new(NumberWide, 0);
        return Card(card, Style.Row(1, Step("Less", Sign.Minus, -1), number, Step("More", Sign.Plus, 1)));
    }

    private Steps Lengths(DealDraft draft, int chosen) => new(
    [
        .. Peaces.Lengths.Select(length =>
        {
            var isPossible = DealBoard.IsPossible(World, draft, length);
            return new Step(Texts[$"deal.length.{length}.short"], () => draft.SetPeace(length), $"Peace{length}", () => new(DealWords.Length(Texts, length), Texts[isPossible ? $"deal.length.{length}.help" : "deal.length.running"])) { IsLocked = !isPossible };
        }),
    ], Peaces.Lengths.ToList().IndexOf(chosen), Style.Mark)
    { SizeFlagsHorizontal = SizeFlags.ShrinkBegin };

    // Below both sides, so its tiles are large enough and nothing covers the city.
    private PanelContainer Board(DealDraft draft, IReadOnlyList<DealCard> all, bool isOffer)
    {
        var title = Style.Text(Texts[isOffer ? "deal.board.offer" : "deal.board.ask"], Style.Body, Style.TerracottaDark);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var tiles = Style.Quiet(new GridContainer { Columns = Columns });
        tiles.AddThemeConstantOverride("h_separation", TileGap);
        tiles.AddThemeConstantOverride("v_separation", TileGap);
        foreach (var card in all)
        {
            tiles.AddChild(BoardTile(card, () =>
            {
                draft.Add(isOffer, card.Part);
                _play.Board = null;
            }));
        }
        var close = new SlotButton(StepSide, "", () => _play.Board = null, sign: Sign.Close) { Name = "CloseBoard", IsBare = true, Tip = () => new(Texts["command.close"], Key: "Esc") };
        return DealLook.Box(Style.Column(6, [Style.Row(6, title, close), .. all.Count > 0 ? (Control[])[tiles] : [], .. all.Count == 0 || isOffer ? (Control[])[Style.Paragraph(Texts[all.Count == 0 ? "deal.board.empty" : "deal.board.offer.help"], Wide - (2 * BoardEdge), Style.Small, Style.SoftInk)] : []]), BoardEdge);
    }

    // Two lessons or two places have the same name, so their line says which one it is.
    private WordButton BoardTile(DealCard card, Action press)
    {
        const float room = TileWide - 10;
        Label Middle(string text, int size, Color color)
        {
            var label = Style.Paragraph(text, room, size, color);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            return label;
        }
        var picture = DealLook.Picture(_studio, card.Part, PictureSize);
        picture.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        var inside = Style.Column(0, picture, Middle(card.Name, Style.Small, Style.Ink));
        inside.Alignment = BoxContainer.AlignmentMode.Center;
        if (card.Part.Kind is DealKind.Knowledge or DealKind.Land)
        {
            inside.AddChild(Middle(card.Line, Style.Mark, Style.SoftInk));
        }
        return TipLayer.For(new WordButton(inside, press) { Name = $"Put{card.Id}", Inset = 4, CustomMinimumSize = new(TileWide, 0), AccessibilityName = card.Line.Length > 0 ? $"{card.Name}: {card.Line}" : card.Name },
            () => new(card.Line.Length > 0 ? $"{card.Name}: {card.Line}" : card.Name, card.Text));
    }

    private static HBoxContainer Guess(GuessLine guess)
    {
        var (sign, color) = guess.IsYes switch { true => (Sign.Happy, Style.Good), false => (Sign.Sad, Style.Bad), _ => (Sign.Calm, Style.SoftInk) };
        var words = Style.Paragraph(guess.Words, Wide - 34, Style.Body);
        words.AddThemeFontOverride("font", Style.Strong);
        var lines = Style.Column(0, words);
        if (guess.Reason.Length > 0)
        {
            lines.AddChild(Style.Paragraph(guess.Reason, Wide - 34, Style.Small));
        }
        var row = Style.Row(Gap, new Glyph(sign, 24, color) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, lines);
        row.Name = "Guess";
        return row;
    }

    // The rules answer a moment later. The draft stays until the square has it.
    private void Send(DealDraft draft)
    {
        // In a pause the order waits, and a second click must not send a second one.
        if (_sent is not null)
        {
            return;
        }
        _play.Give([draft.Order]);
        (_sent, _sentAt) = (draft, World.Now);
    }
}
