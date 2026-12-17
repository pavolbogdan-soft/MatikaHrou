using System;
using System.Linq;

namespace MatikaHrou.Logic;

/// <summary>Úlohy s peniazmi (eurá a centy) a s časom (koľko minút uplynulo).</summary>
public sealed partial class ArithmeticGenerator
{
    /// <summary>Veci na kúpu v 4. páde (Kúpiš loptu za 7 €).</summary>
    private static readonly string[] Goods = { "loptu", "knihu", "autíčko", "bábiku", "pastelky", "skladačku", "šarkana" };

    /// <summary>Drobnosti po kusoch: tvar pre 2 až 4 a pre 5 a viac kusov.</summary>
    private static readonly (string Few, string Many)[] SmallGoods =
    {
        ("zošity", "zošitov"), ("perá", "pier"), ("gumy", "gúm"), ("lízanky", "lízaniek"), ("rožky", "rožkov"),
    };

    // ---- Peniaze ---------------------------------------------------------------

    public MathTask Money() => Profile.Level switch
    {
        Difficulty.Easy => CoinsSum(),
        Difficulty.Medium => EuroChange(),
        Difficulty.Hard => _rng.Next(2) == 0 ? EurosToCents() : CentChange(),
        Difficulty.Expert => _rng.Next(2) == 0 ? EurosToCents() : ManyItems(),
        _ => ShoppingWithChange(),
    };

    /// <summary>Ľahké: súčet mincí 1 € a 2 €.</summary>
    private MathTask CoinsSum()
    {
        int count = _rng.Next(2, 5);
        int[] coins;
        do
        {
            coins = Enumerable.Range(0, count).Select(_ => _rng.Next(1, 3)).OrderByDescending(c => c).ToArray();
        }
        while (coins.Sum() > 10);

        int total = coins.Sum();
        string list = string.Join(", ", coins.Take(count - 1).Select(c => $"{c} €")) + $" a {coins[^1]} €";
        var preferred = new[] { total + 1, total - 1, count, total + 2 };
        var (answers, index) = Choices.Numeric(_rng, total, preferred, 1, 12, Count, " €");
        return new MathTask(TaskCategory.AddSub, $"V peňaženke máš mince {list}.", "Koľko eur máš spolu?", answers, index, string.Join(" + ", coins) + $" = {total} €");
    }

    /// <summary>Stredné: koľko eur zostane po nákupe.</summary>
    private MathTask EuroChange()
    {
        int have = _rng.Next(5, 21);
        int price = _rng.Next(2, have);
        int rest = have - price;
        string good = Goods[_rng.Next(Goods.Length)];
        var preferred = new[] { have + price, rest + 1, rest - 1, price, rest + 10 };
        var (answers, index) = Choices.Numeric(_rng, rest, preferred, 0, 40, Count, " €");
        return new MathTask(TaskCategory.AddSub, $"Máš {have} €. Kúpiš {good} za {price} €.", "Koľko eur ti zostane?", answers, index, $"{have} {Minus} {price} = {rest} €");
    }

    /// <summary>Ťažké a Expert: premena eur a centov na centy.</summary>
    private MathTask EurosToCents()
    {
        int euros = _rng.Next(1, Profile.Level >= Difficulty.Expert ? 10 : 4);
        int cents = _rng.Next(1, 20) * 5;
        int total = euros * 100 + cents;
        var preferred = new[] { euros * 10 + cents, euros + cents, total + 10, total - 10, total + 100, euros * 1000 + cents };
        var (answers, index) = Choices.Numeric(_rng, total, preferred, 1, 10000, Count, " c");
        return new MathTask(TaskCategory.AddSub, "1 € = 100 centov (c). Koľko centov to je?", $"{euros} € {cents} c = ? c", answers, index, $"{euros} € = {euros * 100} c, potom {euros * 100} + {cents} = {total} c");
    }

