using static OrchestraSeating.Shared.Models.StandardInstruments;

namespace OrchestraSeating.Shared.Models;

public enum OrchestraType
{
    SymphonyOrchestra,

    /// <summary>Dutch/Belgian "harmonieorkest": a wind band with woodwinds, brass and percussion.</summary>
    ConcertBand,

    /// <summary>Dutch/Belgian "fanfareorkest": flugelhorns, saxophones and brass, no other woodwinds.</summary>
    FanfareBand,

    BrassBand,
    BigBand,
}

/// <summary>
/// Common arrangements per orchestra type, seen from the conductor (audience at the bottom).
/// They are starting points: chairs can then be moved, added and removed freely.
/// </summary>
public static class StandardArrangements
{
    private readonly record struct Group(string InstrumentId, int Count, string Part);

    private static Group G(string instrumentId, int count, string part = "") => new(instrumentId, count, part);

    public static List<Chair> Create(OrchestraType type) => type switch
    {
        OrchestraType.SymphonyOrchestra => SymphonyOrchestra(),
        OrchestraType.ConcertBand => ConcertBand(),
        OrchestraType.FanfareBand => FanfareBand(),
        OrchestraType.BrassBand => BrassBand(),
        OrchestraType.BigBand => BigBand(),
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };

    /// <summary>Strings in semicircles, woodwinds in the middle, brass and percussion at the back.</summary>
    private static List<Chair> SymphonyOrchestra()
    {
        var c = new List<Chair>();
        Arc(c, 170, 180, 0, G(Violin, 2, "1"), G(Violin, 2, "2"), G(Viola, 2), G(Cello, 2));
        Arc(c, 250, 180, 0, G(Violin, 3, "1"), G(Violin, 3, "2"), G(Viola, 3), G(Cello, 3));
        Arc(c, 330, 180, 0, G(Violin, 4, "1"), G(Violin, 4, "2"), G(Viola, 4), G(Cello, 4));
        Arc(c, 410, 175, 150, G(Harp, 1), G(Piano, 1));
        Arc(c, 410, 125, 55, G(Piccolo, 1), G(Flute, 2), G(Oboe, 2), G(CorAnglais, 1));
        Arc(c, 410, 40, 10, G(DoubleBass, 3));
        Arc(c, 490, 175, 130, G(Horn, 4));
        Arc(c, 490, 120, 60, G(Clarinet, 2), G(BassClarinet, 1), G(Bassoon, 2), G(Contrabassoon, 1));
        Arc(c, 570, 150, 125, G(Trumpet, 3));
        Arc(c, 570, 120, 85, G(Trombone, 2), G(BassTrombone, 1), G(Tuba, 1));
        Arc(c, 570, 80, 70, G(Timpani, 1));
        Arc(c, 570, 65, 35, G(Percussion, 3));
        return c;
    }

    /// <summary>
    /// Clarinets on the left in three rows, oboes in the middle and flutes on the right in two
    /// rows; bass clarinets and bassoons in the middle of the 3rd row with the saxophones to
    /// their right, behind the flutes. Euphoniums and baritones on the right behind them,
    /// horns on the left in front of the trumpets. On the back wind row, trumpets (to the
    /// left) and trombones (to the right) start in the middle, with the tubas and the
    /// baritone saxophone to the right of them; percussion is behind them.
    /// </summary>
    private static List<Chair> ConcertBand()
    {
        var c = new List<Chair>();
        // Row 1: 1st clarinets – oboes – 1st flutes and piccolo
        Arc(c, 190, 180, 0, G(Clarinet, 3, "1"), G(EbClarinet, 1), G(Oboe, 2), G(Flute, 2, "1"), G(Piccolo, 1));
        // Row 2: 2nd clarinets on the left, 2nd flutes on the right
        Arc(c, 265, 180, 110, G(Clarinet, 4, "2"));
        Arc(c, 265, 70, 0, G(Flute, 4, "2"));
        // Row 3: 3rd clarinets – bass clarinets and bassoons – saxophones (altos in front)
        Arc(c, 340, 180, 105, G(Clarinet, 5, "3"), G(AltoClarinet, 1));
        Arc(c, 340, 105, 60, G(BassClarinet, 2), G(Bassoon, 2));
        Arc(c, 340, 60, 0, G(AltoSaxophone, 1, "1"), G(AltoSaxophone, 1, "2"), G(TenorSaxophone, 2));
        // Row 4: horns on the left in front of the trumpets; euphoniums and baritones on the right
        Arc(c, 415, 150, 112, G(Horn, 4));
        Arc(c, 415, 58, 2, G(Euphonium, 2), G(Baritone, 2));
        // Row 5: trumpets from the middle to the left; trombones, tubas and baritone
        // saxophone from the middle to the right
        Arc(c, 490, 91, 145, G(Trumpet, 2, "1"), G(Trumpet, 2, "2"), G(Trumpet, 2, "3"));
        Arc(c, 490, 89, 18, G(Trombone, 1, "1"), G(Trombone, 1, "2"), G(Trombone, 1, "3"), G(BassTrombone, 1),
            G(Tuba, 3), G(BaritoneSaxophone, 1));
        // At the back: percussion
        Arc(c, 565, 110, 70, G(Timpani, 1), G(Percussion, 3), G(Mallets, 1));
        return c;
    }

