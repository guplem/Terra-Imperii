using Terra.Sim.Cheats;
using Terra.Sim.Orders;

namespace Terra.Game.Play;

internal sealed partial class PlayState
{
    private bool _hasAgreed;

    public bool HasCheats => CheatRules.IsOn(world);

    /// <summary>The city never used a cheat, and this player did not say yes yet.</summary>
    public bool AsksBeforeCheat => !_hasAgreed && CheatRules.Of(world) is null;

    public void Cheat(CheatKind kind)
    {
        _hasAgreed = true;
        Give([new Cheat(kind, Party?.Mine ?? "")]);
        if (clock.IsPaused)
        {
            Say(texts["cheat.waits"]);
        }
    }
}
