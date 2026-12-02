namespace OrchestraSeating.Shared.Models;

/// <summary>
/// All instruments found in a symphony orchestra, concert band, fanfare band, brass band or
/// big band. The <c>Id</c>s are stored in arrangements, so do not change them lightly.
/// </summary>
public static class StandardInstruments
{
    // Strings
    public const string Violin = "viool";
    public const string Viola = "altviool";
    public const string Cello = "cello";
    public const string DoubleBass = "contrabas";

    // Woodwinds
    public const string Piccolo = "piccolo";
    public const string Flute = "fluit";
    public const string Oboe = "hobo";
    public const string CorAnglais = "engelse-hoorn";
    public const string EbClarinet = "es-klarinet";
    public const string Clarinet = "klarinet";
    public const string AltoClarinet = "altklarinet";
    public const string BassClarinet = "basklarinet";
    public const string Bassoon = "fagot";
    public const string Contrabassoon = "contrafagot";

    // Saxophones
    public const string SopranoSaxophone = "sopraansaxofoon";
    public const string AltoSaxophone = "altsaxofoon";
    public const string TenorSaxophone = "tenorsaxofoon";
    public const string BaritoneSaxophone = "baritonsaxofoon";

    // Brass
    public const string SopranoCornet = "sopraancornet";
    public const string Cornet = "cornet";
    public const string Trumpet = "trompet";
    public const string Flugelhorn = "bugel";
    public const string TenorHorn = "althoorn";
    public const string Horn = "hoorn";
    public const string Baritone = "bariton";
    public const string Euphonium = "euphonium";
    public const string Trombone = "trombone";
    public const string BassTrombone = "bastrombone";
    public const string EbBass = "es-bas";
    public const string BbBass = "bes-bas";
    public const string Tuba = "tuba";

    // Percussion
    public const string Timpani = "pauken";
    public const string Percussion = "slagwerk";
    public const string Mallets = "mallets";

    // Rhythm section
    public const string DrumKit = "drumstel";
    public const string Piano = "piano";
    public const string Guitar = "gitaar";
    public const string BassGuitar = "basgitaar";

    // Other
    public const string Harp = "harp";
    public const string Vocals = "zang";

    public static IReadOnlyList<Instrument> All { get; } =
    [
        Create(Violin, "Viool", "Vl", InstrumentGroup.Strings, "#F4A6A6"),
        Create(Viola, "Altviool", "Alt", InstrumentGroup.Strings, "#F3D9A4"),
        Create(Cello, "Cello", "Vc", InstrumentGroup.Strings, "#D9B8E8"),
        Create(DoubleBass, "Contrabas", "Cb", InstrumentGroup.Strings, "#C3B1E1"),

        Create(Piccolo, "Piccolo", "Picc", InstrumentGroup.Woodwinds, "#D4EDD4"),
        Create(Flute, "Dwarsfluit", "Fl", InstrumentGroup.Woodwinds, "#BFE3C0"),
        Create(Oboe, "Hobo", "Hb", InstrumentGroup.Woodwinds, "#A8D8B0"),
        Create(CorAnglais, "Engelse hoorn", "EH", InstrumentGroup.Woodwinds, "#93CFA0"),
        Create(EbClarinet, "Es-klarinet", "Es-kl", InstrumentGroup.Woodwinds, "#B8E6DC"),
        Create(Clarinet, "Klarinet", "Kl", InstrumentGroup.Woodwinds, "#9FD3C7"),
        Create(AltoClarinet, "Altklarinet", "Akl", InstrumentGroup.Woodwinds, "#8CCBBE"),
        Create(BassClarinet, "Basklarinet", "Bkl", InstrumentGroup.Woodwinds, "#7FC3B4"),
        Create(Bassoon, "Fagot", "Fg", InstrumentGroup.Woodwinds, "#B5D99C"),
        Create(Contrabassoon, "Contrafagot", "Cfg", InstrumentGroup.Woodwinds, "#A3CF86"),

        Create(SopranoSaxophone, "Sopraansaxofoon", "S.sax", InstrumentGroup.Saxophones, "#CFE0F7"),
        Create(AltoSaxophone, "Altsaxofoon", "A.sax", InstrumentGroup.Saxophones, "#B7D0F2"),
        Create(TenorSaxophone, "Tenorsaxofoon", "T.sax", InstrumentGroup.Saxophones, "#A0C0EC"),
        Create(BaritoneSaxophone, "Baritonsaxofoon", "B.sax", InstrumentGroup.Saxophones, "#8DB2E6"),

        Create(SopranoCornet, "Sopraancornet (Es)", "Sop", InstrumentGroup.Brass, "#FFF2B3"),
        Create(Cornet, "Cornet", "Cor", InstrumentGroup.Brass, "#FFE38A"),
        Create(Trumpet, "Trompet", "Tp", InstrumentGroup.Brass, "#FFD166"),
        Create(Flugelhorn, "Bugel", "Bug", InstrumentGroup.Brass, "#FFDC7A"),
        Create(TenorHorn, "Althoorn (Es)", "Ahn", InstrumentGroup.Brass, "#F9D8A8"),
        Create(Horn, "Hoorn", "Hn", InstrumentGroup.Brass, "#F7C98B"),
        Create(Baritone, "Bariton", "Bar", InstrumentGroup.Brass, "#F4B97A"),
        Create(Euphonium, "Euphonium", "Euph", InstrumentGroup.Brass, "#F0A868"),
        Create(Trombone, "Trombone", "Tb", InstrumentGroup.Brass, "#FFC078"),
        Create(BassTrombone, "Bastrombone", "Btb", InstrumentGroup.Brass, "#F5AE63"),
        Create(EbBass, "Es-bas", "Es-b", InstrumentGroup.Brass, "#E8B48A"),
        Create(BbBass, "Bes-bas", "Bes-b", InstrumentGroup.Brass, "#DDA276"),
        Create(Tuba, "Tuba", "Tu", InstrumentGroup.Brass, "#F5B971"),

        Create(Timpani, "Pauken", "Pk", InstrumentGroup.Percussion, "#D5D9E0"),
        Create(Percussion, "Slagwerk", "Slw", InstrumentGroup.Percussion, "#C9CED6"),
        Create(Mallets, "Mallets (xylofoon, marimba, …)", "Mal", InstrumentGroup.Percussion, "#B9C0CB"),

        Create(DrumKit, "Drumstel", "Dr", InstrumentGroup.RhythmSection, "#AEB6C3"),
        Create(Piano, "Piano / toetsen", "Pno", InstrumentGroup.RhythmSection, "#B8C4E0"),
        Create(Guitar, "Gitaar", "Git", InstrumentGroup.RhythmSection, "#E6C8B0"),
        Create(BassGuitar, "Basgitaar", "Bg", InstrumentGroup.RhythmSection, "#D8B49A"),

        Create(Harp, "Harp", "Hp", InstrumentGroup.Other, "#A9CCE8"),
        Create(Vocals, "Zang", "Zang", InstrumentGroup.Other, "#F2C6DE"),
    ];

    private static readonly HashSet<string> Ids = All.Select(i => i.Id).ToHashSet();

    public static bool IsStandard(string id) => Ids.Contains(id);

    private static Instrument Create(string id, string name, string abbreviation, InstrumentGroup group, string color)
        => new() { Id = id, Name = name, Abbreviation = abbreviation, Group = group, Color = color };
}
