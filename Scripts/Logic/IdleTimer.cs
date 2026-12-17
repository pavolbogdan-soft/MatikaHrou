namespace MatikaHrou.Logic;

/// <summary>
/// Časovač nečinnosti: po 7 s bez dotyku ponúkne nápovedu. Po odmietnutí sa spýta znova o 5 s.
/// Každý dotyk ho vynuluje. Kým je otázka otvorená, stojí.
/// </summary>
public sealed class IdleTimer
{
    /// <summary>Prvá ponuka nápovedy (sekundy).</summary>
    public const double FirstDelay = 7.0;

    /// <summary>Ďalšia ponuka po odmietnutí (sekundy).</summary>
    public const double RepeatDelay = 5.0;

    private double _elapsed;

    /// <summary>Aktuálne čakanie do ďalšej ponuky.</summary>
    public double Delay { get; private set; } = FirstDelay;

    /// <summary>Ponuka je zobrazená a časovač čaká na odpoveď.</summary>
    public bool Waiting { get; private set; }

    /// <summary>Vypnutý časovač (napr. v režime Testovanie) nikdy neponúkne nápovedu.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Posunie čas. Vráti true práve raz, keď treba ukázať otázku „Chceš si pomôcť nápovedou?“.</summary>
    public bool Tick(double seconds)
    {
        if (!Enabled || Waiting)
        {
            return false;
        }

        _elapsed += seconds;
        if (_elapsed < Delay)
        {
            return false;
        }

        Waiting = true;
        return true;
    }

    /// <summary>Hráč niečo stlačil: čakanie začína odznova.</summary>
    public void Activity() => _elapsed = 0;

    /// <summary>Hráč nápovedu odmietol: ďalšia ponuka príde skôr.</summary>
    public void Declined() => Resume(RepeatDelay);

    /// <summary>Hráč nápovedu prijal: ďalšia ponuka opäť po plnom čase.</summary>
    public void Accepted() => Resume(FirstDelay);

    /// <summary>Nová úloha: všetko od začiatku.</summary>
    public void Restart() => Resume(FirstDelay);

    private void Resume(double delay)
    {
        _elapsed = 0;
        Delay = delay;
        Waiting = false;
    }
}
