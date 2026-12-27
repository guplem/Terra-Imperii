using System.Numerics;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Xunit;

namespace Terra.Play.Tests.Build;

/// <summary>The crew of a bridge of stone. The rules are the ones of <see cref="DeckCrewTests"/>.</summary>
public sealed class ArchCrewTests
{
    private const float Tick = 0.05f;

    private static DeckWork Work(int length) => new(new(BuildingType.StoneBridge, 10, 10, 1) { Length = length });

    private static DeckCrew Crew(int people, int length = 10, bool isDown = false)
    {
        var crew = new DeckCrew(Work(length), isDown);
        for (var i = 1; i <= people; i++)
        {
            crew.Join(i, new(0.4f * i, -0.5f));
        }
        return crew;
    }

    private static float Run(DeckCrew crew, Action<DeckCrew> look)
    {
        var seconds = 0f;
        for (; seconds < 6_000 && !crew.IsDone; seconds += Tick)
        {
            crew.Pass(Tick);
            look(crew);
        }
        Assert.True(crew.IsDone);
        return seconds;
    }

    [Theory]
    [InlineData(5, 3)]
    [InlineData(10, 4)]
    [InlineData(16, 6)]
    public void No_arch_is_longer_than_seven_metres(int length, int spans)
    {
        var work = Work(length);
        Assert.Equal((spans, 4f, (length * 2f) - 4), (work.Spans, work.Ends[1], work.Ends[^2]));
        Assert.All(work.Ends.Zip(work.Ends.Skip(1)), pair => Assert.InRange(pair.Second - pair.First, 1.9f, 7));
    }

