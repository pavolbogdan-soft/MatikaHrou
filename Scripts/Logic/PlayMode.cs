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
