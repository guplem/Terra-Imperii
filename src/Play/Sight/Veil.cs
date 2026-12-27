using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Diplomacy;
using Terra.Sim.Farming;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Homes;
using Terra.Sim.Lives;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Trails;
using Terra.Sim.Water;
using Terra.Sim.Work;

namespace Terra.Play.Sight;

/// <summary>
/// The one gate between the rules and the screen: it makes a world with only what the first city sees and remembers. The
/// views, the panels, the pointer and the sounds read that world, so none of them can show a hidden thing.
/// </summary>
/// <remarks>
/// People, goods and work of others are there only while somebody looks. A building of others stays as it was at the last
/// look. The trees, the graves, the paths and the zones of materials also stay so. A save keeps only the houses, and if each one was ready: an opened game begins
/// with the trees, the paths, the zones, the fields and the progress of the sites of now. A house from the story of a traveller, too.
/// </remarks>
public sealed class Veil
{
    /// <summary>
    /// A stranger who goes out of sight stays for this time, while the picture gets pale. <see cref="SightPicture"/> needs
    /// the same time.
    /// </summary>
    public const int Linger = SightPicture.LooksToChange * SightSystem.Round;

    private const int Us = Ownership.FirstCity;

    // What stays of a building of others. The rest is work, goods and fire, which only somebody who looks can see.
    private static readonly HashSet<Type> OfBuilding =
    [
        typeof(Position), typeof(Owner), typeof(Building), typeof(Site), typeof(WorkDone), typeof(Demolition), typeof(Field), typeof(Plot), typeof(Channel), typeof(Heir),
    ];

    private static readonly HashSet<Type> OfWood = [typeof(Position), typeof(Tree), typeof(Stump), typeof(Sapling)];

    // A grave stays for ever, so the city never forgets one that it saw.
    private static readonly HashSet<Type> OfGrave = [typeof(Position), typeof(Owner), typeof(Grave), typeof(Sim.Lives.Life)];

    private readonly World _shown = new(0, []);
    private readonly Dictionary<int, long> _revisions = [];
    private readonly Dictionary<int, long> _seenAt = [];
    private readonly Dictionary<int, HerdTrack> _tracks = [];
    private Dictionary<int, Memory> _memories = [];
    private HashSet<int> _graves = [];
    private SightMap? _map;
    private WornGround? _worn;
    private bool _isFirst = true;

    private Veil(World whole)
    {
        Whole = whole;
        First = Cover(whole);
    }

    private enum Memory : byte
    {
        /// <summary>The city knows nothing about it.</summary>
        None,

        /// <summary>Nobody sees the building any more, and the picture gets pale. Its form does not change from now on.</summary>
        Fading,

        /// <summary>The city begins to remember it, so this is the last look.</summary>
        Fresh,
        Old,
    }

    /// <summary>The whole world at the start.</summary>
    public World Whole { get; }

    /// <summary>What the city sees of it.</summary>
    public World First { get; }

    /// <summary>The veil of a game, or null for a game where everybody sees all. That game pays nothing.</summary>
    public static Veil? Of(World whole) => Vision.Of(whole).IsAbsolute ? null : new(whole);

    /// <summary>A new world with only the things that the city sees or remembers now.</summary>
    public World Cover(World whole)
    {
        var land = whole.All<Land>()[0].Entity;
        var map = whole.TryGet<SightMap>(land, out var found) ? found : null;
        var known = Sights.Remembered(whole, Us).ToDictionary(item => item.Id);
        var memories = Remember(whole, known);
        var isSame = !_isFirst && ReferenceEquals(map, _map) && memories.Count == _memories.Count
            && memories.All(item => _memories.TryGetValue(item.Key, out var before) && before == item.Value);
        (_memories, _map) = (memories, map);
        _graves = [.. _shown.All<Grave>().Where(item => item.Component.IsLaid).Select(item => item.Entity.Id)];
        _shown.Follow(whole, _revisions, type => TakingOf(type, whole, land.Id), isSame);
        foreach (var (id, item) in known)
        {
            if (memories.GetValueOrDefault(id) is Memory.Fresh or Memory.Old)
            {
                Restore(item);
            }
        }
        ShowTracks(whole);
        CoverPaths(whole, land, isSame);
        _isFirst = false;
        return _shown.Copy([]);
    }

