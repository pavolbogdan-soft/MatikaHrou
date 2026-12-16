namespace MatikaHrou.Logic;

/// <summary>Nastavenia obtiažnosti. Dajú sa meniť v hlavnom menu.</summary>
public sealed class GameSettings
{
    /// <summary>Najväčšie číslo pri sčítaní a odčítaní (výsledok aj čísla v príklade).</summary>
    public int MaxSum { get; set; } = 100;

    /// <summary>Najväčší činiteľ pri násobení a delení (napr. 4 znamená 0, 1, 2, 3, 4).</summary>
    public int MaxFactor { get; set; } = 4;

    /// <summary>Počet úloh v jednom kole.</summary>
    public int TasksPerRound { get; set; } = 10;

    /// <summary>Počet ponúkaných odpovedí.</summary>
    public int AnswerCount { get; set; } = 4;

    public static readonly int[] MaxSumOptions = { 10, 20, 50, 100 };
    public const int MinFactor = 2;
    public const int MaxFactorLimit = 10;
}