    /// <summary>Ťažké: výdavok z 1 eura v centoch.</summary>
    private MathTask CentChange()
    {
        int price = _rng.Next(1, 20) * 5;
        int change = 100 - price;
        var preferred = new[] { price, change + 10, change - 10, change + 5, change - 5, 100 + price };
        var (answers, index) = Choices.Numeric(_rng, change, preferred, 1, 200, Count, " c");
        return new MathTask(TaskCategory.AddSub, $"Lízanka stojí {price} c. Zaplatíš 1 € (100 c).", "Koľko centov ti vrátia?", answers, index, $"100 {Minus} {price} = {change} c");
    }

    /// <summary>Expert: viac kusov za rovnakú cenu.</summary>
    private MathTask ManyItems()
    {
        int count = _rng.Next(2, 7);
        int price = _rng.Next(3, 20) * 5;
        int total = count * price;
        var (few, many) = SmallGoods[_rng.Next(SmallGoods.Length)];
        string goods = Plural(count, few, many);
        var preferred = new[] { count + price, total + price, total - price, total + 10, total - 10, price * (count + 1) };
        var (answers, index) = Choices.Numeric(_rng, total, preferred, 1, 2000, Count, " c");
        return new MathTask(TaskCategory.AddSub, $"Kúpiš {count} {goods}, jeden kus stojí {price} c.", "Koľko centov zaplatíš?", answers, index, $"{count} {Times} {price} = {total} c");
    }

    /// <summary>Mudrc: dve veci, platba a výdavok.</summary>
    private MathTask ShoppingWithChange()
    {
        int first, second, total;
        do
        {
            first = _rng.Next(3, 20) * 5;
            second = _rng.Next(100, 180) / 5 * 5;
            total = first + second;
        }
        while (total >= 200);

        int change = 200 - total;
        string secondText = $"{second / 100} € {second % 100} c";
        var preferred = new[] { total, change + 10, change - 10, 200 - first, 200 - second, change + 5 };
        var (answers, index) = Choices.Numeric(_rng, change, preferred, 1, 400, Count, " c");
        string explanation = $"{secondText} = {second} c, spolu {first} + {second} = {total} c, výdavok 200 {Minus} {total} = {change} c";
        return new MathTask(TaskCategory.AddSub, $"Kúpiš rožok za {first} c a mlieko za {secondText}. Platíš 2 €.", "Koľko centov ti vrátia?", answers, index, explanation);
    }

    // ---- Čas -------------------------------------------------------------------

    private static readonly string[] Activities = { "Film", "Tréning", "Výlet", "Koncert", "Futbalový zápas", "Turnaj" };

    /// <summary>Koľko minút trvala činnosť (napr. od 16:40 do 18:15).</summary>
    public MathTask Elapsed()
    {
        int start = _rng.Next(8, 18) * 60 + _rng.Next(1, 12) * 5;
        int length = _rng.Next(4, 37) * 5;
        int end = start + length;

        string Time(int minutes) => $"{minutes / 60}:{minutes % 60:00}";

        // Postup: do najbližšej celej hodiny, celé hodiny, zvyšok.
        int toFull = 60 - start % 60;
        string explanation;
        if (length <= toFull)
        {
            explanation = $"Od {Time(start)} do {Time(end)} je {length} min";
        }
        else
        {
            int full = start + toFull;
            int hours = (end - full) / 60;
            int restMinutes = (end - full) % 60;
            var parts = new System.Collections.Generic.List<string> { $"do {Time(full)} je {toFull} min" };
            if (hours > 0)
            {
                parts.Add($"potom {hours} h = {hours * 60} min");
            }

            if (restMinutes > 0)
            {
                parts.Add($"a ešte {restMinutes} min");
            }

            explanation = $"Od {Time(start)} " + string.Join(", ", parts) + $": spolu {length} min";
        }

        var preferred = new[] { length + 10, length - 10, length + 60, length - 60, length + 5, end % 60 - start % 60 + (end / 60 - start / 60) * 100 };
        var (answers, index) = Choices.Numeric(_rng, length, preferred.Where(v => v > 0), 1, 400, Count, " min");
        string activity = Activities[_rng.Next(Activities.Length)];
        return new MathTask(TaskCategory.AddSub, $"{activity} začal o {Time(start)} a skončil o {Time(end)}.", "Koľko minút trval?", answers, index, explanation);
    }
}
