namespace OrchestraSeating.Shared.Models;

/// <summary>
/// Tidies up the spacing between chairs without rearranging the setup. Chairs that stand
/// close together on (roughly) the same arc around the conductor form a row; that row is put
/// on a single arc with equal spacing, keeping the outer chairs and the order as they were.
/// Straight rows (e.g. a big band) are handled the same way, but horizontally. Loose chairs
/// stay where they are, unless they overlap another chair.
/// </summary>
public static class ChairAlignment
{
    /// <summary>Diameter of a chair on the stage, the same as in the plan.</summary>
    public const double Diameter = 60;

    /// <summary>Chairs closer together than this belong to the same row.</summary>
    private const double NeighbourDistance = Diameter * 1.9;

    /// <summary>How far chairs in one row may deviate from the arc (or straight line).</summary>
    private const double RowTolerance = 25;

    /// <summary>Smallest distance between two chairs in a row, centre to centre.</summary>
    private const double MinSpacing = Diameter + 6;

    /// <summary>Returns the new position for each chair (in the same order).</summary>
    public static IReadOnlyList<(double X, double Y)> Align(IReadOnlyList<(double X, double Y)> chairs)
    {
        var positions = chairs.ToArray();
        var inRow = new bool[positions.Length];

        foreach (var (row, straight) in FindRows(chairs))
        {
            if (straight)
            {
                AlignStraight(chairs, positions, row);
            }
            else
            {
                AlignArc(chairs, positions, row);
            }
            foreach (var i in row)
            {
                inRow[i] = true;
            }
        }

        PushLooseChairs(positions, inRow);
        return positions.Select(p => (Math.Round(p.X), Math.Round(p.Y))).ToList();
    }

    /// <summary>
    /// Finds arcs (same distance to the conductor) and straight rows (same height). At the
    /// sides of an arc layout, chairs from different arcs are also at the same height; so per
    /// chair the largest row wins, and with equal size the arc.
    /// </summary>
    internal static List<(List<int> Row, bool Straight)> FindRows(IReadOnlyList<(double X, double Y)> chairs)
    {
        var candidates = FindConnected(chairs, (a, b) => Math.Abs(Radius(a) - Radius(b)) < RowTolerance)
            .Select(row => (Row: row, Straight: false))
            .Concat(FindConnected(chairs, (a, b) => Math.Abs(a.Y - b.Y) < RowTolerance).Select(row => (Row: row, Straight: true)))
            .OrderByDescending(c => c.Row.Count)
            .ThenBy(c => c.Straight);

        var taken = new HashSet<int>();
        var chosen = new List<(List<int>, bool)>();
        foreach (var candidate in candidates)
        {
            if (candidate.Row.Any(taken.Contains))
            {
                continue;
            }
            chosen.Add(candidate);
            taken.UnionWith(candidate.Row);
        }
        return chosen;
    }

    /// <summary>Groups of two or more chairs linked through neighbours (close together and <paramref name="inLine"/>).</summary>
    private static List<List<int>> FindConnected(IReadOnlyList<(double X, double Y)> chairs,
        Func<(double X, double Y), (double X, double Y), bool> inLine)
    {
        var parent = Enumerable.Range(0, chairs.Count).ToArray();
        int Root(int i) => parent[i] == i ? i : parent[i] = Root(parent[i]);

        for (var i = 0; i < chairs.Count; i++)
        {
            for (var j = i + 1; j < chairs.Count; j++)
            {
                if (Distance(chairs[i], chairs[j]) < NeighbourDistance && inLine(chairs[i], chairs[j]))
                {
                    parent[Root(i)] = Root(j);
                }
            }
        }

        return Enumerable.Range(0, chairs.Count)
            .GroupBy(Root)
            .Select(g => g.ToList())
            .Where(g => g.Count >= 2)
            .ToList();
    }

