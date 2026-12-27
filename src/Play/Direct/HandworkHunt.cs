using System.Numerics;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Hunting;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Play.Direct;

// The wild animals in front of the body. They are far away, so the player aims with the look.
public sealed partial class Handwork
{
    // Metres, and the least part of the look that points at the animal.
    private const float InSight = 45;
    private const float Aimed = 0.93f;

    private readonly Ways _ways = new();

    private void Hunt(Vector2 front)
    {
        if (_led != null || !Body.IsAdult(world.Get<Citizen>(_me), world.Now))
        {
            return;
        }
        if (!Hands.HasTool && Thrown() is { } lies)
        {
            if (lies.IsNear)
            {
                _why = lies.Text;
                return;
            }
            _tip = lies.Text;
        }
        var (best, found) = (Aimed, default((Entity Entity, WildHerd Herd, int Animal, float Far)?));
        foreach (var (entity, herd) in world.All<WildHerd>())
        {
            // A person spares the young, and looks at a last pair only to hear the reason.
            foreach (var animal in Herds.Numbers(herd).Where(number => !Herds.IsYoung(herd, number)))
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
        if (Hands.HasTool && !HuntRules.HasSpear(Hands))
        {
            _why = texts["hand.herd-tool"];
            return;
        }
        if (Herds.Spare(group) == 0)
        {
            _why = texts["refusal.Spared"];
            return;
        }
        if (!HuntRules.HasSpear(Hands) && _tip.Length == 0)
        {
            _tip = WhereIs(ToolUse.Spear);
            _lacks = ToolUse.Spear;
        }
        var missing = (int)MathF.Ceiling(apart - (group.Life.Cast / 1000f));
        var name = texts[HuntRules.HasSpear(Hands) || !group.Life.IsSmall ? $"hand.Throw.{group.Type}" : $"hand.Throw.{group.Type}.stone"];
        Offer(
            Act.Throw(target, number), texts["hand.aim", name, HuntWords.Chance(world, texts, _me.Id, Hands.Tool)],
            group.IsRunning(world.Now) ? texts["hand.herd-runs"] : missing > 0 && (HuntRules.HasSpear(Hands) || group.Life.IsSmall) ? texts["hand.herd-closer", missing] : null);
    }

    // The own spear lies in the land, and the animal beside it when the throw hit.
    private (string Text, bool IsNear)? Thrown()
    {
        foreach (var (entity, spear) in world.All<FlyingSpear>())
        {
            if (spear.By == _me.Id && Apart(world.Get<Position>(entity)) is var far)
            {
                // Somebody can have the animal already.
                var isThere = world.All<Prey>().Any(item => item.Component.By == _me.Id);
                // One that is far away, or across a river, is no reason to throw no stone.
                return (world.Now < spear.Lands ? texts["hand.spear-flies"]
                    : texts[!spear.IsHit ? "hand.spear-missed" : isThere ? "hand.spear-hit" : "hand.spear-lies", far], far < InSight && _ways.CanReach(world, Cell.Of(_at), Reach.Goal(world, entity)));
            }
        }
        foreach (var (_, stone) in world.All<FlyingStone>())
        {
            if (stone.By == _me.Id && world.Now >= stone.Lands)
            {
                return (texts[stone.IsHit ? "hand.stone-hit" : "hand.stone-missed"], true);
            }
        }
        return null;
    }
}
