using Godot;
using Terra.Game.Shell;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Land;

/// <summary>
/// Shows on the ground where a well finds water and where a camp finds wood or wild animals, while the player holds one. The trees that the
/// camp would cut shine too. The colors come and go softly.
/// </summary>
internal sealed partial class GiftView(SimWorld world, WoodAnswers wood) : Node
{
    private const float Seconds = 0.25f;

    // The trees change slowly, and a new picture must not blink. In seconds.
    private const double Pause = 5;

    private static readonly Dictionary<LandWish, (Color Good, Color Fair)> Colors = new()
    {
        [LandWish.Water] = (new("2a7df0"), new("62b6e8")),
        [LandWish.Wood] = (new("2f9a1e"), new("e0a81c")),
        [LandWish.Game] = (new("2f9a1e"), new("e0a81c")),
    };

    private readonly ImageTexture _picture = new();
    private readonly ImageTexture _camp = new();
    private Task<GiftPicture>? _work;
    private LandWish _made;
    private LandWish _wish;
    private GiftPicture? _shown;
    private long _seen = -1;
    private double _age;
    private float _strength;
    private float _light;
    private Building? _plan;

    /// <summary>The plan in the hand of the player, or null.</summary>
    public Building? Plan { get; set; }

    /// <summary>What the player holds, also when it has no place yet.</summary>
    public BuildingType? Held { get; set; }

    public GiftView()
        : this(null!, null!)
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
        Shine(wish == LandWish.Wood ? Plan : null, (float)delta);
    }

    // The picture of the water stays for the whole game. The others follow the trees and the animals.
    private void Make(LandWish wish)
    {
        if (_work is { IsCompleted: true } done)
        {
            _work = null;
            // The colors of the last wish must be gone before the next ones come.
            if (wish != LandWish.None && wish != _wish)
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
        var now = wish == LandWish.Game ? world.Revision<Sim.Herding.WildHerd>() : world.Revision<Sim.Terrain.Tree>() + world.Revision<Building>();
        if (wish != _wish || _shown is null || (wish != LandWish.Water && now != _seen && _age > Pause))
        {
            (_seen, _age) = (now, 0);
            Begin(wish);
        }
    }

    // The screen changes its world in each tick, so the thread gets a copy.
    private void Begin(LandWish wish)
    {
        _wish = wish;
        var copy = world.Copy([]);
        _work = Closing.Work(() => GiftPicture.Make(copy, wish));
    }

    private void Take(GiftPicture picture)
    {
        (_shown, _made) = (picture, _wish);
        _picture.SetImage(Image.CreateFromData(picture.Width, picture.Height, false, Image.Format.R8, picture.Shades));
        RenderingServer.GlobalShaderParameterSet("gift_map", _picture);
        RenderingServer.GlobalShaderParameterSet("gift_good", Colors[_made].Good);
        RenderingServer.GlobalShaderParameterSet("gift_fair", Colors[_made].Fair);
    }

    private void Shine(Building? plan, float delta)
    {
        if (plan is not null && plan != _plan)
        {
            _plan = plan;
            _camp.SetImage(Image.CreateFromData(WoodNear.Side, WoodNear.Side, false, Image.Format.R8, wood.Nearness(world, plan)));
            RenderingServer.GlobalShaderParameterSet("camp_map", _camp);
        }
        _light = Mathf.MoveToward(_light, plan is null ? 0 : 1, delta / Seconds);
        if (_plan is { } at)
        {
            const float cell = Sim.Terrain.Land.CellSize / 1000f;
            var corner = new Vector2(at.Entrance.C - (WoodNear.Side / 2), at.Entrance.R - (WoodNear.Side / 2)) * cell;
            RenderingServer.GlobalShaderParameterSet("camp_place", new Vector4(corner.X, corner.Y, 1 / (WoodNear.Side * cell), _light));
        }
    }

    // The next city can already be there, and it begins with no colors.
    private static void Hide()
    {
        RenderingServer.GlobalShaderParameterSet("gift_place", Vector4.Zero);
        RenderingServer.GlobalShaderParameterSet("camp_place", Vector4.Zero);
    }
}
