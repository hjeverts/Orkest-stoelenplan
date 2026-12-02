namespace Orkest.Stoelenplan.Shared.Models;

/// <summary>
/// Zoekt een plek voor een nieuwe stoel bij de stoelen waar hij bij hoort (bv. de andere
/// klarinetten). De voorkeur gaat naar een plek in dezelfde rij, direct naast die stoelen;
/// daarvoor mogen de stoelen in die rij een stukje opschuiven (langs de rij, de opstelling
/// blijft verder gelijk). Kan dat niet zonder botsingen, dan komt hij op een vrije plek in de
/// rij ervoor of erachter, en anders op de dichtstbijzijnde vrije plek.
/// Rijen zijn bogen rond de dirigent of rechte rijen (bigband), net als bij <see cref="StoelenUitlijnen"/>.
/// </summary>
public static class StoelPlek
{
    private const double Diameter = StoelenUitlijnen.Diameter;

    /// <summary>Afstand tussen twee buren in een rij, van middelpunt tot middelpunt.</summary>
    private const double Afstand = Diameter + 6;

    /// <summary>Afstand tussen twee rijen, zoals in de standaardopstellingen.</summary>
    private const double RijAfstand = 80;

    /// <summary>Een nieuwe of verschoven stoel mag niet dichter dan dit bij een andere stoel staan.</summary>
    private const double VrijeRuimte = Diameter + 2;

    /// <summary>Extra "kosten" van een plek in een andere rij dan de buren, in pixels.</summary>
    private const double RijWisselBoete = 40;

    /// <summary>Hoe zwaar het verschuiven van bestaande stoelen telt, per pixel per stoel.</summary>
    private const double VerschuifGewicht = 0.2;

    /// <summary>
    /// De plek van de nieuwe stoel en de (eventueel een stukje verschoven) plekken van alle
    /// bestaande stoelen, in dezelfde volgorde als ze binnenkwamen.
    /// </summary>
    public sealed record Uitkomst((double X, double Y) NieuweStoel, IReadOnlyList<(double X, double Y)> Stoelen, int AantalVerschoven);

    private sealed record Optie((double X, double Y) Plek, (double X, double Y)[] Stoelen, double Kosten);

    /// <summary>
    /// <paramref name="alle"/> zijn de stoelen die er al staan, <paramref name="buren"/> de
    /// indexen (in <paramref name="alle"/>) van de stoelen waar de nieuwe bij moet komen. Zonder
    /// buren komt hij op de vrije plek die het dichtst bij het midden van het podium ligt.
    /// </summary>
    public static Uitkomst Zoek(IReadOnlyList<(double X, double Y)> alle, IReadOnlyCollection<int> buren)
    {
        var plekken = alle.ToArray();
        if (buren.Count == 0)
        {
            return new(DichtstbijVrij(alle, (Opstelling.PodiumBreedte / 2, Opstelling.PodiumHoogte / 2)), plekken, 0);
        }

        // Zo dicht mogelijk tegen een buur aan (gemeten na het eventuele opschuiven), aan de
        // kant van de groep in plaats van aan het verre uiteinde, en liefst in dezelfde rij.
        double Kosten((double X, double Y) plek, (double X, double Y)[] stoelen, bool inRij)
        {
            var burenPlekken = buren.Select(i => stoelen[i]).ToList();
            var midden = (burenPlekken.Average(b => b.X), burenPlekken.Average(b => b.Y));
            return burenPlekken.Min(b => AfstandTussen(plek, b)) + 0.1 * AfstandTussen(plek, midden)
                + (inRij ? 0 : RijWisselBoete);
        }

        // Niet vóór de voorste rij, tussen de dirigent en de rest van het orkest in.
        var voorsteRij = alle.Min(Straal) - 10;
        var opties = VrijePlekken(alle, buren.Select(i => alle[i]).ToList())
            .Where(k => IsVrij(k.Plek, alle) && Straal(k.Plek) >= voorsteRij)
            .Select(k => new Optie(k.Plek, plekken, Kosten(k.Plek, plekken, k.InRij)))
            .Concat(InRijSchuiven(alle, buren)
                .Select(o => o with { Kosten = Kosten(o.Plek, o.Stoelen, true) + VerschuifGewicht * o.Kosten }))
            .ToList();

        if (opties.Count == 0)
        {
            var midden = (buren.Average(i => alle[i].X), buren.Average(i => alle[i].Y));
            return new(DichtstbijVrij(alle, midden), plekken, 0);
        }

        var beste = opties.MinBy(o => o.Kosten)!;
        var stoelen = beste.Stoelen.Select(p => (Math.Round(p.X), Math.Round(p.Y))).ToList();
        var verschoven = Enumerable.Range(0, alle.Count).Count(i => AfstandTussen(alle[i], stoelen[i]) >= 1);
        return new((Math.Round(beste.Plek.X), Math.Round(beste.Plek.Y)), stoelen, verschoven);
    }

