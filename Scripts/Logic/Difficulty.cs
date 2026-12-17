using System;
using System.Collections.Generic;

namespace MatikaHrou.Logic;

/// <summary>Päť úrovní obtiažnosti, od najľahšej po najťažšiu.</summary>
public enum Difficulty
{
    Easy,
    Medium,
    Hard,
    Expert,
    Sage,
}

/// <summary>Druhy geometrických úloh.</summary>
public enum GeometryKind
{
    ShapeName,
    CountCorners,
    CountSquares,
    MissingSquares,
    AngleType,
    RectanglePerimeter,
    TrianglePerimeter,
    PolylineLength,
    TriangleMissingAngle,
    RectangleArea,
    SquareSideFromPerimeter,
    CompositePerimeter,
    CompositeArea,
    Clock,
}

/// <summary>Ďalšie druhy číselných úloh, ktoré sa primiešavajú k počítaniu.</summary>
public enum ExtraKind
{
    /// <summary>Porovnávanie: doplň znamienko menší, väčší alebo rovná sa.</summary>
    Compare,

    /// <summary>Pokračuj v číselnom rade.</summary>
    Sequence,

    /// <summary>Zaokrúhľovanie na desiatky alebo stovky.</summary>
    Rounding,

    /// <summary>Stovky, desiatky a jednotky.</summary>
    PlaceValue,

    /// <summary>Dvojnásobok a polovica.</summary>
    DoubleHalf,

    /// <summary>Premena jednotiek (m, cm, kg, min...).</summary>
    UnitConversion,

    /// <summary>Peniaze: eurá a centy, nákup a výdavok.</summary>
    Money,

    /// <summary>Koľko minút uplynulo medzi dvoma časmi.</summary>
    Elapsed,
}

/// <summary>Čo všetko úroveň obtiažnosti nastavuje: rozsahy čísel, typy úloh a spôsob odpovede.</summary>
public sealed record DifficultyProfile
{
    public required Difficulty Level { get; init; }

    /// <summary>Názov v menu.</summary>
    public required string Name { get; init; }

    /// <summary>Krátky popis pre dieťa (alebo rodiča) v menu.</summary>
    public required string Description { get; init; }

    // ---- Sčítanie a odčítanie ----------------------------------------------

    /// <summary>Najväčšie číslo pri sčítaní a odčítaní.</summary>
    public required int MaxSum { get; init; }

    /// <summary>Najmenšie číslo v príklade, aby vyššie úrovne nedávali príliš ľahké úlohy (napr. 1 + 1).</summary>
    public int MinOperand { get; init; } = 1;

    /// <summary>Podiel príkladov s prechodom cez desiatku (napr. 8 + 5).</summary>
    public double CrossTenShare { get; init; }

    /// <summary>Podiel príkladov s chýbajúcim číslom (napr. 5 + ? = 12).</summary>
    public double MissingShare { get; init; }

    /// <summary>Podiel príkladov s viacerými krokmi (a + b − c).</summary>
    public double MultiStepShare { get; init; }

    /// <summary>Slovné úlohy, zátvorky a poradie operácií.</summary>
    public bool WordAndOrderTasks { get; init; }

    // ---- Násobenie a delenie -----------------------------------------------

    /// <summary>Najväčší činiteľ násobilky.</summary>
    public required int MaxFactor { get; init; }

    /// <summary>Najmenší činiteľ násobilky; 0 znamená, že sa zriedka objaví aj × 0.</summary>
    public int MinFactor { get; init; }

    /// <summary>Podiel delení so zvyškom.</summary>
    public double RemainderShare { get; init; }

    /// <summary>Násobenie a delenie dvojciferného čísla jednociferným.</summary>
    public bool TwoDigitTimesOneDigit { get; init; }

    /// <summary>Rovnice s neznámou, kombinácie a slovné úlohy na násobenie.</summary>
    public bool Equations { get; init; }

    // ---- Geometria a odpovede ----------------------------------------------

    public required IReadOnlyList<GeometryKind> GeometryKinds { get; init; }

    /// <summary>Ďalšie úlohy primiešané k sčítaniu a odčítaniu.</summary>
    public IReadOnlyList<ExtraKind> AddSubExtras { get; init; } = Array.Empty<ExtraKind>();

    /// <summary>Ďalšie úlohy primiešané k násobeniu a deleniu.</summary>
    public IReadOnlyList<ExtraKind> MulDivExtras { get; init; } = Array.Empty<ExtraKind>();

    /// <summary>Podiel ďalších úloh medzi príkladmi.</summary>
    public double ExtraShare { get; init; } = 0.3;

