using Godot;
using Terra.Play.Panels;
using Terra.Sim.Goods;

namespace Terra.Game.Interface;

/// <summary>
/// One count: a picture, a name and a number, such as "Wood 0 of 2". A small sign behind the number says that all of it is
/// there, or that the city has none. The sign keeps its room, so nothing beside it moves.
/// </summary>
internal sealed partial class CountPart : HBoxContainer
{
    private const float SignSide = 14;
    private readonly Label _number = Style.Text("");
    private readonly Glyph _sign = new(Interface.Sign.Warning, SignSide);

    public CountPart()
        : this(new Control(), "")
    {
    }

    /// <param name="picture">The good, or the sign of the coins.</param>
    /// <param name="name">Its name, or nothing when the picture must say it.</param>
    public CountPart(Control picture, string name)
    {
        AddThemeConstantOverride("separation", 5);
        Style.Quiet(this);
        foreach (var part in (Control[])[picture, Style.Text(name, Style.Body, Style.SoftInk), _number, _sign])
        {
            AddChild(part);
        }
        GetChild<Label>(1).Visible = name.Length > 0;
    }

    /// <param name="number">Such as "0 of 2".</param>
    /// <param name="sign">What the number means, or none.</param>
    /// <param name="ink">The color of the sign. A warning colors the number too.</param>
    public void Set(string number, Sign sign, Color ink)
    {
        if (_number.Text != number)
        {
            // "9 of 12" has the room of "12 of 12", so nothing behind it moves with one more digit.
            var widest = number.Split(' ') is [_, var of, var most] ? $"{most} {of} {most}" : number;
            (_number.Text, _number.CustomMinimumSize) = (number, new(Mathf.Ceil(Style.WideOf(widest, Style.Body)), 0));
        }
        _number.AddThemeColorOverride("font_color", sign == Interface.Sign.Warning ? ink : Style.Ink);
        _sign.Modulate = sign == Interface.Sign.None ? Colors.Transparent : Colors.White;
        if (sign != Interface.Sign.None)
        {
            (_sign.Sign, _sign.Color) = (sign, ink);
        }
    }

    public void Set(GoodCount count)
    {
        var (sign, ink) = count.IsShort ? (Interface.Sign.Warning, Style.Care) : count.IsWhole ? (Interface.Sign.Done, Style.Good) : (Interface.Sign.None, Style.Ink);
        Set(count.Number, sign, ink);
        AccessibilityName = $"{count.Name}: {count.Number}. {count.More}".TrimEnd();
    }
}

/// <summary>The goods of a home, a site or a demolition as counts, one behind the other.</summary>
internal sealed partial class CountList : HFlowContainer
{
    private const float PictureSide = 24;
    private const float CoinSide = 18;

    // A full store that goes away gives back ten goods. Their names stand in the tips then.
    private const int MostNames = 6;
    private readonly IconStudio _studio;
    private readonly Func<IReadOnlyList<GoodCount>> _find;
    private readonly List<CountPart> _parts = [];
    private IReadOnlyList<GoodCount> _shown = [];

    public CountList()
        : this(null!, () => [])
    {
    }

    /// <param name="studio">It has the pictures.</param>
    /// <param name="find">The counts of now.</param>
    public CountList(IconStudio studio, Func<IReadOnlyList<GoodCount>> find)
    {
        (_studio, _find) = (studio, find);
        AddThemeConstantOverride("h_separation", Style.Apart);
        AddThemeConstantOverride("v_separation", 2);
        Style.Quiet(this);
        Visible = false;
    }

    public void Refresh()
    {
        var now = _find();
        if (now.SequenceEqual(_shown))
        {
            return;
        }
        if (!now.Select(count => count.Good).SequenceEqual(_shown.Select(count => count.Good)))
        {
            Style.Clear(this);
            _parts.Clear();
            foreach (var count in now)
            {
                // The tip asks for the count of now, because its picture stays while the numbers change.
                var good = count.Good;
                Control picture = good == Good.None ? new Glyph(Interface.Sign.Coin, CoinSide, Style.SoftInk) : TopBar.Picture(_studio.Of(good), PictureSide);
                var part = new CountPart(picture, now.Count > MostNames ? "" : count.Name) { Name = good == Good.None ? "SiteCoins" : $"Good{good}" };
                _parts.Add(part);
                AddChild(TipLayer.For(part, () => _shown.FirstOrDefault(one => one.Good == good) is { } one && (one.More.Length > 0 || now.Count > MostNames) ? new(one.Name, one.More) : new("")));
            }
        }
        _shown = now;
        Visible = now.Count > 0;
        foreach (var (count, part) in now.Zip(_parts))
        {
            part.Set(count);
        }
    }
}
