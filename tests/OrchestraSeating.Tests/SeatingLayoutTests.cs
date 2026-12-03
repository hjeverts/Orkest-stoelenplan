using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Tests;

/// <summary>The standard arrangements, aligning chairs and placing a new chair: chairs stay on the stage and never overlap.</summary>
public class SeatingLayoutTests
{
    private const double Radius = ChairAlignment.Diameter / 2;

    public static TheoryData<OrchestraType> OrchestraTypes() => new(Enum.GetValues<OrchestraType>());

    [Theory]
    [MemberData(nameof(OrchestraTypes))]
    public void Standard_arrangement_is_valid(OrchestraType type)
    {
        var chairs = StandardArrangements.Create(type);

        Assert.NotEmpty(chairs);
        Assert.Equal(chairs.Count, chairs.Select(c => c.Id).Distinct().Count());
        Assert.All(chairs, c => Assert.True(StandardInstruments.IsStandard(c.InstrumentId), c.InstrumentId));
        AssertOnStageWithoutOverlap(chairs.Select(c => (c.X, c.Y)).ToList(), type.ToString());
    }

    [Theory]
    [MemberData(nameof(OrchestraTypes))]
    public void Aligning_keeps_chairs_apart_and_is_stable(OrchestraType type)
    {
        var chairs = StandardArrangements.Create(type).Select(c => (c.X, c.Y)).ToList();

        var aligned = ChairAlignment.Align(chairs);
        var again = ChairAlignment.Align(aligned);

        Assert.Equal(chairs.Count, aligned.Count);
        AssertOnStageWithoutOverlap(aligned, $"{type}, aligned");
        // Aligning an aligned arrangement changes nothing worth seeing (rounding to whole pixels aside).
        Assert.All(aligned.Zip(again), pair =>
        {
            Assert.InRange(Math.Abs(pair.First.X - pair.Second.X), 0, 1.5);
            Assert.InRange(Math.Abs(pair.First.Y - pair.Second.Y), 0, 1.5);
        });
    }

    [Theory]
    [MemberData(nameof(OrchestraTypes))]
    public void New_chair_next_to_its_section_fits(OrchestraType type)
    {
        var chairs = StandardArrangements.Create(type);
        var positions = chairs.Select(c => (c.X, c.Y)).ToList();

        foreach (var instrument in chairs.Select(c => c.InstrumentId).Distinct())
        {
            var neighbours = chairs.Select((c, i) => (c, i)).Where(x => x.c.InstrumentId == instrument).Select(x => x.i).ToList();

            var result = ChairPlacement.Find(positions, neighbours);

            Assert.Equal(positions.Count, result.Chairs.Count);
            AssertOnStageWithoutOverlap([.. result.Chairs, result.NewChair], $"{type}, new {instrument} chair");
        }
    }

    private static void AssertOnStageWithoutOverlap(IReadOnlyList<(double X, double Y)> chairs, string what)
    {
        foreach (var (x, y) in chairs)
        {
            Assert.True(x >= Radius && x <= Arrangement.StageWidth - Radius && y >= Radius && y <= Arrangement.StageHeight - Radius,
                $"{what}: chair at ({x:0},{y:0}) is (partly) off the stage.");
        }
        for (var i = 0; i < chairs.Count; i++)
        {
            for (var j = i + 1; j < chairs.Count; j++)
            {
                var distance = Math.Sqrt(Math.Pow(chairs[i].X - chairs[j].X, 2) + Math.Pow(chairs[i].Y - chairs[j].Y, 2));
                Assert.True(distance >= ChairAlignment.Diameter - 0.5,
                    $"{what}: chairs at ({chairs[i].X:0},{chairs[i].Y:0}) and ({chairs[j].X:0},{chairs[j].Y:0}) overlap ({distance:0.0} px apart).");
            }
        }
    }
}