    /// <summary>Počet ponúkaných odpovedí.</summary>
    public required int AnswerCount { get; init; }

    /// <summary>Číselnú odpoveď dieťa píše na klávesnici namiesto výberu.</summary>
    public bool TypedAnswer { get; init; }

    public static readonly IReadOnlyList<DifficultyProfile> All = new[]
    {
        new DifficultyProfile
        {
            Level = Difficulty.Easy,
            Name = "Ľahké",
            Description = "Do 10, malá násobilka",
            MaxSum = 10,
            MissingShare = 0.15,
            MaxFactor = 5,
            GeometryKinds = new[] { GeometryKind.ShapeName, GeometryKind.CountCorners, GeometryKind.CountSquares, GeometryKind.Clock },
            AddSubExtras = new[] { ExtraKind.Compare, ExtraKind.Sequence, ExtraKind.Money },
            MulDivExtras = new[] { ExtraKind.DoubleHalf },
            AnswerCount = 3,
        },
        new DifficultyProfile
        {
            Level = Difficulty.Medium,
            Name = "Stredné",
            Description = "Do 20, celá násobilka",
            MaxSum = 20,
            MinOperand = 2,
            CrossTenShare = 0.6,
            MissingShare = 0.2,
            MaxFactor = 10,
            MinFactor = 2,
            GeometryKinds = new[] { GeometryKind.ShapeName, GeometryKind.CountCorners, GeometryKind.CountSquares, GeometryKind.MissingSquares, GeometryKind.AngleType, GeometryKind.Clock },
            AddSubExtras = new[] { ExtraKind.Compare, ExtraKind.Sequence, ExtraKind.PlaceValue, ExtraKind.Money },
            MulDivExtras = new[] { ExtraKind.DoubleHalf },
            AnswerCount = 4,
        },
        new DifficultyProfile
        {
            Level = Difficulty.Hard,
            Name = "Ťažké",
            Description = "Do 100, zvyšok, obvod",
            MaxSum = 100,
            MinOperand = 10,
            MissingShare = 0.4,
            MultiStepShare = 0.2,
            MaxFactor = 10,
            MinFactor = 3,
            RemainderShare = 0.4,
            GeometryKinds = new[] { GeometryKind.RectanglePerimeter, GeometryKind.TrianglePerimeter, GeometryKind.PolylineLength, GeometryKind.MissingSquares, GeometryKind.AngleType, GeometryKind.TriangleMissingAngle, GeometryKind.Clock },
            AddSubExtras = new[] { ExtraKind.Sequence, ExtraKind.Rounding, ExtraKind.PlaceValue, ExtraKind.Money },
            MulDivExtras = new[] { ExtraKind.DoubleHalf },
            AnswerCount = 4,
        },
        new DifficultyProfile
        {
            Level = Difficulty.Expert,
            Name = "Expert",
            Description = "Do 1000, obsah",
            MaxSum = 1000,
            MinOperand = 50,
            MissingShare = 0.2,
            MultiStepShare = 0.5,
            MaxFactor = 10,
            MinFactor = 4,
            RemainderShare = 0.2,
            TwoDigitTimesOneDigit = true,
            GeometryKinds = new[] { GeometryKind.RectanglePerimeter, GeometryKind.TrianglePerimeter, GeometryKind.RectangleArea, GeometryKind.SquareSideFromPerimeter, GeometryKind.TriangleMissingAngle },
            AddSubExtras = new[] { ExtraKind.Sequence, ExtraKind.Rounding, ExtraKind.PlaceValue, ExtraKind.Money, ExtraKind.Elapsed },
            MulDivExtras = new[] { ExtraKind.UnitConversion },
            AnswerCount = 5,
        },
        new DifficultyProfile
        {
            Level = Difficulty.Sage,
            Name = "Mudrc",
            Description = "Slovné úlohy, rovnice",
            MaxSum = 100,
            MinOperand = 10,
            WordAndOrderTasks = true,
            MaxFactor = 10,
            MinFactor = 2,
            Equations = true,
            GeometryKinds = new[] { GeometryKind.CompositePerimeter, GeometryKind.CompositeArea, GeometryKind.SquareSideFromPerimeter, GeometryKind.TriangleMissingAngle },
            AddSubExtras = new[] { ExtraKind.Sequence, ExtraKind.Money, ExtraKind.Elapsed },
            MulDivExtras = new[] { ExtraKind.UnitConversion },
            AnswerCount = 5,
            TypedAnswer = true,
        },
    };

    public static DifficultyProfile For(Difficulty level) =>
        (int)level >= 0 && (int)level < All.Count ? All[(int)level] : throw new ArgumentOutOfRangeException(nameof(level));
}
