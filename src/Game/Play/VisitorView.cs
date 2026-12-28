using Godot;
using Terra.Game.Buildings;
using Terra.Game.People;
using Terra.Play.Time;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Pastimes;

namespace Terra.Game.Play;

/// <summary>How the picture shows a person in the free time.</summary>
/// <param name="At">The place, in metres. Y is south.</param>
/// <param name="Motion">What the body does.</param>
/// <param name="Face">The side where it looks, or null for no change.</param>
/// <param name="High">The height of the floor, or null for the land.</param>
/// <param name="Pace">The speed of the feet, in metres of a second.</param>
internal readonly record struct Pastime2D(Vector2 At, Move Motion, Vector2? Face, float? High, float Pace);

/// <summary>
/// Shows the free time of the people. The rules say who visits a building and which place there is free. This finds the
/// way to it between the tables, and it lets the people of a group talk one after the other.
/// </summary>
internal sealed class VisitorView(GameClock clock, CityView city)
{
    // A quiet walk to the stall, and a little faster behind a body that the rules already have on the road.
    private const float InsideSpeed = 1.5f;
    private const float AfterSpeed = 2.4f;
    private const float Near = 0.03f;
    private const int SpeechTicks = 46;

    // At a feast, the cheers go along each ring, and between them the people talk or look at the fire.
    private const int CheerTicks = 36;
    private const int TicksOfSteps = 40;
    private const int TicksApart = 3;
    private const int Wave = 12;

    private readonly Dictionary<int, Visitor> _visitors = [];
    private readonly Dictionary<string, Task<Indoors>> _indoors = [];
    private readonly Dictionary<Position, List<int>> _talks = [];
    private readonly HashSet<(int Building, int Number)> _taken = [];
    private long _readAt = -1;

    /// <summary>This person leaves the building at once, for example to fight.</summary>
    public void Forget(int person) => _visitors.Remove(person);

    /// <summary>Reads the groups and the visitors of this tick.</summary>
    public void Read()
    {
        var world = clock.Shown;
        if (_readAt == world.Now)
        {
            return;
        }
        _readAt = world.Now;
        _talks.Clear();
        _taken.Clear();
        foreach (var (person, visit) in world.All<Visit>().OrderBy(item => item.Component.Number))
        {
            if (visit.Spot is { } spot)
            {
                if (world.TryGet<Doing>(person, out var doing) && doing.Act.Deed == Deed.Talk)
                {
                    (_talks.TryGetValue(spot, out var group) ? group : _talks[spot] = []).Add(person.Id);
                }
            }
            else if (visit.Deed != Deed.Rest && city.Views.TryGetValue(visit.At, out var view))
            {
                _ = Way(view.Model);
                if (_visitors.TryGetValue(person.Id, out var visitor) && visitor.Way.Count == 0)
                {
                    _taken.Add((visit.At, visit.Number));
                }
            }
        }
        foreach (var gone in _visitors.Keys.Where(id => !world.Has<Position>(new(id))).ToList())
        {
            _visitors.Remove(gone);
        }
    }

    /// <summary>The picture of this person, or null for a person who has no free time now.</summary>
    /// <param name="person">The person.</param>
    /// <param name="act">What the rules let the person do, or null.</param>
    /// <param name="place">Where the rules have the body.</param>
    /// <param name="step">The seconds of the game in this picture.</param>
    /// <param name="isNew">Nobody saw the person before, so there is no way to walk.</param>
    public Pastime2D? Show(Entity person, Act? act, Vector2 place, float step, bool isNew)
    {
        if (act is { Deed: Deed.Talk, Place: { } middle })
        {
            _visitors.Remove(person.Id);
            return new(place, Speaks(person, middle) ? Move.Talk : Move.Idle, Metres(middle) - place, null, 0);
        }
        if (act is { Deed: Deed.Play, Place: { } game })
        {
            return new(place, Move.Cheer, Metres(game) - place, null, 0);
        }
        if (act is { Deed: Deed.Celebrate, Place: { } feast })
        {
            _visitors.Remove(person.Id);
            // The outer rings cheer while the inner one walks, and the other way around. The joy goes along each ring.
            var number = clock.Shown.TryGet<Visit>(person, out var guest) ? guest.Number : person.Id;
            var beat = (clock.Shown.Now + StageFeast.Beat - ((number % Wave * TicksApart) + (number < Wave ? TicksOfSteps : 0))) % StageFeast.Beat;
            var motion = beat < CheerTicks ? Move.Cheer : (number + (clock.Shown.Now / StageFeast.Beat)) % 3 == 0 ? Move.Talk : Move.Idle;
            return new(place, motion, Metres(feast) - place, null, 0);
        }
        _visitors.TryGetValue(person.Id, out var visitor);
        if (clock.Shown.TryGet<Visit>(person, out var visit) && visit.At != 0 && visit.Deed is Deed.Browse or Deed.Pray
            && (visitor?.Building == visit.At || act?.Deed == visit.Deed) && city.Views.TryGetValue(visit.At, out var view) && view.IsReady)
        {
            return Inside(person, visit, view, place, step, isNew);
        }
        return visitor is null ? null : Leave(person, visitor, place, step);
    }