    // --- Ruimte maken in de eigen rij ------------------------------------------

    /// <summary>
    /// Voor elke rij met buren: de nieuwe stoel vóór of na het blok buren in die rij, waarbij
    /// de rest van de rij naar links, naar rechts of naar beide kanten opschuift. De kosten
    /// van zo'n optie zijn hier nog alleen de totale verschuiving van de bestaande stoelen.
    /// </summary>
    private static IEnumerable<Optie> InRijSchuiven(IReadOnlyList<(double X, double Y)> alle, IReadOnlyCollection<int> buren)
    {
        foreach (var (rij, recht) in StoelenUitlijnen.KiesRijen(alle))
        {
            var inRij = rij.Where(buren.Contains).ToList();
            if (inRij.Count == 0)
            {
                continue;
            }

            // Positie langs de rij: x bij een rechte rij, de hoek bij een boog.
            var straal = rij.Average(i => Straal(alle[i]));
            double Langs((double X, double Y) p) => recht ? p.X : Hoek(p);
            var stap = recht ? Afstand : Afstand / straal;
            var volgorde = rij.OrderBy(i => Langs(alle[i])).ToList();
            var u = volgorde.Select(i => Langs(alle[i])).ToList();
            var eerste = volgorde.FindIndex(inRij.Contains);
            var laatste = volgorde.FindLastIndex(inRij.Contains);

            foreach (var invoeg in new[] { eerste, laatste + 1 }.Distinct())
            {
                foreach (var links in (double[])[0, 0.5, 1])
                {
                    if (Schuif(alle, rij, recht, volgorde, u, stap, invoeg, links) is { } optie)
                    {
                        yield return optie;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Zet de nieuwe stoel op plek <paramref name="invoeg"/> in de rij en schuift de stoelen
    /// ervoor en erna net genoeg op; <paramref name="links"/> is welk deel van die ruimte aan de
    /// "lage" kant gemaakt wordt. Geeft <c>null</c> als er dan stoelen botsen of van het podium vallen.
    /// </summary>
    private static Optie? Schuif(IReadOnlyList<(double X, double Y)> alle, List<int> rij, bool recht,
        List<int> volgorde, List<double> u, double stap, int invoeg, double links)
    {
        var n = volgorde.Count;
        double nieuwU, naarLinks, naarRechts;
        if (invoeg == 0)
        {
            (naarLinks, naarRechts) = (0, (1 - links) * stap);
            nieuwU = u[0] - links * stap;
        }
        else if (invoeg == n)
        {
            (naarLinks, naarRechts) = (links * stap, 0);
            nieuwU = u[n - 1] + (1 - links) * stap;
        }
        else
        {
            var tekort = Math.Max(0, 2 * stap - (u[invoeg] - u[invoeg - 1]));
            (naarLinks, naarRechts) = (links * tekort, (1 - links) * tekort);
            nieuwU = (u[invoeg - 1] - naarLinks + u[invoeg] + naarRechts) / 2;
        }

        var plekken = alle.ToArray();
        for (var k = 0; k < n; k++)
        {
            var i = volgorde[k];
            plekken[i] = Verplaats(alle[i], recht, k < invoeg ? -naarLinks : naarRechts);
        }

        // De nieuwe stoel op de lijn tussen zijn buren in de rij.
        var buur = volgorde[Math.Clamp(invoeg, 0, n - 1)];
        var nieuw = recht
            ? (nieuwU, plekken[buur].Y)
            : OpBoog(Straal(alle[buur]), nieuwU);

        // Alleen de verschoven stoelen en de nieuwe hoeven gecontroleerd te worden; stoelen
        // die al te dicht bij iets stonden, mogen daar niet nog dichter bij komen.
        var anderen = Enumerable.Range(0, alle.Count).Where(i => !rij.Contains(i)).Select(i => alle[i]).ToList();
        if (!IsVrij(nieuw, anderen) || volgorde.Any(i => AfstandTussen(nieuw, plekken[i]) < Afstand - 1))
        {
            return null;
        }
        foreach (var i in volgorde)
        {
            if (plekken[i] == alle[i])
            {
                continue;
            }
            var voorheen = anderen.Count == 0 ? double.MaxValue : anderen.Min(a => AfstandTussen(alle[i], a));
            if (!OpPodium(plekken[i], alle[i].Y)
                || anderen.Any(a => AfstandTussen(plekken[i], a) < Math.Min(VrijeRuimte, voorheen)))
            {
                return null;
            }
        }

        var verschuiving = volgorde.Sum(i => AfstandTussen(alle[i], plekken[i]));
        return new Optie(nieuw, plekken, verschuiving);
    }

    /// <summary>Schuift een stoel <paramref name="delta"/> langs zijn rij: in x, of in hoek langs zijn eigen boog.</summary>
    private static (double X, double Y) Verplaats((double X, double Y) p, bool recht, double delta)
        => delta == 0 ? p : recht ? (p.X + delta, p.Y) : OpBoog(Straal(p), Hoek(p) + delta);

    // --- Vrije plekken zonder te schuiven -------------------------------------

    /// <summary>Plekken direct naast elke buur in dezelfde rij, en in de rijen ervoor en erachter.</summary>
    private static IEnumerable<((double X, double Y) Plek, bool InRij)> VrijePlekken(
        IReadOnlyList<(double X, double Y)> alle, IReadOnlyList<(double X, double Y)> buren)
    {
        foreach (var buur in buren)
        {
            var recht = InRechteRij(buur, alle);
            var straal = Straal(buur);
            var hoek = Hoek(buur);

            for (var k = 1; k <= 3; k++)
            {
                foreach (var kant in (int[])[-1, 1])
                {
                    yield return (recht
                        ? (buur.X + kant * k * Afstand, buur.Y)
                        : OpBoog(straal, hoek + kant * k * Afstand / straal), true);
                }
            }

            foreach (var rij in (int[])[-1, 1])
            {
                var rijStraal = straal + rij * RijAfstand;
                if (!recht && rijStraal < Diameter)
                {
                    continue;
                }
                foreach (var stap in (double[])[-1, -0.5, 0, 0.5, 1])
                {
                    yield return (recht
                        ? (buur.X + stap * Afstand, buur.Y - rij * RijAfstand)
                        : OpBoog(rijStraal, hoek + stap * Afstand / rijStraal), false);
                }
            }
        }
    }

    /// <summary>
    /// Of de stoel in een rechte rij staat (bv. een bigband): er staan minstens twee andere
    /// stoelen vlak naast hem op precies dezelfde hoogte. In een boog komt dat niet voor.
    /// </summary>
    private static bool InRechteRij((double X, double Y) stoel, IReadOnlyList<(double X, double Y)> alle)
        => alle.Count(s => Math.Abs(s.Y - stoel.Y) < 3 && Math.Abs(s.X - stoel.X) < 2.5 * Afstand) >= 3;

    /// <summary>De vrije plek die het dichtst bij <paramref name="doel"/> ligt (in stapjes van 10).</summary>
    private static (double X, double Y) DichtstbijVrij(IReadOnlyList<(double X, double Y)> alle, (double X, double Y) doel)
    {
        (double X, double Y)? beste = null;
        var besteAfstand = double.MaxValue;
        for (var x = Diameter / 2; x <= Opstelling.PodiumBreedte - Diameter / 2; x += 10)
        {
            for (var y = Diameter / 2; y <= Opstelling.PodiumHoogte - Diameter / 2; y += 10)
            {
                var afstand = AfstandTussen((x, y), doel);
                if (afstand < besteAfstand && IsVrij((x, y), alle))
                {
                    (beste, besteAfstand) = ((x, y), afstand);
                }
            }
        }

        // Podium helemaal vol: dan maar op het doel zelf, de gebruiker kan hem verslepen.
        var (bx, by) = beste ?? doel;
        return (Math.Round(bx), Math.Round(by));
    }

    // --- Hulpjes ---------------------------------------------------------------

    /// <summary>Op het podium, niet vóór of op de dirigent en niet over een andere stoel heen.</summary>
    private static bool IsVrij((double X, double Y) plek, IReadOnlyList<(double X, double Y)> alle)
        => OpPodium(plek, Opstelling.DirigentY)
            && AfstandTussen(plek, (Opstelling.DirigentX, Opstelling.DirigentY)) >= Diameter + 10
            && alle.All(s => AfstandTussen(plek, s) >= VrijeRuimte);

    /// <summary>Binnen het podium en niet lager dan <paramref name="maxY"/> (of de dirigent, als dat lager is).</summary>
    private static bool OpPodium((double X, double Y) plek, double maxY)
    {
        const double rand = Diameter / 2;
        return plek.X >= rand && plek.X <= Opstelling.PodiumBreedte - rand
            && plek.Y >= rand && plek.Y <= Math.Max(maxY, Opstelling.DirigentY);
    }

    private static (double X, double Y) OpBoog(double straal, double hoek)
        => (Opstelling.DirigentX + straal * Math.Cos(hoek), Opstelling.DirigentY - straal * Math.Sin(hoek));

    private static double Straal((double X, double Y) p) => AfstandTussen(p, (Opstelling.DirigentX, Opstelling.DirigentY));

    /// <summary>Hoek vanaf de dirigent in radialen: 0 = rechts, π/2 = recht vooruit, π = links.</summary>
    private static double Hoek((double X, double Y) p)
        => Math.Atan2(Opstelling.DirigentY - p.Y, p.X - Opstelling.DirigentX);

    private static double AfstandTussen((double X, double Y) a, (double X, double Y) b)
        => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));
}