    [Theory]
    [InlineData(4, 10, false)]
    [InlineData(4, 5, true)]
    [InlineData(1, 5, false)]
    public void Each_thing_moves_only_in_the_hands_of_somebody_and_ends_at_its_place(int people, int length, bool isDown)
    {
        var crew = Crew(people, length, isDown);
        var before = crew.Items.ToDictionary(item => item, crew.PoseOf);
        var held = new HashSet<DeckItem>();
        Run(crew, now =>
        {
            foreach (var item in now.Items)
            {
                var (old, pose) = (before[item], now.PoseOf(item));
                before[item] = pose;
                if (old is { } last && pose is { } next && Vector3.Distance(last.Tail, next.Tail) > 0.001f)
                {
                    Assert.True(held.Contains(item) || now.IsMoving(item), $"{item} moves alone from {last} to {next}");
                    Assert.True(Vector3.Distance(last.Tail, next.Tail) < 9 * Tick, $"{item} jumps from {last} to {next}");
                }
                Assert.True(pose is not null || old is null || now.Plan.IsLoose(item) || isDown, $"{item} is gone.");
            }
            held = [.. now.Items.Where(now.IsMoving)];
        });
        Assert.All(crew.Items.Where(_ => !isDown), item => Assert.Equal(crew.Plan.IsLoose(item), crew.PoseOf(item) is null));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Nobody_jumps_and_nobody_walks_over_the_water(bool isDown)
    {
        var crew = Crew(4, 10, isDown);
        var work = Work(10);
        var before = crew.People.ToDictionary(person => person, person => crew.At(person).Feet);
        Run(crew, now =>
        {
            var floor = now.FloorTo;
            foreach (var person in now.People)
            {
                var feet = now.At(person).Feet;
                // The logs can slide with a person who walks on them.
                Assert.True(Vector2.Distance(before[person], feet) < 6 * Tick, $"{person} from {before[person]} to {now.At(person)}, floor {floor}");
                before[person] = feet;
                var isWet = feet.Y > work.Ends[1] && feet.Y < work.Ends[^2] && feet.Y > floor + 0.35f;
                Assert.False(isWet, $"{person} at {now.At(person)}, floor {floor}");
                Assert.True(feet.Y < 0 || MathF.Abs(feet.X) < 1.6f, $"{person} at {feet}");
            }
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_stone_lies_only_on_what_is_below_it(bool isDown)
    {
        var crew = Crew(4, 10, isDown);
        var rings = crew.Items.Where(item => item.Part == DeckPart.Ring).GroupBy(item => item.Span).ToArray();
        var frames = crew.Items.Where(item => item.Part == DeckPart.Centre).ToArray();
        Run(crew, now =>
        {
            foreach (var ring in rings)
            {
                // An arch that is not whole needs the wood below it.
                var placed = ring.Count(now.IsPlaced);
                if (placed > 0 && placed < ring.Count())
                {
                    var from = Work(10).Ends[ring.Key];
                    Assert.All(frames, frame => Assert.True(now.PoseOf(frame) is { } pose && Vector3.Distance(pose.Tail, new(pose.Tail.X, 0, from)) < 0.01f && MathF.Abs(pose.Tail.X) < 1.7f, $"{frame} of {ring.Key} at {now.PoseOf(frame)}"));
                }
            }
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Nobody_stands_in_another_person(bool isDown)
    {
        var crew = Crew(4, 10, isDown);
        var close = new Dictionary<(int, int), int>();
        List<string> found = [];
        Run(crew, now =>
        {
            foreach (var one in now.People)
            {
                foreach (var two in now.People.Where(two => two > one))
                {
                    var isClose = Vector2.Distance(now.At(one).Feet, now.At(two).Feet) < 0.3f;
                    close[(one, two)] = isClose ? close.GetValueOrDefault((one, two)) + 1 : 0;
                    if (close[(one, two)] * Tick > 0.8f && close[(one, two)] * Tick < 0.87f)
                    {
                        found.Add($"{one} and {two} at {now.At(one)} and {now.At(two)}, floor {now.FloorTo}");
                    }
                }
            }
        });
        Assert.True(found.Count == 0, $"{found.Count}: {string.Join('\n', found.Take(6))}");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_others_do_not_wait_for_ever_when_somebody_leaves(bool isDown)
    {
        var crew = Crew(4, 8, isDown);
        for (var second = 0; second < 60; second++)
        {
            crew.Pass(5);
            crew.Leave((second % 4) + 1);
            Assert.InRange(crew.SecondsLeft(), 0, DeckCrew.Forever - 1);
            crew.Pass(0.2f, 0.2f);
            crew.Join((second % 4) + 1, new(0, 0.5f));
        }
        Assert.InRange(crew.SecondsLeft(), 0, DeckCrew.Forever - 1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_crew_that_begins_in_the_middle_finds_all_pieces_in_place(bool isDown)
    {
        var crew = new DeckCrew(Work(10), isDown);
        crew.Skip(0.5f);
        Assert.DoesNotContain(crew.Items, crew.IsMoving);
        Assert.InRange(crew.FloorTo, 4, 20);
        crew.Join(1, new(0, 0.5f));
        crew.Join(2, new(0, -0.5f));
        Run(crew, _ => { });
    }

    [Fact]
    public void Four_people_need_the_time_of_the_rules()
    {
        // `BuildingKinds` has the work for this time. If the screen needs another one, people run or creep.
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var seconds = string.Join(' ', ((int[])[5, 8, 10, 13, 16]).Select(length =>
        {
            var start = watch.ElapsedMilliseconds;
            var crew = Crew(4, length);
            var made = watch.ElapsedMilliseconds;
            var left = crew.SecondsLeft();
            return $"{length}: {left:0} s, {crew.Plan.Jobs.Count} jobs, {crew.Items.Count} items, {made - start} ms + {watch.ElapsedMilliseconds - made} ms;";
        }));
        var down = Crew(4, 10, true).SecondsLeft();
        var parts = string.Join('\n', Crew(4, 10).Plan.Jobs.GroupBy(job => $"{job.Items[0].Part} {(job.IsLoad ? "haul" : "")}").Select(group => $"{group.Key}: {group.Count()} x {group.Average(job => job.Seconds):0.0} = {group.Sum(job => job.Seconds):0}"));
        Assert.Fail(parts + seconds + $" one {Crew(1, 10).SecondsLeft():0} down {down:0}");
    }
}
