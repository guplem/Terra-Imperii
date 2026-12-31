using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using Xunit;

namespace Terra.Sim.Tests.Buildings;

public sealed partial class RoleTests
{
    // The tables, and the few rules about one special building, each with its reason.
    private static readonly string[] Permitted =
    [
        "Civilizations/Peoples/", "Civilizations/CityStage.cs", "Knowledge/PieceKinds.cs", "Buildings/BuildingKinds.cs", "Buildings/Doors.cs", "Buildings/SolidRows.cs",
        "Achievements/AchievementKinds.cs", // The city of brick is about this one house.
        "Orders/Order.cs", // The usual farm of an order that names none.
    ];

    [Fact]
    public void Each_building_has_a_role_and_a_stage()
    {
        Assert.DoesNotContain(Enum.GetValues<BuildingType>(), type => BuildingKinds.RoleOf(type) == Role.None);
        Assert.DoesNotContain(Enum.GetValues<BuildingType>(), type => BuildingKinds.Shared(type).Stage is < 1 or > 5);
        Assert.All(Enum.GetValues<Role>().Where(role => role != Role.None), role => Assert.Equal(role, BuildingKinds.RoleOf(BuildingKinds.Simplest(role))));
    }

    [Fact]
    public void Each_good_has_a_group() =>
        Assert.DoesNotContain(GoodKinds.All, good => GoodKinds.Of(good).Group == GoodGroup.None);

    [Fact]
    public void Each_home_has_beds_and_each_temple_and_market_reaches_some_homes()
    {
        foreach (var people in Enum.GetValues<Civilization>().Select(PeopleKinds.Of))
        {
            Assert.All(people.Buildings, type => Assert.Equal(BuildingKinds.RoleOf(type) == Role.Home, people.Of(type).Home is { Beds: > 0 }));
            Assert.All(people.All(Role.Temple).Concat(people.All(Role.Market)), type => Assert.True(people.Of(type).Reach > 0, $"{type}"));

            // A people changes the size or the price of a building, and never what it is for.
            Assert.All(people.Buildings, type => Assert.Equal(BuildingKinds.RoleOf(type), people.Of(type).Role));
        }
    }

    [Fact]
    public void The_simplest_home_comes_first() =>
        Assert.Equal([BuildingType.Hut, BuildingType.TimberHouse, BuildingType.BrickHouse], PeopleKinds.Of(Civilization.Rome).All(Role.Home));

    // A rule that names one building forgets the next one with the same role.
    [Fact]
    public void Only_the_tables_name_a_building()
    {
        var rules = Rules();
        Assert.Empty(Directory.EnumerateFiles(rules, "*.cs", SearchOption.AllDirectories)
            .Select(file => (Name: Path.GetRelativePath(rules, file).Replace('\\', '/'), Text: File.ReadAllText(file)))
            .Where(file => !file.Name.StartsWith("bin/", StringComparison.Ordinal) && !file.Name.StartsWith("obj/", StringComparison.Ordinal)
                && !Permitted.Any(name => file.Name.StartsWith(name, StringComparison.Ordinal)))
            .SelectMany(file => OneBuilding().Matches(file.Text).Select(match => $"{file.Name}: {match.Value}")));
    }

    private static string Rules([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "../../../../src/Sim"));

    [GeneratedRegex(@"BuildingType\.[A-Z]\w+")]
    private static partial Regex OneBuilding();
}
