using Godot;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Lives;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;
using Terra.Sim.Transport;
using Tree = Terra.Sim.Terrain.Tree;

namespace Terra.Game.Play;

/// <summary>What the check of the motion needs from the game: its buildings, its roofs, and the name of each thing.</summary>
public sealed partial class GameView
{
    internal IReadOnlyList<(BuildingType Type, Vector3 Place)> Buildings =>
        [.. _city.Views.Values.Select(view => (view.Building.Type, view.Position)), .. City.Bridges.Values.Select(bridge => (bridge.Building.Type, bridge.Position))];

    /// <summary>True keeps every roof closed. False opens the ones near the camera, as in play.</summary>
    internal void CloseRoofs(bool isClosed)
    {
        _city.OnlyOpen = isClosed ? 0 : null;
        _people.Camera = _people.Camera with { Near = isClosed };
    }

    /// <summary>The name and the place of the thing at a pixel.</summary>
    internal (string Name, Vector3 Place) WhatIsAt(Camera3D camera, Vector2 pixel)
    {
        var aim = _pointer.At(camera, pixel);
        var entity = new Entity(aim.Target);
        if (aim.Target == 0)
        {
            if (camera.GlobalPosition.DistanceTo(aim.Ground) > 2_000)
            {
                return ("sky", aim.Ground);
            }
            return (land.DepthAt(aim.Ground.X, aim.Ground.Z) > 0 ? "water" : "ground", aim.Ground);
        }
        var name = world.TryGet<Building>(entity, out var building) ? building.Type.ToString().ToLowerInvariant()
            : world.Has<Tree>(entity) ? "tree"
            : world.Has<Citizen>(entity) ? "person"
            : world.Has<StoneOutcrop>(entity) ? "stone"
            : world.TryGet<Wild>(entity, out var wild) ? wild.Type.ToString().ToLowerInvariant()
            : world.Has<Grave>(entity) ? "grave"
            : world.Has<Pile>(entity) ? "goods"
            : world.Has<Carrier>(entity) ? "cart" : "thing";
        var at = world.TryGet<Position>(entity, out var place) ? new Vector2(place.X / 1000f, place.Z / 1000f)
            : _city.Views.TryGetValue(aim.Target, out var view) ? new(view.Position.X, view.Position.Z)
            : new(aim.Ground.X, aim.Ground.Z);
        return (name, new(at.X, land.HeightAt(at.X, at.Y), at.Y));
    }
}
