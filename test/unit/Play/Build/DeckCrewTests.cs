using System.Numerics;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Xunit;

namespace Terra.Play.Tests.Build;

public sealed class DeckCrewTests
{
    private const float Tick = 0.05f;

    private static DeckWork Work(int length) => new(new(BuildingType.Footbridge, 10, 10, 1) { Length = length });

    private static DeckCrew Crew(int people, int length = 12, bool isDown = false)
    {
        var crew = new DeckCrew(Work(length), isDown);
        for (var i = 1; i <= people; i++)
        {
            crew.Join(i, new(0.4f * i, -0.5f));
        }
        return crew;
    }

    // Runs the whole work at an even speed, and looks at each moment.
    private static float Run(DeckCrew crew, Action<DeckCrew> look)
    {
        var all = crew.SecondsLeft();
        for (var at = 0f; at < all + 1 && !crew.IsDone; at += Tick)
        {
            crew.Pass(Tick);
            look(crew);
        }
        Assert.True(crew.IsDone);
        return all;
    }

    private static IEnumerable<(DeckItem Item, DeckPose Pose)> PilesInHands(DeckCrew crew) => crew.Items
        .Where(item => item.Part == DeckPart.Piles && crew.IsMoving(item) && crew.PoseOf(item) is not null)
        .Select(item => (item, crew.PoseOf(item)!.Value))

        // In a load, the piles lie on the floor.
        .Where(pile => pile.Value.Tail.Y > 0.5f);