    /// <summary>Flugelhorns front left, saxophones front right, brass and basses behind them.</summary>
    private static List<Chair> FanfareBand()
    {
        var c = new List<Chair>();
        Arc(c, 170, 180, 0, G(Flugelhorn, 2, "1"), G(Flugelhorn, 2, "2"), G(SopranoSaxophone, 1),
            G(AltoSaxophone, 1, "1"), G(AltoSaxophone, 1, "2"), G(TenorSaxophone, 1));
        Arc(c, 250, 180, 0, G(Flugelhorn, 2, "1"), G(Flugelhorn, 2, "2"), G(TenorHorn, 2), G(Baritone, 2),
            G(Euphonium, 2), G(TenorSaxophone, 1), G(BaritoneSaxophone, 1));
        Arc(c, 330, 170, 10, G(Trumpet, 2, "1"), G(Trumpet, 2, "2"), G(Horn, 3),
            G(Trombone, 1, "1"), G(Trombone, 1, "2"), G(Trombone, 1, "3"), G(BassTrombone, 1));
        Arc(c, 410, 120, 60, G(EbBass, 2), G(BbBass, 2));
        Arc(c, 490, 110, 70, G(Timpani, 1), G(Percussion, 3));
        return c;
    }

    /// <summary>
    /// Classic British "horseshoe" layout: solo cornets front left, flugelhorn and tenor horns
    /// in the middle, euphoniums front right; behind them the other cornets, baritones and
    /// trombones, then the basses and percussion at the back.
    /// </summary>
    private static List<Chair> BrassBand()
    {
        var c = new List<Chair>();
        Arc(c, 220, 180, 0, G(Cornet, 4, "Solo"), G(Flugelhorn, 1), G(TenorHorn, 1, "Solo"),
            G(TenorHorn, 1, "1"), G(TenorHorn, 1, "2"), G(Euphonium, 2));
        Arc(c, 320, 180, 0, G(SopranoCornet, 1), G(Cornet, 1, "Rep"), G(Cornet, 2, "2"), G(Cornet, 2, "3"),
            G(Baritone, 1, "1"), G(Baritone, 1, "2"), G(Trombone, 1, "1"), G(Trombone, 1, "2"), G(BassTrombone, 1));
        Arc(c, 420, 115, 65, G(EbBass, 2), G(BbBass, 2));
        Arc(c, 520, 125, 55, G(Timpani, 1), G(Percussion, 3), G(Mallets, 1));
        return c;
    }

    /// <summary>
    /// Three rows of winds (saxophones, trombones, trumpets) with the lead parts in one line,
    /// and the rhythm section on the left.
    /// </summary>
    private static List<Chair> BigBand()
    {
        var c = new List<Chair>();
        Row(c, 520, 500, 80, G(BaritoneSaxophone, 1), G(TenorSaxophone, 1, "2"), G(AltoSaxophone, 1, "2"),
            G(AltoSaxophone, 1, "1"), G(TenorSaxophone, 1, "1"));
        Row(c, 410, 580, 80, G(BassTrombone, 1), G(Trombone, 1, "3"), G(Trombone, 1, "1"), G(Trombone, 1, "2"));
        Row(c, 300, 580, 80, G(Trumpet, 1, "4"), G(Trumpet, 1, "3"), G(Trumpet, 1, "1"), G(Trumpet, 1, "2"));
        Single(c, Piano, 200, 510);
        Single(c, Guitar, 310, 560);
        Single(c, BassGuitar, 270, 400);
        Single(c, DrumKit, 390, 300);
        Single(c, Vocals, 1000, 590);
        return c;
    }

    /// <summary>
    /// Places the groups one after another on a circular arc around the conductor. Angles in
    /// degrees: 180 = far left, 90 = straight ahead (back of the stage), 0 = far right.
    /// </summary>
    private static void Arc(List<Chair> chairs, double radius, double fromAngle, double toAngle, params Group[] groups)
    {
        var step = (toAngle - fromAngle) / groups.Sum(g => g.Count);
        var i = 0;
        foreach (var group in groups)
        {
            for (var k = 0; k < group.Count; k++, i++)
            {
                var angle = (fromAngle + (i + 0.5) * step) * Math.PI / 180;
                Add(chairs, group, Arrangement.ConductorX + radius * Math.Cos(angle),
                    Arrangement.ConductorY - radius * Math.Sin(angle));
            }
        }
    }

    /// <summary>Places the groups one after another in a straight row, from left to right.</summary>
    private static void Row(List<Chair> chairs, double y, double fromX, double stepX, params Group[] groups)
    {
        var i = 0;
        foreach (var group in groups)
        {
            for (var k = 0; k < group.Count; k++, i++)
            {
                Add(chairs, group, fromX + i * stepX, y);
            }
        }
    }

    private static void Single(List<Chair> chairs, string instrumentId, double x, double y)
        => Add(chairs, G(instrumentId, 1), x, y);

    private static void Add(List<Chair> chairs, Group group, double x, double y)
        => chairs.Add(new Chair
        {
            InstrumentId = group.InstrumentId,
            Part = group.Part,
            X = Math.Round(x),
            Y = Math.Round(y),
        });
}