    private Pastime2D Inside(Entity person, Visit visit, BuildingView view, Vector2 place, float step, bool isNew)
    {
        var spot = view.Transform * view.Model.Work(visit.Number);
        var goal = Flat(spot.Origin);
        if (!_visitors.TryGetValue(person.Id, out var visitor))
        {
            _visitors[person.Id] = visitor = new() { At = isNew ? goal : place, Building = visit.At, Goal = isNew ? goal : place };
        }
        if (visitor.Goal != goal)
        {
            (visitor.Goal, visitor.Leaves) = (goal, false);
            visitor.Way = Route(view, visitor.At, goal);
        }
        if (Follow(visitor, InsideSpeed * step) is { } way)
        {
            return new(visitor.At, Move.Walk, way, FloorAt(view, visitor.At), InsideSpeed);
        }
        var pastime = Visits.Open(clock.Shown, person, new(visit.At));
        var motion = visit.Deed == Deed.Pray ? Move.Pray
            : visit.Number >= pastime?.Hosts ? Move.Browse
            : HasGuest(visit, pastime) ? Move.Talk : Move.Idle;
        return new(visitor.At, motion, new(spot.Basis.Z.X, spot.Basis.Z.Z), spot.Origin.Y, 0);
    }

    // To the door on the way that is free, and then behind the body of the rules until both are at one place.
    private Pastime2D? Leave(Entity person, Visitor visitor, Vector2 place, float step)
    {
        var view = city.Views.GetValueOrDefault(visitor.Building);
        if (!visitor.Leaves)
        {
            visitor.Leaves = true;
            visitor.Goal = place;
            visitor.Way = view is null ? [] : Route(view, visitor.At, Flat(view.Transform * view.Model.Places["Door"].Origin));
        }
        if (Follow(visitor, AfterSpeed * step) is { } way)
        {
            return new(visitor.At, Move.Walk, way, view is null ? null : FloorAt(view, visitor.At), AfterSpeed);
        }
        var rest = place - visitor.At;
        if (rest.Length() <= Mathf.Max(Near, AfterSpeed * step))
        {
            _visitors.Remove(person.Id);
            return null;
        }
        var ahead = view is null ? rest : Outside(view, visitor.At, place) - visitor.At;
        visitor.At += ahead.LimitLength(AfterSpeed * step);
        return new(visitor.At, Move.Walk, ahead, null, AfterSpeed);
    }

    // The seller talks when somebody stands at the table. The guests of each table come after all sellers.
    private bool HasGuest(Visit visit, Pastime? pastime)
    {
        for (var number = visit.Number + (pastime?.Hosts ?? 0); pastime is { Hosts: > 0 } && number < pastime.Places; number += pastime.Hosts)
        {
            if (_taken.Contains((visit.At, number)))
            {
                return true;
            }
        }
        return false;
    }

    // One of the group speaks, and the others listen. A led body has no group, so it speaks.
    private bool Speaks(Entity person, Position middle) =>
        !_talks.TryGetValue(middle, out var group) || !group.Contains(person.Id)
        || (group.Count > 1 && group[(int)((clock.Shown.Now / SpeechTicks) + middle.X) % group.Count] == person.Id);

    // The side of the step, or null when the visitor is at the end of the way.
    private static Vector2? Follow(Visitor visitor, float far)
    {
        Vector2? side = null;
        while (visitor.Way.Count > 0)
        {
            var rest = visitor.Way[0] - visitor.At;
            var length = rest.Length();
            if (length > far)
            {
                visitor.At += rest / length * far;
                return rest;
            }
            (visitor.At, far, side) = (visitor.Way[0], far - length, length > Near ? rest : side);
            visitor.Way.RemoveAt(0);
        }
        return side;
    }

    private List<Vector2> Route(BuildingView view, Vector2 from, Vector2 to)
    {
        if (!Way(view.Model).IsCompletedSuccessfully)
        {
            return [to];
        }
        var site = view.Transform.AffineInverse();
        Vector2 Into(Vector2 place) => Flat(site * new Vector3(place.X, view.Position.Y, place.Y));
        Vector2[] others = [.. _visitors.Values.Where(other => other.Way.Count == 0 && !other.Leaves).Select(other => Into(other.At))];
        return [.. Way(view.Model).Result.Route(Into(from), Into(to), others).Select(corner => Flat(view.Transform * new Vector3(corner.X, 0, corner.Y))).SkipLast(1), to];
    }

    // The body of the rules can already be behind the building.
    private Vector2 Outside(BuildingView view, Vector2 from, Vector2 to)
    {
        if (!Way(view.Model).IsCompletedSuccessfully)
        {
            return to;
        }
        var site = view.Transform.AffineInverse();
        Vector2 Into(Vector2 place) => Flat(site * new Vector3(place.X, view.Position.Y, place.Y));
        var next = Way(view.Model).Result.Outside(Into(from), Into(to));
        return Flat(view.Transform * new Vector3(next.X, 0, next.Y));
    }

    private float? FloorAt(BuildingView view, Vector2 at)
    {
        var place = view.Transform.AffineInverse() * new Vector3(at.X, view.Position.Y, at.Y);
        return Way(view.Model).IsCompletedSuccessfully ? view.Position.Y + Way(view.Model).Result.Floor(Flat(place)) : null;
    }

    // The triangles come from the graphics card, so only this thread reads them. The rest of the work can wait elsewhere.
    private Task<Indoors> Way(BuildingModel model)
    {
        if (!_indoors.TryGetValue(model.Name, out var way))
        {
            Vector3[] corners = [.. ((string[])["Body", "Interior"]).SelectMany(part => model.Part(part)?.GetFaces() ?? []).Select(corner => model.Fit * corner)];
            var door = model.Places["Door"].Origin;
            _indoors[model.Name] = way = Task.Run(() => new Indoors(corners, door));
        }
        return way;
    }

    private static Vector2 Flat(Vector3 place) => new(place.X, place.Z);

    private static Vector2 Metres(Position at) => new(at.X / 1000f, at.Z / 1000f);

    private sealed class Visitor
    {
        public Vector2 At { get; set; }

        public Vector2 Goal { get; set; }

        public int Building { get; init; }

        public bool Leaves { get; set; }

        public List<Vector2> Way { get; set; } = [];
    }
}
