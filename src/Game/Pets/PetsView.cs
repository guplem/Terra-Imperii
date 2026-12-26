using Godot;
using Terra.Game.Animals;
using Terra.Game.Audio;
using Terra.Game.Buildings;
using Terra.Game.Land;
using Terra.Game.Life;
using Terra.Game.People;
using Terra.Game.Play;
using Terra.Play.Cities;
using Terra.Play.Civilizations;
using Terra.Play.Life;
using Terra.Play.Pets;
using Terra.Play.Time;
using Terra.Sim.Actions;
using Terra.Sim.Core;
using Act = Terra.Play.Life.Act;
using Flat = System.Numerics.Vector2;

namespace Terra.Game.Pets;

/// <summary>
/// Draws the pets of the families. No rule knows them: `PetList` finds them from the people, `DogMind` and `CatMind` give
/// them a day, and this gives them the people, the houses and the land of the picture.
/// </summary>
internal sealed partial class PetsView(GameClock clock, LandView land, CityView city, PeopleView people) : Node3D
{
    /// <summary>At most so many of one kind show at one time: the ones that are the nearest to the camera.</summary>
    private const int Most = 16;

    private const float Range = 130; // metres from the camera
    private const float FadeSeconds = 0.5f;
    private const float NearSeconds = 0.4f;
    private const float StrangersWithin = 14;
    private const float PeopleWithin = 5;
    private const float MostLook = 1.0f; // radians

    private readonly Dictionary<PetKind, Slots> _slots = [];
    private readonly Dictionary<int, LivingPet> _pets = [];
    private readonly Dictionary<int, PersonView> _figures = [];
    private readonly List<PetPerson> _strangers = [];
    private PetHouses _houses = null!;
    private PetGround _ground = null!;
    private long _readAt = -1;
    private float _chosen;

    /// <summary>The pets of the last picture that show, for the pointer and the marks.</summary>
    public IEnumerable<LivingPet> Shown => _pets.Values.Where(pet => pet.Shown > 0.5f && pet.Slot >= 0);

    /// <summary>All pets that live, also those without a body in the picture.</summary>
    public IEnumerable<LivingPet> All => _pets.Values.Where(pet => !pet.IsNew);

    /// <summary>A dog barks at this place. The wild animals hear it.</summary>
    public event Action<Vector3>? Barked;

    public LivingPet? Find(int id) => _pets.GetValueOrDefault(id);

    /// <summary>The first dog must not stop the picture, so the models come with the game.</summary>
    public override void _Ready()
    {
        _houses = new(city, land);
        _ground = new(_houses.IsWall);
        foreach (var kind in clock.Shown.All<Terra.Sim.Civilizations.Culture>().SelectMany(item => CivilizationKinds.Of(item.Component.Civilization).Pets.Kinds).Select(item => item.Kind).Distinct())
        {
            _ = SlotsOf(kind);
        }
    }

    /// <summary>Call it after the people of the same picture.</summary>
    public void Show(float delta)
    {
        var world = clock.Shown;
        var step = clock.IsPaused ? 0 : delta * clock.Speed;
        _ground.Follow(world);
        ReadPeople(world);
        if (_readAt < 0 || world.Now - _readAt >= Terra.Sim.Core.World.TicksPerSecond || world.Now < _readAt)
        {
            ReadPets(world, _readAt < 0);
            _readAt = world.Now;
        }
        foreach (var pet in _pets.Values.ToList())
        {
            Live(pet, step, delta);
        }
        _chosen -= delta;
        if (_chosen <= 0)
        {
            _chosen = NearSeconds;
            Choose();
        }
        foreach (var pet in _pets.Values)
        {
            Draw(pet, delta);
        }
    }

    private void ReadPeople(Terra.Sim.Core.World world)
    {
        _figures.Clear();
        _strangers.Clear();
        foreach (var figure in people.Figures)
        {
            _figures[figure.Id] = figure;
            if (world.IsForeign(figure.Id) || world.Has<Terra.Sim.Families.Traveller>(new(figure.Id)))
            {
                _strangers.Add(SeenBy(figure, 0));
            }
        }
    }

    private void ReadPets(Terra.Sim.Core.World world, bool isFirst)
    {
        var now = PetList.Of(world).ToDictionary(pet => pet.Id);
        foreach (var (id, known) in _pets)
        {
            // Another kind has another body and another mind, so the old one goes first, and the new one comes after it.
            known.IsGone = !now.TryGetValue(id, out var pet) || pet.Kind != known.Pet.Kind;
            if (pet is null || known.IsGone)
            {
                continue;
            }
            // When the family moves, it goes there on its own feet. Only a house that is gone takes the ground from it.
            known.IsLost |= known.Mind.Building is > 0 and var below && !city.Views.ContainsKey(below);
            known.Pet = pet;
        }
        foreach (var pet in now.Values.Where(pet => !_pets.ContainsKey(pet.Id)))
        {
            var row = PetKinds.Of(pet.Kind);
            var body = new PetBody(row, SlotsOf(pet.Kind).Herd.ModelOf(0).TurnOf, 0.95f + (pet.Look % 100 / 1000f));
            _pets[pet.Id] = new(pet, body, row.IsCat ? new CatMind(body, row, new Random(pet.Look)) : new DogMind(body, row, new Random(pet.Look))) { IsNew = true, Shown = isFirst ? 1 : 0 };
        }
    }

