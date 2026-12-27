using Godot;
using Terra.Game.Interface;
using Terra.Game.Play;
using Terra.Play.Money;

namespace Terra.Game.Money;

/// <summary>One control of the budget: its name at the left, and its steps at the right.</summary>
internal sealed partial class LeverView : HBoxContainer
{
    private const float NameWide = 74;
    private const float CoinSide = 16;

    // The tip asks in each picture, and the look into the future takes a moment.
    private const ulong Fresh = 700;
    private readonly PlayState _play;
    private readonly Steps _steps = new();
    private (int Step, ulong At, string Text) _more = (-1, 0, "");
    private int _shown = -1;

    public LeverView(PlayState play, LeverRow row)
    {
        _play = play;
        Name = $"Lever{row.Lever}";
        AddThemeConstantOverride("separation", 5);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var name = Style.Text(row.Name, Style.Body);
        name.CustomMinimumSize = new(NameWide, 0);
        AddChild(name);
        AddChild(new Glyph(row.HasCoins ? Sign.Coin : Sign.None, CoinSide, Style.SoftInk) { CustomMinimumSize = new(row.HasCoins ? CoinSide : 0, CoinSide) });
        AddChild(_steps);
        Show(row);
    }

    public LeverView()
        : this(null!, new(default, "", [], 0, false))
    {
    }

    public void Show(LeverRow row)
    {
        if (row.Chosen == _shown)
        {
            return;
        }
        _shown = row.Chosen;
        (_more, AccessibilityName) = ((-1, 0, ""), $"{row.Name}: {row.Steps.ElementAtOrDefault(row.Chosen)}");
        _steps.Set([.. row.Steps.Select((word, step) => new Step(word, () => _play.Choose(row.Lever, step), $"{row.Lever}{step}", () => new($"{row.Name}: {word}", MoreOf(row, step))))], row.Chosen);
    }

    private string MoreOf(LeverRow row, int step)
    {
        if (_more.Step != step || Time.GetTicksMsec() - _more.At > Fresh)
        {
            _more = (step, Time.GetTicksMsec(), _play.MoreOf(row.Lever, step));
        }
        return _more.Text;
    }
}