    private static void AlignArc(IReadOnlyList<(double X, double Y)> chairs, (double X, double Y)[] positions, List<int> row)
    {
        var order = row.OrderBy(i => Angle(chairs[i])).ToList();
        var radius = Median(row.Select(i => Radius(chairs[i])));
        var from = Angle(chairs[order[0]]);
        var to = Angle(chairs[order[^1]]);

        // Too tight? Then widen the row around its middle, but not past the conductor.
        var needed = MinSpacing / radius * (order.Count - 1);
        if (to - from < needed)
        {
            (from, to) = Widen(from, to, needed, 0, Math.PI);
        }

        var step = (to - from) / (order.Count - 1);
        for (var k = 0; k < order.Count; k++)
        {
            var angle = from + k * step;
            positions[order[k]] = OnStage(
                Arrangement.ConductorX + radius * Math.Cos(angle),
                Arrangement.ConductorY - radius * Math.Sin(angle));
        }
    }

    private static void AlignStraight(IReadOnlyList<(double X, double Y)> chairs, (double X, double Y)[] positions, List<int> row)
    {
        var order = row.OrderBy(i => chairs[i].X).ToList();
        var y = Median(row.Select(i => chairs[i].Y));
        var from = chairs[order[0]].X;
        var to = chairs[order[^1]].X;

        var needed = MinSpacing * (order.Count - 1);
        if (to - from < needed)
        {
            (from, to) = Widen(from, to, needed, Diameter / 2, Arrangement.StageWidth - Diameter / 2);
        }

        var step = (to - from) / (order.Count - 1);
        for (var k = 0; k < order.Count; k++)
        {
            positions[order[k]] = OnStage(from + k * step, y);
        }
    }

    /// <summary>Makes [from, to] <paramref name="needed"/> wide around its middle, within [min, max].</summary>
    private static (double From, double To) Widen(double from, double to, double needed, double min, double max)
    {
        needed = Math.Min(needed, max - min);
        var middle = Math.Clamp((from + to) / 2, min + needed / 2, max - needed / 2);
        return (middle - needed / 2, middle + needed / 2);
    }

    /// <summary>Pushes loose chairs that overlap another chair a little out of the way.</summary>
    private static void PushLooseChairs((double X, double Y)[] positions, bool[] inRow)
    {
        for (var round = 0; round < 50; round++)
        {
            var moved = false;
            for (var i = 0; i < positions.Length; i++)
            {
                for (var j = 0; j < positions.Length; j++)
                {
                    if (i == j || inRow[i])
                    {
                        continue;
                    }

                    var distance = Distance(positions[i], positions[j]);
                    if (distance >= Diameter + 2)
                    {
                        continue;
                    }

                    // Away from the other chair; if they are exactly on top of each other, to the right.
                    var (dx, dy) = distance > 0.01
                        ? ((positions[i].X - positions[j].X) / distance, (positions[i].Y - positions[j].Y) / distance)
                        : (1.0, 0.0);
                    // Two loose chairs each move half the way; otherwise only the loose one moves.
                    var share = inRow[j] ? 1.0 : 0.5;
                    var push = (Diameter + 2 - distance) * share;
                    positions[i] = OnStage(positions[i].X + dx * push, positions[i].Y + dy * push);
                    moved = true;
                }
            }
            if (!moved)
            {
                return;
            }
        }
    }

    private static (double X, double Y) OnStage(double x, double y)
    {
        const double radius = Diameter / 2;
        return (Math.Clamp(x, radius, Arrangement.StageWidth - radius),
            Math.Clamp(y, radius, Arrangement.StageHeight - radius));
    }

    private static double Radius((double X, double Y) p)
        => Math.Sqrt(Math.Pow(p.X - Arrangement.ConductorX, 2) + Math.Pow(Arrangement.ConductorY - p.Y, 2));

    /// <summary>Angle from the conductor in radians: 0 = right, π/2 = straight ahead, π = left.</summary>
    private static double Angle((double X, double Y) p)
        => Math.Atan2(Arrangement.ConductorY - p.Y, p.X - Arrangement.ConductorX);

    private static double Distance((double X, double Y) a, (double X, double Y) b)
        => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToList();
        var middle = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }
}
