using Godot;
using Terra.Game.Interface;
using Terra.Play.Cities;
using Terra.Play.Civilizations;
using Terra.Play.Maps;
using Terra.Play.Maps.Drawing;
using Terra.Play.Setup;
using Terra.Sim.Civilizations;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;

namespace Terra.Game.Saves;

/// <summary>
/// The page that sets up a game: the lands, a large map with the start of each city, and a card for each city. The choices come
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

        // The field begins with a good name, so nobody has to think of one. An empty field gives it back.
        var proposed = KindOf(setup[GameSetup.People]).Cities!.Of(Random.Shared.NextInt64(1, long.MaxValue));
        var imperium = Style.Field(proposed, SaveHeader.LongestName);
        (imperium.PlaceholderText, imperium.SizeFlagsHorizontal, imperium.SelectAllOnFocus) = (proposed, Control.SizeFlags.ExpandFill, true);

        // Who writes needs no help any more, and it would cover the next lines.
        imperium.FocusEntered += () => TipLayer.Show(null, imperium);
        imperium.AccessibilityName = Texts["setup.imperium"];
        imperium.SetMeta(RobotKey, "setup.imperium");
        void Start()
        {
            Session.Remember(setup);
            Begin(Choices(), CleanName.Of(imperium.Text, SaveHeader.LongestName) is { Length: > 0 } name ? name : proposed);
        }

        // Nobody begins by mistake, so Enter only goes to the button. A second Enter begins.
        StoneButton begin = null!;
        void GoToStart() => begin.CallDeferred(Control.MethodName.GrabFocus);
        imperium.TextSubmitted += _ => GoToStart();

        var map = new LandMap(side, Texts, Choices) { Later = NewLand };
        map.Marks.SayOfPlace = place => setup.SayOfPlace(place, Texts);
        List<LandCard> cards = [.. setup.Choices.Single(choice => choice.Part == SetupPart.Map).Options.Select(place => new LandCard(place, Texts, GoToStart))];

        // The map and the facts show the land, and one line says why it is famous. The sentence about it is in the tip of its name.
        var about = new Tip("");
        var name = TipLayer.For(Style.Text("", high > RoomForHelp ? Style.Page : Style.Head, Style.Ink, true), () => about);
        name.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        var famous = Style.Text("", Style.Lead, Style.SoftInk);
        var size = Style.Text("", Style.Lead);
        var facts = new LandFacts(Texts, words);
        var other = Choice("menu.other-map", () => number.Text = $"{MapCode.Other(MapOf(number.Text), Random.Shared)}", Style.Name);
        other.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        var ofCode = Style.Row(12, TipLayer.For(Middle(Style.Text(Texts["menu.map"], Style.Lead, Style.SoftInk)), () => new(Texts["menu.map"], Texts["menu.new.help"])), number);
        var cities = new CityCards(setup, Texts, words, TipLayer.For(imperium, () => new(Texts["setup.imperium"], Texts["setup.imperium.help"]), isNear: true));
        SetupRow[] ofWorld = [.. setup.Choices.Where(choice => choice.Part == SetupPart.World).Select(choice => new SetupRow(setup, choice, Texts, words))];
        var ofSize = new SetupRow(setup, setup.Choices.Single(choice => choice.Key == GameSetup.Size), Texts, words, () => LandSize.Of(NewLand()).Say(Texts));

        // What counts for the whole world is not a part of a city.
        var behind = Style.Quiet(new MarginContainer { Visible = false });
        behind.AddThemeConstantOverride("margin_top", Style.Near);
        behind.AddChild(Style.Column(Style.Near, [ofCode, .. ofWorld]));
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
        { IsFlush = true, Sign = Sign.More };
        more.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        cities.Beyond = more;

        begin = new StoneButton("menu.begin", Texts[NewWords.Begin], Start, Style.Head, true);

        MapStyle? hand = null;

        // The way to the right goes to the chosen step, because Enter would take another one.
        void Join()
        {
            var beside = cities.Holder ?? more;
            if (beside.IsInsideTree())
            {
                cards.ForEach(card => (card.Holder.FocusNeighborRight, card.Holder.FocusNeighborBottom) = (beside.GetPath(), begin.GetPath()));
            }
        }
        void Show()
        {
            var isNew = setup[GameSetup.Place] == GameSetup.NewLand;
            cards.ForEach(card => card.IsChosen = card.Place == setup[GameSetup.Place]);
            name.Text = Texts[$"place.{setup[GameSetup.Place]}"];
            about = new(name.Text, isNew ? Texts["place.new.help"] : $"{Texts[$"place.{setup[GameSetup.Place]}.help"]}\n{Texts["place.sources"]}");
            (famous.Text, famous.Visible) = (isNew ? "" : Texts[$"place.{setup[GameSetup.Place]}.famous"], !isNew);
            (size.Text, size.Visible, ofSize.Visible) = (isNew ? "" : LandSize.Of(Choices()).Say(Texts), !isNew, isNew);
            other.Visible = ofCode.Visible = isNew;

            var people = KindOf(setup[GameSetup.People]);
            (map.Marks.Mine, map.Hand) = (new(people.Palette!.Band), people.Map!.Value);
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
            setup.See(map.Room, map.Seen, Choices());
            map.Chosen = setup.Chosen;
            map.Marks.Mover = setup.Mover;
            map.Refresh();
            cities.Refresh(map.Marks.Mine, map.Room);
            foreach (var row in ofWorld.Append(ofSize))
            {
                row.Refresh();
            }
            Join();
        }
        map.Finished += Show;

        // The cards may not speak of the land before this one, and a land that is ready already never finishes again.
        number.TextChanged += _ => Show();
        other.Pressed += Show;
        map.Marks.PlaceChosen += place =>
        {
            setup.MoveTo(place);
            Show();
        };
        cities.Changed += Show;
        cities.Grew += part => choices.Follow(part, cities.Stops);
        foreach (var row in ofWorld.Append(ofSize))
        {
            row.Changed += Show;
        }

        // A press gives the keyboard to its card, and that chooses the land, before the card can see that the click was a stray one.
        var meant = setup[GameSetup.Place];
        foreach (var (at, card) in cards.Index())
        {
            card.Pressed += () => meant = card.Place;
            card.Chosen += () =>
            {
                setup[GameSetup.Place] = card.Place;
                Show();
            };
            card.Strayed += () => cards.Single(each => each.Place == meant).Hold();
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
        choices = new ScrollPart(Style.Column(Style.Near, cities, new PartLine(), more, behind));
        var parts = Style.Row(
            Style.Wide,
            Style.Column(Style.Near, lands, BackLink()),
            map,
            Style.Column(Style.Near, name, famous, size, facts, ofSize, other, new PartLine(), choices, begin));
        parts.CustomMinimumSize = new(0, high);
        map.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        Page(Texts[NewWords.Title], parts);
        Show();

        // Later than the page, which gives the keyboard to its first button.
        cards.Single(card => card.IsChosen).Hold();
    }

    // The surprise has the look of Rome, because the page does not tell the people.
    private static CivilizationKind KindOf(string people) => CivilizationKinds.Filled(Enum.TryParse<Civilization>(people, out var civilization) ? civilization : Civilization.Rome);

    private static LineEdit NumberField()
    {
        var number = Style.Field($"{(Session.Folder.Newest is null ? Session.FirstMap : MapCode.Other(0, Random.Shared))}", 9, 110);
        number.Alignment = HorizontalAlignment.Center;
        number.SetMeta(RobotKey, "setup.number");
        number.TextChanged += text =>
        {
            var digits = MapCode.Digits(text);
            if (digits != text)
            {
                number.Text = digits;
                number.CaretColumn = digits.Length;
            }
        };
        return number;
    }

    private static ulong MapOf(string text) => MapCode.Of(text, Session.FirstMap);

    private static Label Middle(Label label)
    {
        label.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        return label;
    }
}
