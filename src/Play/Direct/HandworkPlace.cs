using System.Numerics;
using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Terrain;

namespace Terra.Play.Direct;

// Where the person must go: to the nearest tool, or to the door of a building.
public sealed partial class Handwork
{
    // The nearest place with a tool for this work: its own workplace, or a store.
    private string WhereIs(ToolUse use)
    {
        var place = world.Ours<Building>()
            .Where(item => (item.Component.Kind.Tool == use || Storage.IsStore(world, item.Entity)) && Storage.IsReady(world, item.Entity)
                && world.TryGet<Stock>(item.Entity, out var stock) && GoodKinds.ToolsFor(use).Any(tool => stock.Held[tool] > 0))
            .Select(item => (item.Component.Type, Far: Apart(item.Component.Entrance.Center)))
            .OrderBy(item => item.Far).Take(1).ToArray();
        return place is [var (type, far)] ? texts["hand.tool-at", texts[$"tool.{use}"], texts[$"in.{type}"], far] : "";
    }

    // All work of a building starts at its door, but the wall can be nearer.
    private string ToDoor()
    {
        var here = Cell.Of(_at);
        if (world.TryGet<Resident>(_me, out var resident) && world.TryGet<Building>(new(resident.Home), out var home) && home.Holds(_at))
        {
            // The body is in the own room. There is no door to look for.
            return "";
        }
        foreach (var (entity, building) in world.Ours<Building>())
        {
            var isUseful = !building.Kind.Open && (Sim.Money.Shops.Jobs(world, entity) > 0 || Storage.IsStore(world, entity) || !Storage.IsReady(world, entity) || _body.IsMine(entity));
            if (isUseful && building.Cells().Any(cell => Apart(cell) < Seen))
            {
                return texts[building.Role == Role.Water ? "hand.closer" : "hand.to-door"];
            }
        }
        return "";
    }

    // From the body to the edge of the cell, in metres.
    private float Apart(Cell cell)
    {
        const int half = Land.CellSize / 2;
        var (x, z) = (Math.Max(0, Math.Abs(cell.Center.X - _at.X) - half), Math.Max(0, Math.Abs(cell.Center.Z - _at.Z) - half));
        return new Vector2(x, z).Length() / 1000;
    }

    private int Apart(Position to) => (int)(new Vector2(to.X - _at.X, to.Z - _at.Z).Length() / 1000);
}
