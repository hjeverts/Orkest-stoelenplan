namespace OrchestraSeating.Shared.Models;

/// <summary>
/// Finds a place for a new chair next to the chairs it belongs with (e.g. the other
/// clarinets). The preferred place is in the same row, right next to those chairs; for that,
/// the chairs in that row may shift a little (along the row, the rest of the setup stays the
/// same). If that is not possible without overlaps, it goes to a free place in the row in
/// front or behind, and otherwise to the nearest free place.
/// Rows are arcs around the conductor or straight rows (big band), as in <see cref="ChairAlignment"/>.
/// </summary>
public static class ChairPlacement
{
    private const double Diameter = ChairAlignment.Diameter;

    /// <summary>Distance between two neighbours in a row, centre to centre.</summary>
    private const double Spacing = Diameter + 6;

    /// <summary>Distance between two rows, as in the standard arrangements.</summary>
    private const double RowSpacing = 80;

    /// <summary>A new or shifted chair may not be closer than this to another chair.</summary>
    private const double Clearance = Diameter + 2;

    /// <summary>Extra "cost" of a place in a different row than the neighbours, in pixels.</summary>
    private const double RowChangePenalty = 40;

    /// <summary>How much shifting existing chairs counts, per pixel per chair.</summary>
    private const double ShiftWeight = 0.2;

    /// <summary>
    /// The position of the new chair and the (possibly slightly shifted) positions of all
    /// existing chairs, in the same order as they came in.
    /// </summary>
    public sealed record Result((double X, double Y) NewChair, IReadOnlyList<(double X, double Y)> Chairs, int ShiftedCount);

    private sealed record Option((double X, double Y) Position, (double X, double Y)[] Chairs, double Cost);

    /// <summary>
    /// <paramref name="all"/> are the chairs already on the stage, <paramref name="neighbours"/>
    /// the indexes (into <paramref name="all"/>) of the chairs the new one should join. Without
    /// neighbours it goes to the free place closest to the centre of the stage.
    /// </summary>
    public static Result Find(IReadOnlyList<(double X, double Y)> all, IReadOnlyCollection<int> neighbours)
    {
        var positions = all.ToArray();
        if (neighbours.Count == 0)
        {
            return new(NearestFree(all, (Arrangement.StageWidth / 2, Arrangement.StageHeight / 2)), positions, 0);
        }

        // As close as possible to a neighbour (measured after any shifting), on the side of the
        // group rather than at the far end, and preferably in the same row.
        double Cost((double X, double Y) position, (double X, double Y)[] chairs, bool inRow)
        {
            var neighbourPositions = neighbours.Select(i => chairs[i]).ToList();
            var centre = (neighbourPositions.Average(b => b.X), neighbourPositions.Average(b => b.Y));
            return neighbourPositions.Min(b => DistanceBetween(position, b)) + 0.1 * DistanceBetween(position, centre)
                + (inRow ? 0 : RowChangePenalty);
        }

        // Not in front of the front row, between the conductor and the rest of the orchestra.
        var frontRow = all.Min(Radius) - 10;
        var options = FreePlaces(all, neighbours.Select(i => all[i]).ToList())
            .Where(c => IsFree(c.Position, all) && Radius(c.Position) >= frontRow)
            .Select(c => new Option(c.Position, positions, Cost(c.Position, positions, c.InRow)))
            .Concat(ShiftWithinRow(all, neighbours)
                .Select(o => o with { Cost = Cost(o.Position, o.Chairs, true) + ShiftWeight * o.Cost }))
            .ToList();

        if (options.Count == 0)
        {
            var centre = (neighbours.Average(i => all[i].X), neighbours.Average(i => all[i].Y));
            return new(NearestFree(all, centre), positions, 0);
        }

        var best = options.MinBy(o => o.Cost)!;
        var chairs = best.Chairs.Select(p => (Math.Round(p.X), Math.Round(p.Y))).ToList();
        var shifted = Enumerable.Range(0, all.Count).Count(i => DistanceBetween(all[i], chairs[i]) >= 1);
        return new((Math.Round(best.Position.X), Math.Round(best.Position.Y)), chairs, shifted);
    }

    // --- Making room in the neighbours' own row -----------------------------------

