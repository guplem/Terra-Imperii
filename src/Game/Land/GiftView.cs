using Godot;
using Terra.Game.Life;
using Terra.Game.Shell;
using Terra.Play.Build;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;
using Terra.Sim.Work;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Land;

/// <summary>
/// Shows on the ground where a building that lives from the land finds what it needs, while the player holds one. The trees, plants and
/// animals that it would take shine, also weakly for a building that the player looks at. The colors come and go softly.
/// </summary>
internal sealed partial class GiftView(SimWorld world, WoodAnswers wood, WildAnswers wild, WildHerdsView herds) : Node
{
    private const float Seconds = 0.25f;

    // Who only looks at a building that stands sees its things weakly.
    private const float Weak = 0.45f;

    // The trees change slowly, and a new picture must not blink. In seconds.
    private const double Pause = 5;

    private static readonly Dictionary<LandWish, (Color Good, Color Fair)> Colors = new()
    {
        [LandWish.Water] = (new("2a7df0"), new("62b6e8")),
        [LandWish.Wood] = (new("2f9a1e"), new("e0a81c")),
        [LandWish.Game] = (new("2f9a1e"), new("e0a81c")),
        [LandWish.Gather] = (new("2f9a1e"), new("e0a81c")),
        [LandWish.Soil] = (new("2f9a1e"), new("e0a81c")),
        [LandWish.Grazing] = (new("2f9a1e"), new("e0a81c")),
    };

    private readonly ImageTexture _picture = new();
    private readonly ImageTexture _camp = new();
    private readonly ImageTexture _sources = new();
    private Task<GiftPicture>? _work;
    private LandWish _made;
    private LandWish _wish;
    private Good _lacking;
    private GiftPicture? _shown;
    private long _seen = -1;
    private double _age;
    private float _strength;
    private float _woodLight;
    private float _sourceLight;
    private Building? _woodCamp;
    private Building? _gatherCamp;
    private (Building, long) _hunted;
    private IReadOnlyList<WildSource>? _found;

    /// <summary>The plan in the hand of the player, or null.</summary>
    public Building? Plan { get; set; }

    /// <summary>The building that the player looks at, when nothing is in the hand.</summary>
    public (Building Building, Entity Entity)? Looked { get; set; }

    /// <summary>What the player holds, also when it has no place yet.</summary>
    public BuildingType? Held { get; set; }

    public GiftView()
        : this(null!, null!, null!, null!)
    {
    }

    public override void _Ready()
    {
        Hide();
        // The water never changes, so the first well finds its picture ready.
        Begin(LandWish.Water);
    }

    public override void _ExitTree() => Hide();

    public override void _Process(double delta)
    {
        wild.Hold(Held);
        var wish = Held is { } held ? GiftPicture.Of(world, held) : LandWish.None;
        _age += delta;
        Make(wish);
        var isOn = wish != LandWish.None && wish == _made && _shown is not null;
        _strength = Mathf.MoveToward(_strength, isOn ? 1 : 0, (float)delta / Seconds);
        if (_shown is { } picture)
        {
            var scale = new Vector2(1 / (picture.Width * picture.Step), 1 / (picture.Height * picture.Step));
            RenderingServer.GlobalShaderParameterSet("gift_place", new Vector4(scale.X, scale.Y, (picture.Step / 2) - picture.First, _strength));
        }
        Shine((float)delta);
    }

    // The picture of the water stays for the whole game. The others follow the trees and the animals.
    private void Make(LandWish wish)
    {
        if (_work is { IsCompleted: true } done)
        {
            _work = null;
            // The colors of the last wish must be gone before the next ones come.
            var isOld = wish == LandWish.Gather && wild.Lacking(world) != _lacking;
            if (wish != LandWish.None && (wish != _wish || isOld))
            {
                // The player already holds another building, so nobody needs this picture.
            }
            else if (_strength <= 0 || _made == _wish)
            {
                Take(done.GetAwaiter().GetResult());
            }
            else
            {
                _work = done;
            }
        }
        if (wish == LandWish.None || _work is not null)
        {
            return;
        }
        var now = wish switch
        {
            LandWish.Game => world.Revision<Sim.Herding.WildHerd>(),
            LandWish.Gather => world.Revision<Wild>() + world.Revision<Building>(),
            LandWish.Soil => world.Revision<Building>() + world.Revision<Sim.Farming.Field>(),
            _ => world.Revision<Sim.Terrain.Tree>() + world.Revision<Building>() + world.Revision<Sim.Farming.Field>(),
        };
        if (wish != _wish || (wish == LandWish.Gather && wild.Lacking(world) != _lacking) || _shown is null || (wish != LandWish.Water && now != _seen && _age > Pause))
        {
            (_seen, _age) = (now, 0);
            Begin(wish);
        }
    }

