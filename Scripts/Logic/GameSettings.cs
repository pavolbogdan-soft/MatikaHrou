namespace MatikaHrou.Logic;

/// <summary>Nastavenia hry. Menia sa v hlavnom menu.</summary>
public sealed class GameSettings
{
    /// <summary>Zvolená úroveň obtiažnosti.</summary>
    public Difficulty Difficulty { get; set; } = Difficulty.Medium;

    /// <summary>Rozsahy a typy úloh pre zvolenú úroveň.</summary>
    public DifficultyProfile Profile => DifficultyProfile.For(Difficulty);

    /// <summary>Typ úloh (sčítanie, násobenie, geometria, mix).</summary>
    public GameMode TaskType { get; set; } = GameMode.AddSub;

    /// <summary>Režim hry: Testovanie, Skúšanie s učením alebo Učenie.</summary>
    public PlayMode PlayMode { get; set; } = PlayMode.Practice;

    /// <summary>Precvičovanie zátvoriek: k počítaniu sa primiešajú úlohy so zátvorkami aj na ľahších úrovniach.</summary>
    public bool Parentheses { get; set; }

    /// <summary>Ponúkať nápovedu otázkou po chvíli nečinnosti.</summary>
    public bool HintPromptEnabled { get; set; } = true;

    private int _hintPromptSeconds = IdleTimer.DefaultSeconds;

    /// <summary>Po koľkých sekundách nečinnosti sa hra spýta na nápovedu (3 až 60).</summary>
    public int HintPromptSeconds
    {
        get => _hintPromptSeconds;
        set => _hintPromptSeconds = IdleTimer.Clamp(value);
    }

    /// <summary>Počet úloh v jednom kole.</summary>
    public int TasksPerRound { get; set; } = 10;

    /// <summary>Počet ponúkaných odpovedí (podľa úrovne).</summary>
    public int AnswerCount => Profile.AnswerCount;

    /// <summary>Najväčší počet odpovedí zo všetkých úrovní (toľko tlačidiel pripraví hra).</summary>
    public const int MaxAnswerCount = 5;

    public static readonly int[] RoundSizes = { 5, 10, 15, 20 };
}
