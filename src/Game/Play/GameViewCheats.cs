using Terra.Play.Cheats;
using Terra.Sim.Cheats;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

public sealed partial class GameView
{
    private int _lastCheat = start.World.All<CheatNews>().Select(item => item.Entity.Id).DefaultIfEmpty().Max();

    // All players of a shared city read who used which cheat.
    private void TellCheats(SimWorld world)
    {
        foreach (var (entity, news) in world.All<CheatNews>())
        {
            if (entity.Id > _lastCheat)
            {
                _lastCheat = entity.Id;
                _play.Say(CheatLine.Used(_play.Texts, news.Kind, news.By));
            }
        }
    }
}
