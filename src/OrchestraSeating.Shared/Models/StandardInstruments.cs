namespace OrchestraSeating.Shared.Models;

/// <summary>
/// All instruments found in a symphony orchestra, concert band, fanfare band, brass band or
/// big band. The <c>Id</c>s are stored in arrangements, so do not change them lightly.
/// Names and abbreviations are English; the desktop app shows them in the chosen language
/// (keys <c>Instrument_{id}</c> and <c>Instrument_{id}_Abbreviation</c> in its translation files).
/// </summary>
public static class StandardInstruments
{
    /// <summary>Start of the id of every instrument a user adds.</summary>
    public const string CustomIdPrefix = "custom-";

    // Strings
    public const string Violin = "violin";
    public const string Viola = "viola";
    public const string Cello = "cello";
    public const string DoubleBass = "double-bass";

    // Woodwinds
    public const string Piccolo = "piccolo";
    public const string Flute = "flute";
    public const string Oboe = "oboe";
    public const string CorAnglais = "cor-anglais";
    public const string EbClarinet = "eb-clarinet";
    public const string Clarinet = "clarinet";
    public const string AltoClarinet = "alto-clarinet";
    public const string BassClarinet = "bass-clarinet";
    public const string Bassoon = "bassoon";
    public const string Contrabassoon = "contrabassoon";

    // Saxophones
    public const string SopranoSaxophone = "soprano-saxophone";
    public const string AltoSaxophone = "alto-saxophone";
    public const string TenorSaxophone = "tenor-saxophone";
    public const string BaritoneSaxophone = "baritone-saxophone";

    // Brass
    public const string SopranoCornet = "soprano-cornet";
    public const string Cornet = "cornet";
    public const string Trumpet = "trumpet";
    public const string Flugelhorn = "flugelhorn";
    public const string TenorHorn = "tenor-horn";
    public const string Horn = "horn";
    public const string Baritone = "baritone";
    public const string Euphonium = "euphonium";
    public const string Trombone = "trombone";
    public const string BassTrombone = "bass-trombone";
    public const string EbBass = "eb-bass";
    public const string BbBass = "bb-bass";
    public const string Tuba = "tuba";

    // Percussion
    public const string Timpani = "timpani";
    public const string Percussion = "percussion";
    public const string Mallets = "mallets";

    // Rhythm section
    public const string DrumKit = "drum-kit";
    public const string Piano = "piano";
    public const string Guitar = "guitar";
    public const string BassGuitar = "bass-guitar";

    // Other
    public const string Harp = "harp";
    public const string Vocals = "vocals";

