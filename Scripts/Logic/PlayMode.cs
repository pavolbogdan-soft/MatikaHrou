namespace MatikaHrou.Logic;

/// <summary>Režim hry, ktorý si hráč vyberie pred kolom.</summary>
public enum PlayMode
{
    /// <summary>Testovanie: jeden pokus, bez nápovedy, správne odpovede až vo výsledkoch.</summary>
    Test,

    /// <summary>Skúšanie s učením: tri pokusy, nápoveda po stupňoch, správna odpoveď až na žiadosť.</summary>
    Practice,

    /// <summary>Učenie: neobmedzene pokusov, nápoveda vždy dostupná, postup krok za krokom.</summary>
    Learn,
}

/// <summary>Pravidlá jedného režimu: pokusy, nápoveda a kedy sa ukáže správna odpoveď a postup.</summary>
public sealed class PlayModeRules
{
    /// <summary>Poznámka pre rodičov, ktorá sa ukáže pri každom vysvetlení postupu.</summary>
    public const string ParentNote = "Ak ste sa v škole učili iný postup, povedz to rodičom a zapíšte ho do aplikácie.";

    private static readonly PlayModeRules TestRules = new(PlayMode.Test, maxAttempts: 1, hintsAllowed: false, hintOnIdle: false, answerOnRequest: false, explainEveryTask: false);
    private static readonly PlayModeRules PracticeRules = new(PlayMode.Practice, maxAttempts: 3, hintsAllowed: true, hintOnIdle: true, answerOnRequest: true, explainEveryTask: false);
    private static readonly PlayModeRules LearnRules = new(PlayMode.Learn, maxAttempts: null, hintsAllowed: true, hintOnIdle: true, answerOnRequest: false, explainEveryTask: true);

    private PlayModeRules(PlayMode mode, int? maxAttempts, bool hintsAllowed, bool hintOnIdle, bool answerOnRequest, bool explainEveryTask)
    {
        Mode = mode;
        MaxAttempts = maxAttempts;
        HintsAllowed = hintsAllowed;
        HintOnIdle = hintOnIdle;
        AnswerOnRequest = answerOnRequest;
        ExplainEveryTask = explainEveryTask;
    }

    public PlayMode Mode { get; }

    /// <summary>Počet nesprávnych odpovedí, po ktorom sa úloha končí alebo sa ponúkne správna odpoveď; null = bez obmedzenia.</summary>
    public int? MaxAttempts { get; }

    /// <summary>Či sa smie použiť nápoveda.</summary>
    public bool HintsAllowed { get; }

    /// <summary>Či sa po nečinnosti hra sama spýta „Chceš si pomôcť nápovedou?“.</summary>
    public bool HintOnIdle { get; }

    /// <summary>Či sa po vyčerpaní pokusov ponúkne „Chceš vidieť správnu odpoveď?“ (namiesto ukončenia úlohy).</summary>
    public bool AnswerOnRequest { get; }

    /// <summary>Či sa postup ukáže po každej úlohe (Učenie), nielen keď hráč potreboval pomoc.</summary>
    public bool ExplainEveryTask { get; }

    public static PlayModeRules For(PlayMode mode) => mode switch
    {
        PlayMode.Test => TestRules,
        PlayMode.Practice => PracticeRules,
        _ => LearnRules,
    };
}
