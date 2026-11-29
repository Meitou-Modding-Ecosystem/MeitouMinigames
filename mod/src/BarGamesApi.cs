// PZA's Cat Crawlers for Meitou. Licence: GPLv3 or later. Contributed for The Wasteland Remembers and any other mod that wants to know.
// The bar games' public surface, read-only. Read it by reflection so your mod never depends on this one:
//
//   var api = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "PZACatCrawlers.Meitou")
//       ?.GetType("PZA.CatCrawlers.BarGamesApi");
//   var ledger = api?.GetMethod("Ledger")?.Invoke(null, null) as IReadOnlyDictionary<string, long>;
//
// Everything is read from what CrawlSystem publishes each step (immutable, swapped whole), so any thread may call it. Before a game is
// loaded the reads are empty and AtTable is false. Version goes up when something is added; nothing is removed or changes meaning.
using Meitou.Simulation;

namespace PZA.CatCrawlers;

public static class BarGamesApi
{
    /// <summary>1: Ledger, Wrestling, AtTable.</summary>
    public const int Version = 1;

    /// <summary>The squad's ledger across all three tables, in cats and counts: Hands, Licks, Dryouts, Girls, BestChain, BiggestPot, Staked,
    /// Paid, Net (Paid - Staked, may be negative), Raids, RaidBusts, RaidBest. Empty when no game is loaded.</summary>
    public static IReadOnlyDictionary<string, long> Ledger()
    {
        var p = CrawlSystem.Pub;
        var l = new Ledger();
        if (p.World == 0 || !l.Load(p.Ledger)) return new Dictionary<string, long>();
        return new Dictionary<string, long>
        {
            ["Hands"] = l.Hands, ["Licks"] = l.Licks, ["Dryouts"] = l.Dryouts, ["Girls"] = l.Girls, ["BestChain"] = l.BestChain,
            ["BiggestPot"] = l.BiggestPot, ["Staked"] = l.Staked, ["Paid"] = l.Paid, ["Net"] = l.Net,
            ["Raids"] = l.Raids, ["RaidBusts"] = l.RaidBusts, ["RaidBest"] = l.RaidBest,
        };
    }

    /// <summary>The squad's arm-wrestling record at Squin: Won, Lost, RespectGiven, and Tier1 / Tier2 / Tier3 (1 once that tier has been
    /// beaten; Tier3 is the champion). Empty when no game is loaded.</summary>
    public static IReadOnlyDictionary<string, long> Wrestling()
    {
        var p = CrawlSystem.Pub;
        var w = new WrestleRecord();
        if (p.World == 0 || p.Wrestle is null || !w.Load(p.Wrestle)) return new Dictionary<string, long>();
        var d = new Dictionary<string, long> { ["Won"] = w.Won, ["Lost"] = w.Lost, ["RespectGiven"] = w.RespectGiven };
        for (int i = 0; i < w.FirstWin.Length; i++) d["Tier" + (i + 1)] = w.FirstWin[i] ? 1 : 0;
        return d;
    }

    /// <summary>Whether <paramref name="character"/> is at an open table now, as its dealer or its player (so another mod can leave them be:
    /// no barks or bar talk over a hand in play).</summary>
    public static bool AtTable(CharacterId character)
    {
        var p = CrawlSystem.Pub;
        return p.World != 0 && p.Open && !character.IsNone && (character == p.Dealer || character == p.Player);
    }
}
