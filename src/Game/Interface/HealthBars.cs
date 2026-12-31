using Godot;
using Terra.Game.Play;
using Terra.Game.People;
using Terra.Play.Cities;
using Terra.Play.Fights;
using Terra.Sim.Combat;
using Terra.Sim.Core;

namespace Terra.Game.Interface;

/// <summary>A small bar over each hurt person, as long as there is a fight. So the player sees who needs help.</summary>
internal sealed partial class HealthBars(PlayState play, PeopleView people) : Control
{
    private const float Wide = 34;
    private const float High = 5;
    private const float Farthest = 130;
    private const float Whole = 0.97f;
    private const float Near = 12;
    private const float Over = 0.22f;
    private const float Bent = 0.1f;

    private readonly List<(Rect2 Box, float Share, bool IsForeign)> _bars = [];

    public HealthBars()
        : this(null!, null!)
    {
    }

    public override void _Ready()
    {
        Style.Quiet(this);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    public override void _Process(double delta)
    {
        var had = _bars.Count > 0;
        _bars.Clear();
        if (Foes.AreThere(play.World) && GetViewport().GetCamera3D() is { } camera)
        {
            foreach (var figure in people.Figures)
            {
                Add(camera, figure);
            }
        }
        if (had || _bars.Count > 0)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        foreach (var (box, share, isForeign) in _bars)
        {
            DrawRect(box.Grow(1), new Color(Style.Ink, 0.7f));
            DrawRect(box with { Size = new(box.Size.X * share, box.Size.Y) }, isForeign ? new Color("d9503c") : share < 0.5f ? new Color("e8b23a") : Marks.Fits);
        }
    }

    private void Add(Camera3D camera, PersonView figure)
    {
        // A fighter bends the knees, and from near the bar would float far over the head.
        var near = Mathf.Clamp(1 - (camera.GlobalPosition.DistanceTo(figure.Place) / Near), 0, 1);
        var head = figure.Place + new Vector3(0, figure.Look.Height + Mathf.Lerp(Over, figure.Move is >= Move.Ready and < Move.Salute ? -Bent : 0, near), 0);
        var share = FightWords.Health(play.World, figure.Id) / 1000f;
        // Nobody sees a stranger in the fog, and no bar tells of one.
        if (figure.Shown < 0.5f || share > Whole || !play.World.Has<Wound>(new(figure.Id)) || camera.IsPositionBehind(head) || camera.GlobalPosition.DistanceTo(head) > Farthest)
        {
            return;
        }
        if (IsCovered(camera.GlobalPosition, head, figure))
        {
            return;
        }
        var at = camera.UnprojectPosition(head);
        _bars.Add((new(at.X - (Wide / 2), at.Y - High, Wide, High), Mathf.Clamp(share, 0.04f, 1), play.World.IsForeign(figure.Id)));
    }

    // From above, all bars show: the player leads the whole fight. Near the people, a bar over a wall or over the face of
    // somebody else looks like a thing of the world.
    private bool IsCovered(Vector3 eye, Vector3 head, PersonView figure)
    {
        if (play.Mode != Mode.Leading)
        {
            return false;
        }
        var (from, to) = (new Position((int)(eye.X * 1000), (int)(eye.Z * 1000)), play.World.Get<Position>(new(figure.Id)));
        return (people.Led is { IsAtEyes: true } led && led.Person == figure.Id) || !CombatSystem.CanFly(play.World, from, to, isLed: true)
            || people.Figures.Any(other => other.Id != figure.Id && BarSight.IsBehind(Plain(eye), Plain(head), Plain(other.Place), other.Look.Height));
    }

    private static System.Numerics.Vector3 Plain(Vector3 at) => new(at.X, at.Y, at.Z);
}
