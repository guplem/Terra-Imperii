using Godot;
using Terra.Game.Achievements;
using Terra.Game.Play;
using Terra.Game.Shell;
using Terra.Play.Wishes;
using Terra.Play.Words;
using Terra.Sim.Homes;

namespace Terra.Game.Interface;

/// <summary>
/// What comes after the goals: up to three wishes, the one that the player follows, or the thanks of the people. It makes
/// its parts again only for another wish, so a bar that grows does not blink.
/// </summary>
internal sealed partial class WishPlate : MarblePlate
{
    private const float Wide = 270;
    private const float Picture = 44;
    private const float RowPicture = 36;
    private const string Offers = "offer ";
    private const double ThanksStay = 14;

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private readonly List<(string Key, Label? Words, Meter Bar)> _lines = [];
    private PeopleWish? _granted;
    private string _thanks = "";
    private double _thanksLeft;
    private string? _shown;

    public WishPlate(PlayState play, IconStudio studio)
        : base(12)
    {
        (_play, _studio) = (play, studio);
        Visible = false;
    }

    public WishPlate()
        : this(null!, null!)
    {
    }

    private Texts Texts => _play.Texts;

    public override void _Process(double delta) => _thanksLeft -= IsOpen && !_play.IsMenuOpen ? delta : 0;

    /// <summary>Looks at the world again. It is the time of the wishes when the hints and the goals are over.</summary>
    /// <param name="isTime">The plate has something to say.</param>
    /// <param name="hasRoom">No page takes the left side of the screen.</param>
    public void Refresh(bool isTime, bool hasRoom)
    {
        // A wish that comes true waits until the player can read the thanks, and until the thanks before it are over. The
        // save keeps it in this time.
        if (isTime && hasRoom && !_play.IsMenuOpen && _thanksLeft <= 0 && _play.Wishes.Update(_play.World, Texts) is { } granted)
        {
            // The words stay as they are, also when the person walks away.
            (_granted, _thanks, _thanksLeft) = (granted, WishWords.Thanks(_play.World, Texts, granted), ThanksStay);
            if (Arguments.HasPanels)
            {
                // A film with no panels shows only the world, so nothing could explain the feast.
                _play.Grant(granted);
            }
        }
        IsOpen = isTime && hasRoom && _play.Wishes.IsReady;
        if (!IsOpen)
        {
            _shown = isTime ? _shown : null;
            return;
        }
        var followed = _play.Wishes.Followed;
        var offers = _play.Wishes.Offers;
        var isThanks = _granted is not null && _thanksLeft > 0;
        var now = isThanks ? $"thanks {_thanks}" : followed is not null ? $"follow {followed.Key}" : $"{Offers}{string.Join(' ', offers.Select(wish => wish.Key))}";
        if (now != _shown && !IsUnderMouse(now))
        {
            _shown = now;
            Style.Clear(this);
            _lines.Clear();
            var parts = isThanks ? Thanks(_granted!) : followed is not null ? Following(followed) : List(offers);
            AddChild(parts);

            // Only the words are new. The plate stays, because a plate that goes and comes back would blink.
            parts.Modulate = Colors.Transparent;
            parts.CreateTween().TweenProperty(parts, "modulate", Colors.White, 0.35f);
        }
        foreach (var (key, words, bar) in _lines)
        {
            if ((followed?.Key == key ? followed : offers.FirstOrDefault(offer => offer.Key == key)) is { } wish)
            {
                if (words is not null)
                {
                    words.Text = WishWords.Words(_play.World, Texts, wish);
                }
                bar.Set(wish.Way(_play.World));
            }
        }
        ResetSize();
    }

    // The list never changes below the mouse, because a click could then hit another wish.
    private bool IsUnderMouse(string next) =>
        next.StartsWith(Offers, StringComparison.Ordinal) && _shown?.StartsWith(Offers, StringComparison.Ordinal) == true && GetGlobalRect().HasPoint(GetGlobalMousePosition());

    private VBoxContainer List(IReadOnlyList<Wish> offers)
    {
        var all = Style.Column(2, Head("wish.title"));
        for (var i = 0; i < offers.Count; i++)
        {
            all.AddChild(Offer(offers[i], i));
        }
        if (offers.Count == 0)
        {
            all.AddChild(Style.Paragraph(Texts["wish.none"], Wide, Style.Body));
        }
        return all;
    }