    // The screen changes its world in each tick, so the thread gets a copy.
    private void Begin(LandWish wish)
    {
        _wish = wish;
        var lacking = _lacking = wish == LandWish.Gather ? wild.Lacking(world) : Good.None;
        var copy = world.Copy([]);
        _work = Closing.Work(() => GiftPicture.Make(copy, wish, lacking));
    }

    private void Take(GiftPicture picture)
    {
        (_shown, _made) = (picture, _wish);
        _picture.SetImage(Image.CreateFromData(picture.Width, picture.Height, false, Image.Format.R8, picture.Shades));
        RenderingServer.GlobalShaderParameterSet("gift_map", _picture);
        RenderingServer.GlobalShaderParameterSet("gift_good", Colors[_made].Good);
        RenderingServer.GlobalShaderParameterSet("gift_fair", Colors[_made].Fair);
    }

    // The things that the building would take shine: the plan in the hand, or else the building that the player looks at.
    private void Shine(float delta)
    {
        var (building, self, strength) = Held is not null
            ? (Plan, default(Entity), 1f)
            : Looked is { } looked ? (looked.Building, looked.Entity, Weak) : (null, default, 0f);
        var role = building?.Role;

        var woodCamp = role == Role.Wood ? building : null;
        if (woodCamp is not null && woodCamp != _woodCamp)
        {
            _woodCamp = woodCamp;
            _camp.SetImage(Image.CreateFromData(WoodNear.Side, WoodNear.Side, false, Image.Format.R8, wood.Nearness(world, woodCamp)));
            RenderingServer.GlobalShaderParameterSet("camp_map", _camp);
        }
        _woodLight = Mathf.MoveToward(_woodLight, woodCamp is null ? 0 : strength, delta / Seconds);
        Place("camp_place", _woodCamp, _woodLight);

        var gathers = role == Role.Gather ? building : null;
        if (gathers is not null && wild.Of(world, gathers, self) is var found && found != _found)
        {
            _found = found;
            _gatherCamp = gathers;
            _sources.SetImage(Image.CreateFromData(WildSource.Side, WildSource.Side, false, Image.Format.R8, WildNear.Shine(gathers, found)));
            RenderingServer.GlobalShaderParameterSet("source_map", _sources);
        }
        _sourceLight = Mathf.MoveToward(_sourceLight, gathers is null ? 0 : strength, delta / Seconds);
        Place("source_place", _gatherCamp, _sourceLight);

        var hunts = role == Role.Hunt ? building : null;
        if (hunts is not null && (hunts, world.Revision<Sim.Herding.WildHerd>()) != _hunted)
        {
            _hunted = (hunts, world.Revision<Sim.Herding.WildHerd>());
            herds.Hunted = [.. HuntWords.Near(world, hunts.Entrance.Center).Select(herd => (herd.Type, herd.Home))];
        }
        if (hunts is not null)
        {
            herds.HuntedLight = strength;
        }
        else
        {
            herds.HuntedLight = 0;
        }
    }

    private static void Place(string name, Building? at, float light)
    {
        if (at is not null)
        {
            const float cell = Sim.Terrain.Land.CellSize / 1000f;
            var corner = new Vector2(at.Entrance.C - (WoodNear.Side / 2), at.Entrance.R - (WoodNear.Side / 2)) * cell;
            RenderingServer.GlobalShaderParameterSet(name, new Vector4(corner.X, corner.Y, 1 / (WoodNear.Side * cell), light));
        }
    }

    // The next city can already be there, and it begins with no colors.
    private static void Hide()
    {
        RenderingServer.GlobalShaderParameterSet("gift_place", Vector4.Zero);
        RenderingServer.GlobalShaderParameterSet("camp_place", Vector4.Zero);
        RenderingServer.GlobalShaderParameterSet("source_place", Vector4.Zero);
    }
}
