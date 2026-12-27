using Godot;
using Terra.Play.Money;

namespace Terra.Game.Interface;

/// <summary>Coins as a count: the sign, what is there, and what came and went yesterday. It hides when there is nothing to say.</summary>
internal sealed partial class CoinRow : HBoxContainer
{
    private const float SignSide = 18;
    private readonly Func<CoinCount?> _find;
    private readonly Label _coins = Style.Text("", Style.Body);
    private readonly Label _day = Style.Text("", Style.Small, Style.SoftInk);
    private CoinCount? _shown;

    public CoinRow()
        : this(() => null, "")
    {
    }

    /// <param name="find">The coins of now.</param>
    /// <param name="title">The title of the tip.</param>
    public CoinRow(Func<CoinCount?> find, string title)
    {
        _find = find;
        AddThemeConstantOverride("separation", 5);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Style.Quiet(this);
        AddChild(new Glyph(Sign.Coin, SignSide, Style.SoftInk) { SizeFlagsVertical = SizeFlags.ShrinkCenter });
        AddChild(_coins);
        AddChild(_day);
        TipLayer.For(this, () => new(title, _shown?.More ?? ""));
        Refresh();
    }

    /// <summary>There is nothing to say, so the row stays away.</summary>
    public bool IsEmpty => _shown is null;

    public void Refresh()
    {
        if (_find() is var now && now == _shown && Visible == now is not null)
        {
            return;
        }
        _shown = now;
        Visible = now is not null;
        (_coins.Text, _day.Text) = (now?.Coins ?? "", now?.Day ?? "");
        _day.Visible = _day.Text.Length > 0;
        AccessibilityName = now?.More ?? "";
    }
}