    // A herd out of sight is only a memory: so many animals live there. One that is gone stays in it until somebody looks.
    private void ShowTracks(World whole)
    {
        foreach (var (id, track) in _tracks.ToList())
        {
            var entity = new Entity(id);
            if ((!whole.TryGet<WildHerd>(entity, out var herd) || herd.Home != track.Home) && Sights.Of(whole, Us, track.Home) == View.Seen)
            {
                _tracks.Remove(id);
            }
            var isMemory = _tracks.ContainsKey(id) && !_shown.Has<WildHerd>(entity);
            if (isMemory && !(_shown.TryGet<HerdTrack>(entity, out var before) && before == track))
            {
                _shown.Set(entity, track);
            }
            else if (!isMemory && _shown.Has<HerdTrack>(entity))
            {
                _shown.Remove<HerdTrack>(entity);
            }
        }
    }

    private Dictionary<int, Memory> Remember(World whole, Dictionary<int, KnownBuilding> known)
    {
        Dictionary<int, Memory> memories = [];
        foreach (var (thing, owner) in whole.All<Owner>())
        {
            if (owner.City == Us || !whole.TryGet<Position>(thing, out var at))
            {
                continue;
            }
            if (Sights.Of(whole, Us, at) == View.Seen || IsGuest(whole, thing))
            {
                _seenAt[thing.Id] = whole.Now;
            }
            else if (!_seenAt.TryGetValue(thing.Id, out var last) || whole.Now - last >= Linger)
            {
                _seenAt.Remove(thing.Id);
                memories[thing.Id] = known.ContainsKey(thing.Id) ? Next(thing.Id) : Memory.None;
            }
            else if (_shown.Has<Building>(thing))
            {
                memories[thing.Id] = Memory.Fading;
            }
        }
        foreach (var (entity, herd) in whole.All<WildHerd>())
        {
            var isSeen = Sights.Of(whole, Us, Herds.At(herd, whole.Now)) == View.Seen;
            if (isSeen)
            {
                _seenAt[entity.Id] = whole.Now;
            }
            else if (!_seenAt.TryGetValue(entity.Id, out var last) || whole.Now - last >= Linger)
            {
                _seenAt.Remove(entity.Id);
                memories[entity.Id] = Memory.None;
            }
            if (isSeen || (!_tracks.ContainsKey(entity.Id) && Herds.Knows(whole, Us, herd)))
            {
                _tracks[entity.Id] = HerdTrack.Of(herd);
            }
        }
        foreach (var item in known.Values)
        {
            // The building is gone, and nobody of us saw it.
            if (!whole.Has<Building>(new(item.Id)) && Sights.Of(whole, Us, item.Building.Middle) != View.Seen)
            {
                memories[item.Id] = Next(item.Id);
            }
        }
        foreach (var gone in _seenAt.Keys.Where(id => !whole.Has<Position>(new(id))).ToList())
        {
            _seenAt.Remove(gone);
        }
        foreach (var (plot, component) in whole.All<Plot>().Concat(_shown.All<Plot>()))
        {
            if (memories.TryGetValue(component.Farm, out var memory))
            {
                memories[plot.Id] = memory;
            }
        }
        return memories;
    }

    private Memory Next(int id) =>
        _shown.Has<Building>(new(id)) || _memories.GetValueOrDefault(id) == Memory.Fresh ? Memory.Old : Memory.Fresh;

    // A messenger who waits for our answer stands before us, also in a dark night.
    private static bool IsGuest(World whole, Entity thing) =>
        whole.TryGet<Journey>(thing, out var journey) && journey is { Host: Us, Stage: Stage.Wait };

    private Func<int, Taking>? TakingOf(Type type, World whole, int land)
    {
        if (type == typeof(WornGround))
        {
            return _ => Taking.Keep;
        }
        if (type == typeof(SightMap))
        {
            return id => id == land ? Taking.Follow : Taking.Leave;
        }
        // Else the ground and the notices would tell that others dig there.
        if (type == typeof(Deposit))
        {
            var ours = Ownership.All<Building>(whole, Us).Select(item => Digging.Under(whole, item.Component)?.Entity.Id).ToHashSet();
            return id => _isFirst || ours.Contains(id) || !whole.TryGet<Deposit>(new(id), out var zone) || Sights.Of(whole, Us, zone.Heart) == View.Seen
                ? Taking.Follow : Taking.Keep;
        }
        // A stranger in sight has a home and a work place. Out of sight, that house has no people, no light and no sound. And
        // before we know it, it is a secret that it is there.
        if (type == typeof(Resident) || type == typeof(Job))
        {
            return id => (_memories.TryGetValue(id, out var own) && own != Memory.Fading) || HasHiddenHouse(whole, new(id)) ? Taking.Leave : Taking.Follow;
        }
        var staysOnGrave = OfGrave.Contains(type);
        var (staysOnBuilding, staysInWood, isFall, isEnd) = (OfBuilding.Contains(type), OfWood.Contains(type), type == typeof(Falling), type == typeof(Demolition));
        return id =>
        {
            if (_memories.TryGetValue(id, out var memory))
            {
                if (memory == Memory.None && staysOnGrave && _graves.Contains(id))
                {
                    return Taking.Keep;
                }
                return staysOnBuilding && memory is Memory.Fading or Memory.Old ? Taking.Keep
                    : memory == Memory.Fading || (staysOnBuilding && memory == Memory.Fresh && !isEnd) ? Taking.Follow
                    : Taking.Leave;
            }
            return (staysInWood || isFall) && IsOldWood(whole, new(id)) ? isFall ? Taking.Leave : Taking.Keep : Taking.Follow;
        };
    }

