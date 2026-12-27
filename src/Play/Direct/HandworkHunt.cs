using System.Numerics;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Hunting;

namespace Terra.Play.Direct;

// The wild animals in front of the body. They are far away, so the player aims with the look.
public sealed partial class Handwork
{
    // Metres, and the least part of the look that points at the animal.
    private const float InSight = 45;
    private const float Aimed = 0.93f;

    private void Hunt(Vector2 front)
    {
        if (_led != null || !Body.IsAdult(world.Get<Citizen>(_me), world.Now) || (Hands.HasTool && !HuntRules.HasSpear(Hands)))
        {
            return;
        }
        var (best, found) = (Aimed, default((Entity Entity, WildHerd Herd, int Animal, float Far)?));
        foreach (var (entity, herd) in world.All<WildHerd>())
        {
            foreach (var animal in Herds.Numbers(herd))
            {
                var spot = Herds.Spot(herd, animal, world.Now);
                var way = new Vector2(spot.X - _at.X, spot.Z - _at.Z) / 1000;
                var far = way.Length();
                if (far is > 0.01f and < InSight && Vector2.Dot(way / far, front) - (far / InSight / 20) is var score && score > best)
                {
                    (best, found) = (score, (entity, herd, animal, far));
                }
            }
        }
        if (found is not var (target, group, number, apart))
        {
            return;
        }
        // The own spear still lies in the land: the player fetches this one, and no other.
        if (!HuntRules.HasSpear(Hands) && _tip.Length == 0 && !world.All<FlyingSpear>().Any(item => item.Component.By == _me.Id))
        {
            _tip = WhereIs(ToolUse.Spear);
            _lacks = ToolUse.Spear;
        }
        var missing = (int)MathF.Ceiling(apart - (group.Life.Cast / 1000f));
        var name = texts[$"hand.Throw.{group.Type}"];
        Offer(
            Act.Throw(target, number), texts["hand.aim", name, HuntWords.Chance(world, texts, _me.Id, Hands.Tool)],
            group.IsRunning(world.Now) ? texts["hand.herd-runs"] : missing > 0 && (HuntRules.HasSpear(Hands) || group.Life.IsSmall) ? texts["hand.herd-closer", missing] : null);
    }
}