    /// <summary>
    /// For every row with neighbours: the new chair before or after the block of neighbours in
    /// that row, with the rest of the row shifting left, right or both ways. The cost of such
    /// an option is, at this point, only the total shift of the existing chairs.
    /// </summary>
    private static IEnumerable<Option> ShiftWithinRow(IReadOnlyList<(double X, double Y)> all, IReadOnlyCollection<int> neighbours)
    {
        foreach (var (row, straight) in ChairAlignment.FindRows(all))
        {
            var inRow = row.Where(neighbours.Contains).ToList();
            if (inRow.Count == 0)
            {
                continue;
            }

            // Position along the row: x for a straight row, the angle for an arc.
            var radius = row.Average(i => Radius(all[i]));
            double Along((double X, double Y) p) => straight ? p.X : Angle(p);
            var step = straight ? Spacing : Spacing / radius;
            var order = row.OrderBy(i => Along(all[i])).ToList();
            var u = order.Select(i => Along(all[i])).ToList();
            var first = order.FindIndex(inRow.Contains);
            var last = order.FindLastIndex(inRow.Contains);

            foreach (var insertAt in new[] { first, last + 1 }.Distinct())
            {
                foreach (var lowShare in (double[])[0, 0.5, 1])
                {
                    if (Shift(all, row, straight, order, u, step, insertAt, lowShare) is { } option)
                    {
                        yield return option;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Puts the new chair at position <paramref name="insertAt"/> in the row and shifts the chairs
    /// before and after it just enough; <paramref name="lowShare"/> is the part of that room made
    /// on the "low" side. Returns <c>null</c> if chairs would then overlap or fall off the stage.
    /// </summary>
    private static Option? Shift(IReadOnlyList<(double X, double Y)> all, List<int> row, bool straight,
        List<int> order, List<double> u, double step, int insertAt, double lowShare)
    {
        var n = order.Count;
        double newU, towardsLow, towardsHigh;
        if (insertAt == 0)
        {
            (towardsLow, towardsHigh) = (0, (1 - lowShare) * step);
            newU = u[0] - lowShare * step;
        }
        else if (insertAt == n)
        {
            (towardsLow, towardsHigh) = (lowShare * step, 0);
            newU = u[n - 1] + (1 - lowShare) * step;
        }
        else
        {
            var shortage = Math.Max(0, 2 * step - (u[insertAt] - u[insertAt - 1]));
            (towardsLow, towardsHigh) = (lowShare * shortage, (1 - lowShare) * shortage);
            newU = (u[insertAt - 1] - towardsLow + u[insertAt] + towardsHigh) / 2;
        }

        var positions = all.ToArray();
        for (var k = 0; k < n; k++)
        {
            var i = order[k];
            positions[i] = Move(all[i], straight, k < insertAt ? -towardsLow : towardsHigh);
        }

        // The new chair on the line between its neighbours in the row.
        var neighbour = order[Math.Clamp(insertAt, 0, n - 1)];
        var newChair = straight
            ? (newU, positions[neighbour].Y)
            : OnArc(Radius(all[neighbour]), newU);

        // Only the shifted chairs and the new one need checking; chairs that were already too
        // close to something may not get any closer to it.
        var others = Enumerable.Range(0, all.Count).Where(i => !row.Contains(i)).Select(i => all[i]).ToList();
        if (!IsFree(newChair, others) || order.Any(i => DistanceBetween(newChair, positions[i]) < Spacing - 1))
        {
            return null;
        }
        foreach (var i in order)
        {
            if (positions[i] == all[i])
            {
                continue;
            }
            var before = others.Count == 0 ? double.MaxValue : others.Min(a => DistanceBetween(all[i], a));
            if (!OnStage(positions[i], all[i].Y)
                || others.Any(a => DistanceBetween(positions[i], a) < Math.Min(Clearance, before)))
            {
                return null;
            }
        }

        var totalShift = order.Sum(i => DistanceBetween(all[i], positions[i]));
        return new Option(newChair, positions, totalShift);
    }

    /// <summary>Moves a chair <paramref name="delta"/> along its row: in x, or in angle along its own arc.</summary>
    private static (double X, double Y) Move((double X, double Y) p, bool straight, double delta)
        => delta == 0 ? p : straight ? (p.X + delta, p.Y) : OnArc(Radius(p), Angle(p) + delta);

    // --- Free places without shifting ----------------------------------------------

    /// <summary>Places right next to each neighbour in the same row, and in the rows in front and behind.</summary>
    private static IEnumerable<((double X, double Y) Position, bool InRow)> FreePlaces(
        IReadOnlyList<(double X, double Y)> all, IReadOnlyList<(double X, double Y)> neighbours)
    {
        foreach (var neighbour in neighbours)
        {
            var straight = InStraightRow(neighbour, all);
            var radius = Radius(neighbour);
            var angle = Angle(neighbour);

            for (var k = 1; k <= 3; k++)
            {
                foreach (var side in (int[])[-1, 1])
                {
                    yield return (straight
                        ? (neighbour.X + side * k * Spacing, neighbour.Y)
                        : OnArc(radius, angle + side * k * Spacing / radius), true);
                }
            }

            foreach (var row in (int[])[-1, 1])
            {
                var rowRadius = radius + row * RowSpacing;
                if (!straight && rowRadius < Diameter)
                {
                    continue;
                }
                foreach (var step in (double[])[-1, -0.5, 0, 0.5, 1])
                {
                    yield return (straight
                        ? (neighbour.X + step * Spacing, neighbour.Y - row * RowSpacing)
                        : OnArc(rowRadius, angle + step * Spacing / rowRadius), false);
                }
            }
        }
    }

    /// <summary>
    /// Whether the chair stands in a straight row (e.g. a big band): at least two other chairs
    /// right next to it at exactly the same height. That never happens in an arc.
    /// </summary>
    private static bool InStraightRow((double X, double Y) chair, IReadOnlyList<(double X, double Y)> all)
        => all.Count(s => Math.Abs(s.Y - chair.Y) < 3 && Math.Abs(s.X - chair.X) < 2.5 * Spacing) >= 3;

    /// <summary>The free place closest to <paramref name="target"/> (in steps of 10).</summary>
    private static (double X, double Y) NearestFree(IReadOnlyList<(double X, double Y)> all, (double X, double Y) target)
    {
        (double X, double Y)? best = null;
        var bestDistance = double.MaxValue;
        for (var x = Diameter / 2; x <= Arrangement.StageWidth - Diameter / 2; x += 10)
        {
            for (var y = Diameter / 2; y <= Arrangement.StageHeight - Diameter / 2; y += 10)
            {
                var distance = DistanceBetween((x, y), target);
                if (distance < bestDistance && IsFree((x, y), all))
                {
                    (best, bestDistance) = ((x, y), distance);
                }
            }
        }

        // Stage completely full: then use the target itself, the user can drag the chair.
        var (bx, by) = best ?? target;
        return (Math.Round(bx), Math.Round(by));
    }

    // --- Helpers ---------------------------------------------------------------------

    /// <summary>On the stage, not in front of or on the conductor, and not overlapping another chair.</summary>
    private static bool IsFree((double X, double Y) position, IReadOnlyList<(double X, double Y)> all)
        => OnStage(position, Arrangement.ConductorY)
            && DistanceBetween(position, (Arrangement.ConductorX, Arrangement.ConductorY)) >= Diameter + 10
            && all.All(s => DistanceBetween(position, s) >= Clearance);

    /// <summary>Within the stage and not lower than <paramref name="maxY"/> (or the conductor, if that is lower).</summary>
    private static bool OnStage((double X, double Y) position, double maxY)
    {
        const double edge = Diameter / 2;
        return position.X >= edge && position.X <= Arrangement.StageWidth - edge
            && position.Y >= edge && position.Y <= Math.Max(maxY, Arrangement.ConductorY);
    }

    private static (double X, double Y) OnArc(double radius, double angle)
        => (Arrangement.ConductorX + radius * Math.Cos(angle), Arrangement.ConductorY - radius * Math.Sin(angle));

    private static double Radius((double X, double Y) p) => DistanceBetween(p, (Arrangement.ConductorX, Arrangement.ConductorY));

    /// <summary>Angle from the conductor in radians: 0 = right, π/2 = straight ahead, π = left.</summary>
    private static double Angle((double X, double Y) p)
        => Math.Atan2(Arrangement.ConductorY - p.Y, p.X - Arrangement.ConductorX);

    private static double DistanceBetween((double X, double Y) a, (double X, double Y) b)
        => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));
}