    private bool HasHiddenHouse(World whole, Entity person) =>
        (whole.TryGet<Resident>(person, out var resident) && IsHidden(resident.Home)) || (whole.TryGet<Job>(person, out var job) && IsHidden(job.Workplace));

    private bool IsHidden(int house) => _memories.TryGetValue(house, out var memory) && memory != Memory.Fading;

    // A tree, a stump or a young tree where nobody looks. The first world takes all of them as they are.
    private bool IsOldWood(World whole, Entity thing) =>
        !_isFirst && (_shown.Has<Tree>(thing) || _shown.Has<Stump>(thing) || _shown.Has<Sapling>(thing))
        && _shown.TryGet<Position>(thing, out var at) && Sights.Of(whole, Us, at) != View.Seen;

    // The city can know another state than the last picture: from a save, or from the story of a traveller.
    private void Restore(KnownBuilding known)
    {
        var entity = new Entity(known.Id);
        if (!_shown.TryGet<Building>(entity, out var building) || building != known.Building)
        {
            _shown.Set(entity, known.Building);
            _shown.Set(entity, known.Building.Middle);
        }
        if (!_shown.TryGet<Owner>(entity, out var owner) || owner.City != known.City)
        {
            _shown.Set(entity, new Owner(known.City));
        }
        if (known.IsReady && _shown.Has<Site>(entity))
        {
            _shown.Remove<Site>(entity);
            _shown.Remove<WorkDone>(entity);
        }
        else if (!known.IsReady && !_shown.Has<Site>(entity))
        {
            _shown.Set(entity, new Site(0));
        }
    }

    // The wear of each square is the one of the last look, and a square that nobody saw has none.
    private void CoverPaths(World whole, Entity land, bool isSame)
    {
        var worn = WornGround.Of(whole);
        if (isSame && ReferenceEquals(worn, _worn))
        {
            return;
        }
        _worn = worn;
        var before = WornGround.Of(_shown).Patches.ToDictionary(patch => patch.Number);
        var now = worn.Patches.ToDictionary(patch => patch.Number);
        List<WornPatch> patches = [];
        foreach (var number in before.Keys.Union(now.Keys).Order())
        {
            var (old, patch) = (before.GetValueOrDefault(number), now.GetValueOrDefault(number));
            var corner = (patch ?? old)!.Corner;
            var wear = new int[WornPatch.Side * WornPatch.Side];
            for (var square = 0; square < wear.Length / (SightMap.SquareCells * SightMap.SquareCells); square++)
            {
                const int across = WornPatch.Side / SightMap.SquareCells;
                var (c, r) = (square % across * SightMap.SquareCells, square / across * SightMap.SquareCells);
                var middle = new Cell(corner.C + c + 1, corner.R + r + 1).Center;
                var from = Sights.Of(whole, Us, middle) == View.Seen || (_isFirst && Sights.LastLook(whole, Us, middle) != null) ? patch : old;
                for (var i = 0; from != null && i < SightMap.SquareCells * SightMap.SquareCells; i++)
                {
                    var cell = ((r + (i / SightMap.SquareCells)) * WornPatch.Side) + c + (i % SightMap.SquareCells);
                    wear[cell] = from.Wear[cell];
                }
            }
            patches.Add(old != null && wear.AsSpan().SequenceEqual(old.Wear) ? old : new(number, wear));
        }
        if (patches.Count != before.Count || !patches.All(patch => ReferenceEquals(patch, before.GetValueOrDefault(patch.Number))))
        {
            _shown.Set(land, new WornGround([.. patches]));
        }
    }
}
