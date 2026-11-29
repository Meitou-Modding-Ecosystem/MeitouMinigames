// PZA's Cat Crawlers for Meitou: fuzz target for the big moments told to The Wasteland Remembers (BarMoments). Licence: GPLv3 or later.
// Never shipped.
//   twr.moments  random evenings at the tables against a plain model of the ledger's bests: a moment is told only for a new best past its
//                floor (a pot of BarMoments.BigPot or more, a chain of LongChain or more, a haul of BigHaul or more), never twice for the
//                same best, and so never more often than the bests can rise; the champion only on the first win over the top tier
using PZA.CatCrawlers;
using PZA.MeitouUi.Fuzz;

static class MomentsFuzz
{
    public static PzaFuzz.TargetDef[] Targets =>
    [
        new("twr.moments", 6000, Evening, fz =>
        {
            foreach (var rule in new[] { "pot", "pot_small", "pot_not_best", "chain", "chain_short", "haul", "haul_small", "champion", "champion_again", "lower_tier" })
                fz.Expect(fz.Counted(rule) > 0, $"rule '{rule}' never fired (a rule that never fires is a failed test)");
        }),
    ];

    static void Evening(PzaFuzz fz)
    {
        long biggest = fz.Chance(0.3) ? fz.Int(0, 6000) : 0, bestChain = fz.Chance(0.3) ? fz.Int(0, 9) : 0, raidBest = fz.Chance(0.3) ? fz.Int(0, 4000) : 0;
        var beaten = new bool[WrestleTiers.Count];
        int steps = fz.Int(1, 40);
        for (int i = 0; i < steps; i++)
        {
            switch (fz.Below(4))
            {
                case 0:
                {
                    long pot = fz.Chance(0.5) ? fz.Int(100, 1999) : fz.Int((int)BarMoments.BigPot - 50, 6000);
                    bool told = BarMoments.Pot(pot, biggest);
                    fz.Expect(told == (pot >= BarMoments.BigPot && pot > biggest), $"pot {pot} after best {biggest}: told {told}");
                    fz.Count(told ? "pot" : pot < BarMoments.BigPot ? "pot_small" : "pot_not_best");
                    biggest = Math.Max(biggest, pot);
                    fz.Expect(!BarMoments.Pot(pot, biggest), "the same pot told twice");
                    break;
                }
                case 1:
                {
                    int chain = fz.Int(1, 12);
                    bool told = BarMoments.Chain(chain, bestChain);
                    fz.Expect(told == (chain >= BarMoments.LongChain && chain > bestChain), $"chain {chain} after best {bestChain}: told {told}");
                    if (told) fz.Count("chain"); else if (chain < BarMoments.LongChain) fz.Count("chain_short");
                    bestChain = Math.Max(bestChain, chain);
                    fz.Expect(!BarMoments.Chain(chain, bestChain), "the same chain told twice");
                    break;
                }
                case 2:
                {
                    long haul = fz.Chance(0.5) ? fz.Int(0, 1499) : fz.Int(1400, 5000);
                    bool told = BarMoments.Haul(haul, raidBest);
                    fz.Expect(told == (haul >= BarMoments.BigHaul && haul > raidBest), $"haul {haul} after best {raidBest}: told {told}");
                    if (told) fz.Count("haul"); else if (haul < BarMoments.BigHaul) fz.Count("haul_small");
                    raidBest = Math.Max(raidBest, haul);
                    break;
                }
                default:
                {
                    int tier = fz.Int(1, WrestleTiers.Count);
                    bool won = fz.Chance(0.6), first = won && !beaten[tier - 1];
                    bool told = BarMoments.ChampionBeaten(tier, won, first);
                    fz.Expect(told == (won && first && tier == WrestleTiers.Count), $"tier {tier} won {won} first {first}: told {told}");
                    if (told) fz.Count("champion");
                    else if (won && tier == WrestleTiers.Count) fz.Count("champion_again");
                    else if (won) fz.Count("lower_tier");
                    if (won) beaten[tier - 1] = true;
                    break;
                }
            }
        }
    }
}
