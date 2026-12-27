using Godot;
using Terra.Game.Audio;
using Terra.Game.People;
using Terra.Play.Fights;
using Terra.Play.Time;
using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;

namespace Terra.Game.Play;

/// <summary>What the picture knows of a fight: the movement of each fighter, and the people who fell in it.</summary>
internal sealed class FightView(GameClock clock)
{
    private const float FallSeconds = 1.6f;

    /// <summary>The city buries its dead when nobody looks, so nobody goes away before the eyes of the player.</summary>
    private const float ShortestRest = 60;
    private const float LongestRest = 240;
    private const int LastBlow = 50;
    private const float SwingAt = 0.28f;
    private const int FastestSound = 5;

    private readonly FightPoses _poses = new(clock.Shown);
    private readonly Dictionary<int, PersonView> _hurt = [];
    private readonly Dictionary<int, PersonView> _others = [];
    private readonly Dictionary<int, (PersonView View, double Since)> _dead = [];
    private readonly Dictionary<int, Heard> _heard = [];
    private readonly List<PersonView> _all = [];
    private long _cleanedAt;

    private double Now => clock.Shown.Now - 1 + clock.Blend;

    /// <summary>The movement, or null for a person who is in no fight.</summary>
    public FightPose? Pose(Entity person, Vector2 place, Vector2 speed) => _poses.Of(person, Now, new(place.X, place.Y), new(speed.X, speed.Y));

    /// <summary>The sounds of the blows, at the moment when the picture shows them.</summary>
    private void Sound(int person, PersonView view)
    {
        var last = _heard.GetValueOrDefault(person);
        var isBlow = view.Move is >= Move.CutRight and <= Move.Thrust;
        var now = new Heard(view.Move, isBlow ? view.Progress ?? 0 : 0, isBlow && last.Move == view.Move && last.IsBack);
        if (view.Move == Move.Blocked && last.Move != Move.Blocked)
        {
            Sounds.PlayAt(Audio.Sound.ShieldBlow, view.Place + Vector3.Up);
        }
        else if (isBlow && last.Move == view.Move)
        {
            if (last.Progress < SwingAt && now.Progress >= SwingAt)
            {
                Sounds.PlayAt(Audio.Sound.Swing, view.Place + Vector3.Up);
            }
            if (now.Progress < last.Progress - 0.001f && last.Progress < 0.9f && !last.IsBack)
            {
                // The weapon met a body and goes back.
                now = now with { IsBack = true };
                Sounds.PlayAt(Audio.Sound.Blow, view.Place + Vector3.Up);
            }
        }
        _heard[person] = now;
    }

    /// <summary>Keeps the last picture of somebody who can fall.</summary>
    public void Remember(Entity person, PersonView view)
    {
        var world = clock.Shown;
        if (world.Has<Fighter>(person) || (world.TryGet<Wound>(person, out var wound) && world.Now - wound.Since < LastBlow))
        {
            _hurt[person.Id] = view;
            if (!clock.IsPaused && clock.Speed <= FastestSound)
            {
                Sound(person.Id, view);
            }
        }
        else
        {
            _hurt.Remove(person.Id);
            if (Foes.AreThere(world))
            {
                _others[person.Id] = view;
            }
            _heard.Remove(person.Id);
        }
    }

    /// <summary>The living people and the ones who fell a short time ago.</summary>
    public IReadOnlyList<PersonView> WithTheDead(IReadOnlyList<PersonView> living, Camera3D? camera)
    {
        var world = clock.Shown;
        foreach (var (id, view) in _hurt.Where(item => !world.Has<Citizen>(new(item.Key))).ToArray())
        {
            _hurt.Remove(id);
            _dead[id] = (Fallen(view), Now);
        }

        // One blow can be enough for somebody who was in no fight before.
        if (_others.Count > 0)
        {
            foreach (var (_, doing) in world.All<Doing>())
            {
                if (doing.Act.Deed == Deed.Strike && !world.Has<Citizen>(new(doing.Act.Target)) && _others.Remove(doing.Act.Target, out var view))
                {
                    _dead[doing.Act.Target] = (Fallen(view), Now);
                }
            }
            if (!Foes.AreThere(world))
            {
                _others.Clear();
            }
        }
        if (world.Now - _cleanedAt > 600)
        {
            _cleanedAt = world.Now;
            _poses.Forget();
        }
        if (_dead.Count == 0)
        {
            return living;
        }
        _all.Clear();
        _all.AddRange(living);
        foreach (var (id, (view, since)) in _dead.ToArray())
        {
            var seconds = (float)(Now - since) / Terra.Sim.Core.World.TicksPerSecond;
            if (seconds > LongestRest || (seconds > ShortestRest && camera?.IsPositionInFrustum(view.Place) != true))
            {
                _dead.Remove(id);
                continue;
            }
            _all.Add(view with { Progress = Mathf.Clamp(seconds / FallSeconds, 0, 1) });
        }
        return _all;
    }

    // The arms lie beside the body already, as goods of the rules.
    private static PersonView Fallen(PersonView view) => view with { Move = Move.Die, Load = Load.None, Tool = Tool.None, Left = LeftHand.None, Slip = 0 };

    private readonly record struct Heard(Move Move, float Progress, bool IsBack);
}