    [Theory, Trait("Time", "Long")]
    [InlineData(1, 12)]
    [InlineData(2, 12)]
    [InlineData(3, 5)]
    [InlineData(4, 3)]
    [InlineData(4, 12)]
    public void A_piece_moves_only_in_the_hands_of_somebody(int people, int length)
    {
        var crew = Crew(people, length);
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
                    Assert.InRange(Vector3.Distance(last.Tail, next.Tail), 0, 7 * Tick);
                }
            }
            held = [.. now.Items.Where(now.IsMoving)];
        });
        Assert.All(crew.Items, item => Assert.Equal(crew.Plan.Rest(item), crew.PoseOf(item)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Nobody_jumps_and_everybody_stays_on_the_floor(bool isDown)
    {
        var crew = Crew(4, 12, isDown);
        var before = crew.People.ToDictionary(person => person, person => crew.At(person).Feet);
        Run(crew, now =>
        {
            foreach (var person in now.People)
            {
                var feet = now.At(person).Feet;
                Assert.InRange(Vector2.Distance(before[person], feet), 0, 3.2f * Tick);

                // The logs still lie there when the last boards go away.
                Assert.InRange(feet.Y, -8, now.FloorTo + (isDown ? 0.35f : 0.1f));
                Assert.True(feet.Y < 0 || MathF.Abs(feet.X) < 0.9f, $"{feet}");
                before[person] = feet;
            }
        });
    }

    [Fact]
    public void Four_people_need_the_time_of_the_rules()
    {
        // `BuildingKinds` has the work for this time. If the screen needs another one, people run or creep.
        Assert.InRange(Crew(4).SecondsLeft(), 160, 200);
        Assert.InRange(Crew(1).SecondsLeft(), 500, 760);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_others_do_not_wait_for_ever_when_somebody_leaves(bool isDown)
    {
        var crew = Crew(4, isDown: isDown);
        for (var second = 0; second < 40; second++)
        {
            crew.Pass(1);
            var before = crew.SecondsLeft();
            crew.Leave((second % 4) + 1);
            Assert.InRange(crew.SecondsLeft(), before * 0.8f, (before * 1.5f) + 20);
            crew.Pass(0.2f, 0.2f);
            crew.Join((second % 4) + 1, new(0, 0.5f));
        }
    }

    [Fact]
    public void A_pile_never_goes_through_the_floor_or_the_first_person_of_it()
    {
        var crew = Crew(4);
        Run(crew, now =>
        {
            foreach (var (item, pose) in PilesInHands(now))
            {
                for (var i = 0; i <= 20; i++)
                {
                    var point = Vector3.Lerp(pose.Tail, pose.Front, i / 20f);
                    var isInside = MathF.Abs(point.X) < 0.93f + 0.12f && point.Z > -0.1f && point.Z < now.FloorTo - 0.05f;
                    Assert.True(!isInside || point.Y > 0.05f, $"{item} {point} floor {now.FloorTo}");
                    foreach (var person in now.People)
                    {
                        var feet = now.At(person).Feet;
                        var isIn = Vector2.Distance(feet, new(point.X, point.Z)) < 0.2f && point.Y is > 0 and < 1.6f;
                        Assert.False(isIn, $"{item} is in person {person} at {feet}, floor {now.FloorTo}");
                    }
                }
            }
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Nobody_stands_in_another_person(bool isDown)
    {
        var crew = Crew(4, isDown: isDown);
        var close = new Dictionary<(int, int), int>();
        Run(crew, now =>
        {
            foreach (var one in now.People)
            {
                foreach (var two in now.People.Where(two => two > one))
                {
                    // Two people can pass each other. Nobody can stay there.
                    var isClose = Vector2.Distance(now.At(one).Feet, now.At(two).Feet) < 0.3f;
                    close[(one, two)] = isClose ? close.GetValueOrDefault((one, two)) + 1 : 0;
                    Assert.True(close[(one, two)] * Tick < 0.6f, $"{one} and {two} at {now.At(one)} and {now.At(two)}, floor {now.FloorTo}");
                }
            }
        });
    }

    [Fact]
    public void The_two_piles_of_a_pair_do_not_move_together()
    {
        var crew = Crew(4);
        var (both, same) = (0, 0);
        Run(crew, now =>
        {
            var pair = PilesInHands(now).Select(pile => pile.Pose).ToArray();
            if (pair.Length == 2)
            {
                both++;
                same += pair[0].Front.Y < 0 && MathF.Abs(pair[0].Tail.Z - pair[1].Tail.Z) < 0.05f && MathF.Abs(pair[0].Tail.Y - pair[1].Tail.Y) < 0.05f ? 1 : 0;
            }
        });
        Assert.True(both > 0 && same < both / 4, $"{same} of {both}");
    }

    [Fact]
    public void Somebody_who_leaves_first_finishes_the_own_piece()
    {
        var crew = Crew(3);
        for (var i = 0; i < 400; i++)
        {
            crew.Pass(Tick);
        }
        foreach (var person in crew.People.ToArray())
        {
            crew.Leave(person);
        }
        for (var i = 0; i < 1_200 && crew.People.Count > 0; i++)
        {
            crew.Pass(0, Tick);
        }
        Assert.Empty(crew.People);
        Assert.DoesNotContain(crew.Items, crew.IsMoving);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_crew_that_begins_in_the_middle_finds_all_pieces_in_place(bool isDown)
    {
        var crew = new DeckCrew(Work(12), isDown);
        crew.Skip(0.5f);
        Assert.DoesNotContain(crew.Items, crew.IsMoving);
        Assert.InRange(crew.FloorTo, 6, 18);
        crew.Join(1, new(0, 0.5f));
        Run(crew, _ => { });
    }

    private static bool IsHeavy(DeckItem item) => item.Part is DeckPart.Piles or DeckPart.Beams or DeckPart.Cap;

    [Fact]
    public void A_child_leaves_the_logs_to_the_grown_people()
    {
        var crew = Crew(2);
        crew.Join(3, new(0, -0.5f), 0.7f);
        crew.Join(4, new(0.4f, -0.5f), 0.7f);
        var helps = 0;
        Run(crew, now =>
        {
            foreach (var item in now.Items.Where(item => now.Holds(3, item) || now.Holds(4, item)))
            {
                helps++;
                Assert.False(IsHeavy(item), $"A child has {item}.");
            }
        });
        Assert.True(helps > 0);
    }

    [Fact]
    public void Children_alone_still_build_the_whole_bridge()
    {
        var crew = new DeckCrew(Work(12), false);
        crew.Join(1, new(0, -0.5f), 0.7f);
        crew.Join(2, new(0.4f, -0.5f), 0.7f);
        Run(crew, _ => { });
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0.85f)]
    [InlineData(0.7f)]
    public void The_hands_of_a_builder_of_any_size_touch_the_pile(float size)
    {
        var crew = new DeckCrew(Work(12), false);
        for (var i = 1; i <= 4; i++)
        {
            crew.Join(i, new(0.4f * i, -0.5f), size);
        }
        var looked = 0;
        Run(crew, now =>
        {
            foreach (var (item, pose) in PilesInHands(now).Where(pile => pile.Pose.Tail.Y < 1.05f && pile.Pose.Front.Y > -0.5f))
            {
                foreach (var body in now.People.Where(person => now.Holds(person, item)).Select(now.At).Where(body => body.Hands == DeckHands.Hold))
                {
                    // The hands are one metre high and 0.4 m before the body of a person of the usual size.
                    looked++;
                    Assert.InRange(pose.Tail.Z - body.Feet.Y, (0.4f * size) - 0.06f, (0.4f * size) + 0.06f);
                    Assert.True(pose.Tail.Y <= size + 0.02f, $"{pose.Tail.Y} is over the hands of {size}.");
                }
            }
        });
        Assert.True(looked > 0);
    }
}
