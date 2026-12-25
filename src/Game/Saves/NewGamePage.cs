using System.Globalization;
using Godot;
using Terra.Game.Interface;
using Terra.Play.Cities;
using Terra.Play.Civilizations;
using Terra.Play.Maps;
using Terra.Play.Maps.Drawing;
using Terra.Play.Setup;
using Terra.Sim.Civilizations;
using Terra.Sim.Terrain;

namespace Terra.Game.Saves;

/// <summary>
/// The page that sets up a game: the lands, a large map with the start of each city, and a row for each city. The rows come
/// from <see cref="GameSetup"/>. Each choice has a value already, so the button "Start" is enough.
/// </summary>
internal abstract partial class MenuLayer
{
    // The page is wide, and it leaves the city visible around it. The map takes the room that the other parts leave.
    private const float WidestPage = 1330;
    private const float HighestPage = 700;
    private const float SmallestMap = 320;
    private const float LargestMap = 600;
    private const float SmallestSide = 340;
    private const float RoomForHelp = 540;
    private const int LandGap = 4;
    private const float AboutLine = 24;

    protected void ShowNew()
    {
        var room = PageRoom;
        var (wide, high) = (Mathf.Min(room.X, WidestPage), Mathf.Min(room.Y, HighestPage) - TitleHeight);
        var side = Mathf.Clamp(Mathf.Min(high, wide - LandCard.Width - SmallestSide - (2 * Style.Wide)), SmallestMap, LargestMap);

        // The map and the button below the words end at one line.
        high = side > RoomForHelp ? side : Mathf.Max(high, side);
        var words = Mathf.Max(SmallestSide, wide - LandCard.Width - side - (2 * Style.Wide));
        var setup = Session.Setup();
        var luck = (ulong)Random.Shared.Next();
        var number = NumberField();
        GameChoices Choices() => setup.Choose(MapOf(number.Text), luck);
        GameChoices NewLand() => GameChoices.Land(MapOf(number.Text)) with { Scale = Enum.Parse<LandScale>(setup[GameSetup.Size], true) };
        void Start()
        {
            Session.Remember(setup);
            Begin(Choices());
        }
        number.TextSubmitted += _ => Start();

        var map = new LandMap(side, Texts, Choices) { Later = NewLand };
        List<LandCard> cards = [.. setup.Choices.Single(choice => choice.Part == SetupPart.Map).Options.Select(place => new LandCard(place, Texts, Start))];

        var name = Style.Text("", high > RoomForHelp ? Style.Page : Style.Head, Style.Ink, true);
        var about = Style.Sentence("", words, Style.Lead);
        var size = Style.Text("", Style.Body);
        var facts = new LandFacts(Texts, words);
        var other = Choice("menu.other-map", () => number.Text = $"{Other(MapOf(number.Text))}", Style.Name);
        var ofNumber = Style.Row(12, Middle(Style.Text(Texts["menu.map"], Style.Lead)), number, other);
        var help = Style.Sentence("", words, Style.Small, Style.SoftInk);
        List<SetupRow> rows = [.. setup.Choices.Where(choice => choice.Part is not (SetupPart.Map or SetupPart.Land) && (choice.Part != SetupPart.Neighbor || setup.HasNeighborRows)).Select(choice => new SetupRow(setup, choice, Texts, words, high > RoomForHelp))];
        var ofSize = new SetupRow(setup, setup.Choices.Single(choice => choice.Key == GameSetup.Size), Texts, words, false, () => LandSize.Of(NewLand()).Say(Texts));
        rows.Add(ofSize);
        SetupRow[] Rows(SetupPart part) => [.. rows.Where(row => setup.Choices.Single(choice => choice.Key == row.Key).Part == part)];

        // A button for more is there only when a part of the game has a choice for it.
        var behind = Style.Quiet(new MarginContainer { Visible = false });
        behind.AddThemeConstantOverride("margin_top", Style.Near);
        behind.AddChild(Style.Column(Style.Near, [.. Rows(SetupPart.More)]));
        StoneButton more = null!;
        ScrollPart choices = null!;
        more = new("setup.more", Texts["setup.more"], () =>
        {
            behind.Visible = !behind.Visible;
            (more.Text, more.Sign) = (Texts[behind.Visible ? "setup.less" : "setup.more"], behind.Visible ? Sign.Less : Sign.More);
            if (behind.Visible)
            {
                choices.MoveTo(more);
            }
        }, Style.Name, ButtonKind.Quiet)
        { IsFlush = true, Sign = Sign.More, Visible = Rows(SetupPart.More).Length > 0 };
        more.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;

        var begin = new StoneButton("menu.begin", Texts[NewWords.Begin], Start, Style.Head, true);

        MapStyle? hand = null;
        void Show()
        {
            var isNew = setup[GameSetup.Place] == GameSetup.NewLand;
            cards.ForEach(card => card.IsChosen = card.Place == setup[GameSetup.Place]);
            name.Text = Texts[$"place.{setup[GameSetup.Place]}"];
            Style.Say(about, Texts[$"place.{setup[GameSetup.Place]}.help"], words);
            // The number of a new land needs its own room below, so its sentence is short.
            about.CustomMinimumSize = new(about.CustomMinimumSize.X, (isNew ? 1 : 2) * AboutLine);
            (size.Text, size.Visible, ofSize.Visible) = (isNew ? "" : LandSize.Of(Choices()).Say(Texts), !isNew, isNew);
            Style.Say(help, Texts[isNew ? "menu.new.help" : "place.sources"], words);
            ofNumber.Visible = isNew;

            var people = KindOf(setup[GameSetup.People]);
            (map.Mine, map.Hand) = (new(people.Palette!.Band), people.Map!.Value);
            if (hand != map.Hand)
            {
                hand = map.Hand;
                cards.Skip(1).ToList().ForEach(card => card.Picture = LandMap.TextureOf(LandMap.Opened(RealPlaces.PictureOf(card.Place, map.Hand))));
            }
            // The first card is the new land. The map draws it, so its picture can come later.
            // On a map to explore, it would tell what the large one hides. The cards of the real Earth keep theirs: everybody can know it.
            var isKnown = Choices().Vision.IsMapKnown;
            if (map.TryCardOf(NewLand(), out var card) || !isKnown)
            {
                cards[0].Picture = isKnown ? card : null;
            }
            facts.Show(map.Facts, isKnown);
            map.Refresh();
            var isFull = map.Room is { } room && room < setup.NeighborCount;
            foreach (var row in rows.Except(Rows(SetupPart.Neighbor)))
            {
                row.Refresh(CityFlag.Ours(map.Mine.ToHtml(false)), !isFull || row.Key != GameSetup.Neighbors ? null
                    : map.Room == 0 ? Texts["setup.neighbors.no-room"] : Texts["setup.neighbors.room", map.Room!.Value]);
                row.ShowFlags(setup.NeighborCount, map.Room);
                if (row.Key is GameSetup.NeighborSkill or GameSetup.NeighborTrait)
                {
                    // Nobody lives there, so nobody plans.
                    row.Show(true, setup.NeighborCount > 0 && map.Room != 0);
                }
            }

            // The rows that nobody needs are away. They come and go below the number, so nothing moves under the mouse.
            foreach (var (place, row) in Rows(SetupPart.Neighbor).Index())
            {
                row.Refresh(CityFlag.Of(place));
                row.Show(place < setup.NeighborCount, map.Room is null || place < map.Room);
            }
        }
        map.Finished += Show;
        rows.ForEach(row => row.Changed += Show);
        foreach (var (at, card) in cards.Index())
        {
            card.Chosen += () =>
            {
                setup[GameSetup.Place] = card.Place;
                Show();
            };
            card.Strayed += () => cards.Single(each => each.IsChosen).Hold();
            card.Moved += step =>
            {
                var isThere = at + step >= 0 && at + step < cards.Count;
                if (isThere)
                {
                    cards[at + step].Hold();
                }
                return isThere;
            };
        }

        var lands = new ScrollPart(Style.Column(LandGap, [.. cards]));
        choices = new ScrollPart(Style.Column(2, [.. Rows(SetupPart.City), .. Rows(SetupPart.Neighbor), new PartLine(), more, behind, help]));
        var parts = Style.Row(
            Style.Wide,
            Style.Column(Style.Near, lands, BackLink()),
            map,
            Style.Column(Style.Near, name, Style.Column(2, about, size, ofSize), facts, ofNumber, choices, begin));
        parts.CustomMinimumSize = new(0, high);
        map.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        Page(Texts[NewWords.Title], parts);
        var beside = rows.Except([ofSize]).Select(row => row.Holder).OfType<Control>().FirstOrDefault() ?? begin;
        cards.ForEach(card => (card.Holder.FocusNeighborRight, card.Holder.FocusNeighborBottom) = (beside.GetPath(), begin.GetPath()));
        Show();

        // Later than the page, which gives the keyboard to its first button.
        cards.Single(card => card.IsChosen).Hold();
    }

    // The surprise has the look of Rome, because the page does not tell the people.
    private static CivilizationKind KindOf(string people) => CivilizationKinds.Filled(Enum.TryParse<Civilization>(people, out var civilization) ? civilization : Civilization.Rome);

    private static LineEdit NumberField()
    {
        var number = Style.Field($"{(Session.Folder.Newest is null ? Session.FirstMap : Other())}", 9, 110);
        number.Alignment = HorizontalAlignment.Center;
        number.SetMeta(RobotKey, "setup.number");
        number.TextChanged += text =>
        {
            var digits = string.Concat(text.Where(char.IsAsciiDigit));
            if (digits != text)
            {
                number.Text = digits;
                number.CaretColumn = digits.Length;
            }
        };
        return number;
    }

    private static ulong MapOf(string text) => ulong.TryParse(text, CultureInfo.InvariantCulture, out var map) ? map : Session.FirstMap;

    private static Label Middle(Label label)
    {
        label.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        return label;
    }
}
