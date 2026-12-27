using Terra.Game.Play;
using Terra.Play.Money;

namespace Terra.Game.Interface;

/// <summary>The coins in the chest of the city. The plate is not there before the first pay.</summary>
internal sealed partial class ChestPlate : MarblePlate
{
    private readonly PlayState _play;
    private readonly BarSign _sign = new(Sign.Coin);
    private readonly Figure _coins = new("0000");

    public ChestPlate()
        : this(null!)
    {
    }

    public ChestPlate(PlayState play)
        : base(0)
    {
        _play = play;
        Name = "Chest";
        CustomMinimumSize = new(0, TopBar.High);
        Visible = false;
        AddChild(TipLayer.For(new WordButton(Style.Row(4, _sign, _coins), () => _play.ToggleChest()) { Name = "OpenChest", IsLink = true }, () => new(
            play.Texts["chest.title", CoinWords.ChestName(play.World, play.Texts)], $"{CoinWords.ChestMore(play.World, play.Texts)}\n{play.Texts["chest.open"]}",
            Key: play.ChestKey)));
    }

    public void Refresh()
    {
        Visible = CoinWords.HasCoins(_play.World);
        if (!Visible)
        {
            return;
        }
        var isShort = CoinWords.IsShort(_play.World);
        _sign.Show(isShort ? Style.Care : null, isShort);
        _coins.Say(CoinWords.Chest(_play.World), isShort ? Style.Care : null);
    }
}