    private WordButton Offer(Wish wish, int number)
    {
        const float width = Wide - RowPicture - 17;
        var bar = new Meter(null, canWarn: false);
        _lines.Add((wish.Key, null, bar));
        var text = Style.Quiet(Style.Column(-2, Style.Paragraph(WishWords.Title(Texts, wish), width, Style.Body), bar));
        return TipLayer.For(
            new WordButton(Style.Quiet(Style.Row(9, PictureOf(wish, RowPicture), text)), () => Follow(Now(wish))) { Name = $"Wish{number}", IsBare = true },
            () => new(WishWords.Title(Texts, wish), WishWords.Words(_play.World, Texts, Now(wish))));
    }

    // The wish can get another place while the plate stays the same.
    private Wish Now(Wish wish) => _play.Wishes.Followed is { } followed && followed.Key == wish.Key
        ? followed
        : _play.Wishes.Offers.FirstOrDefault(offer => offer.Key == wish.Key) ?? wish;

    private VBoxContainer Following(Wish wish)
    {
        var words = Style.Paragraph("", Wide, Style.Body);
        var bar = new Meter(null, canWarn: false);
        _lines.Add((wish.Key, words, bar));
        var name = Style.Paragraph(WishWords.Title(Texts, wish), Wide - Picture - 10, Style.Lead);
        name.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var buttons = Style.Row(8);
        if (wish is PeopleWish)
        {
            buttons.AddChild(Button("wish.show", "WishShow", () => _play.Show((PeopleWish)Now(wish))));
        }
        else if (wish is ComfortWish)
        {
            buttons.AddChild(TipLayer.For(
                new WordButton(Style.Text(Texts["wish.show"], Style.Body), () => _play.Show((ComfortWish)Now(wish))) { Name = "WishShow" },
                () => new(Texts["wish.show"], Texts[((ComfortWish)Now(wish)).Missing is null ? "wish.show.homes" : "wish.show.build"])));
        }
        buttons.AddChild(Button("wish.others", "WishOthers", () => _play.Wishes.Leave()));
        return Style.Column(7, Head("wish.followed"), Style.Row(10, PictureOf(wish), name), words, bar, buttons);
    }

    private VBoxContainer Thanks(PeopleWish wish)
    {
        var words = Style.Paragraph(_thanks, Wide - Picture - 10, Style.Body);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var show = TipLayer.For(new WordButton(Style.Text(Texts["wish.show"], Style.Body), () => _play.ShowGift(wish)) { Name = "WishGift" }, () => new(Texts["wish.show"]));
        return Style.Column(7, Head("wish.thanks"), Style.Row(10, PictureOf(wish), words), Style.Row(8, show));
    }

    private HBoxContainer Head(string title)
    {
        var name = Style.Text(Texts[title], Style.Name, Style.TerracottaDark, true);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var close = new SlotButton(24, "", () => _play.HasGoals = false, sign: Sign.Close) { IsBare = true, Name = "WishClose", Tip = () => new(Texts["wish.close"]) };
        return Style.Row(8, new Glyph(Sign.Wish, 18, Style.Terracotta) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, TipLayer.For(name, () => new(Texts["wish.title"], Texts["wish.title.help"])), close);
    }

    private WordButton Button(string key, string name, Action press) =>
        TipLayer.For(new WordButton(Style.Text(Texts[key], Style.Body), press) { Name = name }, () => new(Texts[key], Texts[$"{key}.help"]));

    private Control PictureOf(Wish wish, float size = Picture) => wish is PeopleWish or ComfortWish
        ? new TextureRect
        {
            Texture = wish is ComfortWish comfort ? _studio.Of(comfort.Good) : _studio.Of(((PeopleWish)wish).Build),
            CustomMinimumSize = new(size, size),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
        }
        : new Medal(size, true);

    private void Follow(Wish wish)
    {
        _play.Wishes.Follow(wish);
        if (wish is PeopleWish people)
        {
            // The player sees at once who asks, and where.
            var speaker = people.Speaker(_play.World);
            _play.GoTo(_play.World.TryGet<Resident>(new(speaker), out var resident) && resident.Home != 0 ? [resident.Home] : [speaker]);
        }
    }
}