    private void Live(LivingPet pet, float step, float delta)
    {
        var goes = pet.IsGone || pet.IsLost || !pet.Pet.Owners.Any(owner => _figures.ContainsKey(owner.Id));
        var house = pet.Pet.Home == 0 ? null : _houses.Of(pet.Pet.Home, _pets.Values.Count(other => other.Pet.Home == pet.Pet.Home && other.Pet.Id > pet.Pet.Id), _ground, PetKinds.Of(pet.Pet.Kind).IsCat);
        if (pet.IsNew && pet.Pet.Home != 0 && house is null && city.Views.TryGetValue(pet.Pet.Home, out var view) && view.IsReady)
        {
            // The ways of its home come in a moment.
            return;
        }
        if (pet.IsNew || (goes && pet.Shown <= 0))
        {
            if (pet.IsGone)
            {
                _pets.Remove(pet.Pet.Id);
                Free(pet);
                return;
            }
            pet.Mind.Begin(SceneOf(pet, house));
            (pet.IsNew, pet.IsLost) = (false, false);
            return;
        }
        pet.Shown = Mathf.MoveToward(pet.Shown, goes ? 0 : 1, delta / FadeSeconds);
        var before = pet.Body.Habit.Act;
        pet.Mind.Live(SceneOf(pet, house), step);
        if (pet.Body.Habit.Act != before)
        {
            Speak(pet);
        }
        pet.IsLost |= pet.Mind.IsLost;
    }

    private void Speak(LivingPet pet)
    {
        if (pet.Body.Habit.Act == Act.Bark)
        {
            Surroundings.PlayAt(Sound.Bark, pet.Place);
            Barked?.Invoke(pet.Place);
        }
        else if (pet.Body.Habit.Act == Act.Greet && PetKinds.Of(pet.Pet.Kind).IsCat)
        {
            Surroundings.PlayAt(Sound.Purr, pet.Place);
        }
    }

    private PetScene SceneOf(LivingPet pet, PetHouse? house) => new(
        DayHour.At(clock.Shown.Now),
        house,
        [.. pet.Pet.Owners.Where(owner => _figures.ContainsKey(owner.Id)).Select(owner => SeenBy(_figures[owner.Id], pet.Pet.Home))],
        [.. _strangers.Where(person => Flat.Distance(person.Flat, pet.Body.Flat) < StrangersWithin)],
        _ground.IsFree,
        at => land.FloorAt(at.X, at.Y),

        // It waits for the player, who perhaps wants to stroke it.
        pet.Slot < 0 ? null : [.. _figures.Values.Where(figure => figure.Id != people.Led?.Person && figure.Place.DistanceSquaredTo(pet.Place) < PeopleWithin * PeopleWithin).Select(figure => SeenBy(figure, pet.Pet.Home))],
        _ground.IsDeep);

    private PetPerson SeenBy(PersonView figure, int home)
    {
        var at = new Flat(figure.Place.X, figure.Place.Z);
        var inside = _ground.BuildingAt(at);
        var plays = clock.Shown.TryGet<Doing>(new(figure.Id), out var doing) && doing.Act.Deed == Deed.Play;
        return new(figure.Id, new(at.X, figure.Place.Y, at.Y), inside != 0, inside != 0 && inside == home, figure.Move is Move.Walk or Move.Run or Move.Pull or Move.Lead, plays);
    }

    // The nearest ones get a body. One that has a body keeps it while it is near.
    private void Choose()
    {
        var eye = GetViewport().GetCamera3D()?.GlobalPosition ?? Vector3.Zero;
        foreach (var kind in _pets.Values.GroupBy(pet => pet.Pet.Kind).ToList())
        {
            var slots = SlotsOf(kind.Key);
            var near = kind.Where(pet => !pet.IsNew && pet.Place.DistanceTo(eye) < Range).OrderBy(pet => pet.Place.DistanceTo(eye)).Take(Most).ToHashSet();
            foreach (var pet in kind.Where(pet => pet.Slot >= 0 && !near.Contains(pet)))
            {
                Free(pet);
            }
            foreach (var pet in near.Where(pet => pet.Slot < 0))
            {
                pet.Slot = Array.IndexOf(slots.Used, false);
                slots.Used[pet.Slot] = true;
                pet.Near = 0;
            }
        }
    }

    private void Free(LivingPet pet)
    {
        if (pet.Slot >= 0)
        {
            var slots = SlotsOf(pet.Pet.Kind);
            slots.Used[pet.Slot] = false;
            slots.Herd.Set(pet.Slot, default);
            pet.Slot = -1;
        }
    }

    private void Draw(LivingPet pet, float delta)
    {
        if (pet.Slot < 0)
        {
            return;
        }
        var (body, eye) = (pet.Body, GetViewport().GetCamera3D()?.GlobalPosition ?? Vector3.Zero);
        pet.Near = Mathf.MoveToward(pet.Near, pet.Place.DistanceTo(eye) < Range * 0.93f ? 1 : 0, delta / FadeSeconds);
        var look = 0f;
        if (body.Face is { } face && body.Habit.Act is Act.Sit or Act.Stand or Act.Greet)
        {
            var way = face - body.Flat;
            look = Mathf.Clamp(Mathf.AngleDifference(body.Heading, Mathf.Atan2(way.X, way.Y)), -MostLook, MostLook);
        }
        pet.Look = Mathf.Lerp(pet.Look, look, 1 - Mathf.Exp(-4 * delta));
        SlotsOf(pet.Pet.Kind).Herd.Set(pet.Slot, new(body.At, body.Heading, body.Size, Mathf.Min(pet.Shown, pet.Near), body.Habit.Act, body.Habit.Moment, pet.Look, 0, 0, 0, body.OnFloor));
    }

    private Slots SlotsOf(PetKind kind)
    {
        if (!_slots.TryGetValue(kind, out var slots))
        {
            _slots[kind] = slots = new(new HerdView(land, [.. Enumerable.Repeat(kind.ToString(), Most)]), new bool[Most]);
            AddChild(slots.Herd);
        }
        return slots;
    }

    private sealed record Slots(HerdView Herd, bool[] Used);
}
