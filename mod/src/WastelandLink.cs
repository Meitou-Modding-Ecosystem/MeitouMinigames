// PZA's Cat Crawlers for Meitou. Licence: GPLv3 or later. Contributed for The Wasteland Remembers (TWR), another Meitou mod.
// The bar games' big moments, told to TWR when it is installed: a line in the squad's History (WastelandApi.Note) and town gossip
// (WastelandApi.Report). TWR is found by reflection on first use, so this mod never depends on it: without TWR every call does nothing.
// Called only from CrawlSystem's serial steps (TWR's API is for the game thread). What counts as big is BarMoments (pure, fuzzed).
using System.Numerics;
using System.Reflection;
using Meitou.Simulation;

namespace PZA.CatCrawlers;

/// <summary>Which outcomes are big enough to tell the world about (pure). Each is a new best for the squad's ledger, past a floor, so a
/// lucky evening gives a story or two, not a line per hand.</summary>
public static class BarMoments
{
    /// <summary>A pot taken at Cat Crawlers: at least this, and more than any taken before.</summary>
    public const long BigPot = 2000;
    /// <summary>A hot chain: at least this many licks in a row, and longer than any before.</summary>
    public const int LongChain = 5;
    /// <summary>Carried home from one Looter's Rights raid: at least this, and more than any raid before.</summary>
    public const long BigHaul = 1500;
    /// <summary>The arm-wrestling tier of Squin's champion.</summary>
    public const int Champion = WrestleTiers.Count;

    public static bool Pot(long pot, long biggestBefore) => pot >= BigPot && pot > biggestBefore;
    public static bool Chain(int chain, long bestBefore) => chain >= LongChain && chain > bestBefore;
    public static bool Haul(long carried, long bestBefore) => carried >= BigHaul && carried > bestBefore;
    public static bool ChampionBeaten(int tier, bool won, bool firstWinOfTier) => won && firstWinOfTier && tier == Champion;
}

/// <summary>TWR's WastelandApi, found by reflection (version 2 or later: Note and Report).</summary>
public static class WastelandLink
{
    public const string Source = "pza.catcrawlers";
    const string Assembly = "LivingWastelandMeitou", Type = "LivingWasteland.MeitouMod.WastelandApi";

    static int s_assemblies = -1;
    static MethodInfo? s_note, s_report;
    static bool s_off;

    /// <summary>Tells TWR, if it is installed: <paramref name="history"/> into the squad's History, <paramref name="gossip"/> as news in
    /// the town nearest <paramref name="at"/> (weight 0-100, as TWR reads it). False when TWR is not there or took neither.</summary>
    public static bool Tell(World world, Meitou.Simulation.Population.PopulationData? data, Vector3 at, string history, string gossip, int weight)
    {
        if (!Find()) return false;
        try
        {
            bool noted = s_note!.Invoke(null, [history]) is true;
            bool told = false;
            if (TownNear(data, at) is { } town)
                told = s_report!.Invoke(null, ["bar-game", town, "", gossip, Math.Clamp(weight, 0, 100), Source]) is true;
            Log.Line($"the Wasteland Remembers: {(noted ? "noted" : "not noted")}, {(told ? "told in town" : "not told")}: {history}");
            Counters.Add(noted || told ? "twr.told" : "twr.refused");
            return noted || told;
        }
        catch (Exception e)
        {
            s_off = true;
            Log.Line($"the Wasteland Remembers: its API failed ({e.GetBaseException().GetType().Name}: {e.GetBaseException().Message}); not told again this session");
            return false;
        }
    }

    /// <summary>The name of the town (as the game shows it, with its current holder) nearest <paramref name="at"/>, within 3000; null for none.</summary>
    public static string? TownNear(Meitou.Simulation.Population.PopulationData? data, Vector3 at)
    {
        if (data is null) return null;
        string? best = null;
        float d2 = 3000f * 3000f;
        foreach (var site in data.Sites)
        {
            float dx = site.Position.X - at.X, dz = site.Position.Z - at.Z;
            if (dx * dx + dz * dz < d2) { d2 = dx * dx + dz * dz; best = site.Town.Name; }
        }
        return string.IsNullOrWhiteSpace(best) ? null : best;
    }

    /// <summary>Looks TWR up when another assembly has loaded since the last look (mods load in any order).</summary>
    static bool Find()
    {
        if (s_note is not null) return !s_off;
        if (s_off) return false;
        var all = AppDomain.CurrentDomain.GetAssemblies();
        if (all.Length == s_assemblies) return false;
        s_assemblies = all.Length;
        var api = all.FirstOrDefault(a => a.GetName().Name == Assembly)?.GetType(Type, false);
        if (api is null) return false;
        int version = api.GetField("Version", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) is int v ? v : 0;
        var note = api.GetMethod("Note", BindingFlags.Public | BindingFlags.Static, null, [typeof(string)], null);
        var report = api.GetMethod("Report", BindingFlags.Public | BindingFlags.Static, null,
            [typeof(string), typeof(string), typeof(string), typeof(string), typeof(int), typeof(string)], null);
        if (version < 2 || note?.ReturnType != typeof(bool) || report?.ReturnType != typeof(bool))
        {
            s_off = true;
            Log.Line($"the Wasteland Remembers: found, but its API (version {version}) has no Note/Report we can call");
            return false;
        }
        (s_note, s_report) = (note, report);
        Log.Line($"the Wasteland Remembers: found (API version {version}); big wins at the tables go into its History and town gossip");
        return true;
    }
}