    public static IReadOnlyList<Instrument> All { get; } =
    [
        Create(Violin, "Violin", "Vn", InstrumentGroup.Strings, "#F4A6A6"),
        Create(Viola, "Viola", "Va", InstrumentGroup.Strings, "#F3D9A4"),
        Create(Cello, "Cello", "Vc", InstrumentGroup.Strings, "#D9B8E8"),
        Create(DoubleBass, "Double bass", "Db", InstrumentGroup.Strings, "#C3B1E1"),

        Create(Piccolo, "Piccolo", "Picc", InstrumentGroup.Woodwinds, "#D4EDD4"),
        Create(Flute, "Flute", "Fl", InstrumentGroup.Woodwinds, "#BFE3C0"),
        Create(Oboe, "Oboe", "Ob", InstrumentGroup.Woodwinds, "#A8D8B0"),
        Create(CorAnglais, "Cor anglais", "CA", InstrumentGroup.Woodwinds, "#93CFA0"),
        Create(EbClarinet, "Eb clarinet", "Eb cl", InstrumentGroup.Woodwinds, "#B8E6DC"),
        Create(Clarinet, "Clarinet", "Cl", InstrumentGroup.Woodwinds, "#9FD3C7"),
        Create(AltoClarinet, "Alto clarinet", "A.cl", InstrumentGroup.Woodwinds, "#8CCBBE"),
        Create(BassClarinet, "Bass clarinet", "B.cl", InstrumentGroup.Woodwinds, "#7FC3B4"),
        Create(Bassoon, "Bassoon", "Bsn", InstrumentGroup.Woodwinds, "#B5D99C"),
        Create(Contrabassoon, "Contrabassoon", "Cbsn", InstrumentGroup.Woodwinds, "#A3CF86"),

        Create(SopranoSaxophone, "Soprano saxophone", "S.sax", InstrumentGroup.Saxophones, "#CFE0F7"),
        Create(AltoSaxophone, "Alto saxophone", "A.sax", InstrumentGroup.Saxophones, "#B7D0F2"),
        Create(TenorSaxophone, "Tenor saxophone", "T.sax", InstrumentGroup.Saxophones, "#A0C0EC"),
        Create(BaritoneSaxophone, "Baritone saxophone", "B.sax", InstrumentGroup.Saxophones, "#8DB2E6"),

        Create(SopranoCornet, "Soprano cornet (Eb)", "Sop", InstrumentGroup.Brass, "#FFF2B3"),
        Create(Cornet, "Cornet", "Cnt", InstrumentGroup.Brass, "#FFE38A"),
        Create(Trumpet, "Trumpet", "Tpt", InstrumentGroup.Brass, "#FFD166"),
        Create(Flugelhorn, "Flugelhorn", "Flg", InstrumentGroup.Brass, "#FFDC7A"),
        Create(TenorHorn, "Tenor horn (Eb)", "T.hn", InstrumentGroup.Brass, "#F9D8A8"),
        Create(Horn, "Horn", "Hn", InstrumentGroup.Brass, "#F7C98B"),
        Create(Baritone, "Baritone", "Bar", InstrumentGroup.Brass, "#F4B97A"),
        Create(Euphonium, "Euphonium", "Euph", InstrumentGroup.Brass, "#F0A868"),
        Create(Trombone, "Trombone", "Tbn", InstrumentGroup.Brass, "#FFC078"),
        Create(BassTrombone, "Bass trombone", "B.tbn", InstrumentGroup.Brass, "#F5AE63"),
        Create(EbBass, "Eb bass", "Eb b", InstrumentGroup.Brass, "#E8B48A"),
        Create(BbBass, "Bb bass", "Bb b", InstrumentGroup.Brass, "#DDA276"),
        Create(Tuba, "Tuba", "Tba", InstrumentGroup.Brass, "#F5B971"),

        Create(Timpani, "Timpani", "Timp", InstrumentGroup.Percussion, "#D5D9E0"),
        Create(Percussion, "Percussion", "Perc", InstrumentGroup.Percussion, "#C9CED6"),
        Create(Mallets, "Mallets (xylophone, marimba, …)", "Mal", InstrumentGroup.Percussion, "#B9C0CB"),

        Create(DrumKit, "Drum kit", "Dr", InstrumentGroup.RhythmSection, "#AEB6C3"),
        Create(Piano, "Piano / keyboards", "Pno", InstrumentGroup.RhythmSection, "#B8C4E0"),
        Create(Guitar, "Guitar", "Gtr", InstrumentGroup.RhythmSection, "#E6C8B0"),
        Create(BassGuitar, "Bass guitar", "B.gtr", InstrumentGroup.RhythmSection, "#D8B49A"),

        Create(Harp, "Harp", "Hp", InstrumentGroup.Other, "#A9CCE8"),
        Create(Vocals, "Vocals", "Voc", InstrumentGroup.Other, "#F2C6DE"),
    ];

    private static readonly HashSet<string> Ids = All.Select(i => i.Id).ToHashSet();

    public static bool IsStandard(string id) => Ids.Contains(id);

    private static Instrument Create(string id, string name, string abbreviation, InstrumentGroup group, string color)
        => new() { Id = id, Name = name, Abbreviation = abbreviation, Group = group, Color = color };
}
