using System;

namespace MatikaHrou.Logic;

/// <summary>
/// Časovač nečinnosti: po <see cref="Interval"/> sekundách bez dotyku ponúkne nápovedu.
/// Po odmietnutí sa spýta znova po rovnakom čase. Každý dotyk ho vynuluje. Kým je otázka otvorená, stojí.
/// </summary>
public sealed class IdleTimer
{
    /// <summary>Predvolený čas do ponuky nápovedy (sekundy).</summary>
    public const int DefaultSeconds = 15;

    /// <summary>Najkratší povolený čas (sekundy).</summary>
    public const int MinSeconds = 3;

    /// <summary>Najdlhší povolený čas (sekundy).</summary>
    public const int MaxSeconds = 60;

    private double _elapsed;
    private int _interval = DefaultSeconds;

    /// <summary>Čas do ponuky nápovedy v sekundách, vždy v rozsahu 3 až 60.</summary>
    public int Interval
    {
        get => _interval;
        set => _interval = Clamp(value);
    }

    /// <summary>Aktuálne čakanie do ďalšej ponuky.</summary>
    public double Delay => _interval;

    /// <summary>Ponuka je zobrazená a časovač čaká na odpoveď.</summary>
    public bool Waiting { get; private set; }

    /// <summary>Vypnutý časovač (režim Testovanie alebo vypnuté v nastaveniach) nikdy neponúkne nápovedu.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Oreže počet sekúnd do povoleného rozsahu 3 až 60.</summary>
    public static int Clamp(int seconds) => Math.Clamp(seconds, MinSeconds, MaxSeconds);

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

    /// <summary>Hráč nápovedu odmietol: ďalšia ponuka po rovnakom čase.</summary>
    public void Declined() => Resume();

    /// <summary>Hráč nápovedu prijal: ďalšia ponuka opäť po plnom čase.</summary>
    public void Accepted() => Resume();

    /// <summary>Nová úloha: všetko od začiatku.</summary>
    public void Restart() => Resume();

    private void Resume()
    {
        _elapsed = 0;
        Waiting = false;
    }
}
