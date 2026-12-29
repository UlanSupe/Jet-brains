using System.Linq;
using UnityEngine;
using NUnit.Framework;
using Updraft;

public class LogicTests
{
    [Test]
    public void DropsGoToALaneOnYourTeamAtMostOnceACharge()
    {
        var c = new Crowd();
        c.Join(1, "Ann", "tail");
        Assert.IsNull(c.TryDrop(99, 1, false, now: 0), "unknown phone");
        Assert.IsNull(c.TryDrop(1, 3, false, now: 0), "only lanes 0-2");
        Assert.IsNull(c.TryDrop(1, -1, false, now: 0));
        var d = c.TryDrop(1, 2, true, now: 5);
        Assert.AreEqual("tail", d.Team);
        Assert.AreEqual(2, d.Lane);
        Assert.IsTrue(d.Perfect);
        Assert.AreEqual("Ann", d.By);
        Assert.IsNull(c.TryDrop(1, 0, false, now: 5 + Tuning.DropMinInterval - 0.01f), "faster than a charge: a script");
        Assert.IsNotNull(c.TryDrop(1, 0, false, now: 5 + Tuning.DropMinInterval));
        Assert.AreEqual(2, c.Members[1].Drops);
        c.Join(1, "Ann", "storm");
        Assert.AreEqual("storm", c.TryDrop(1, 1, false, now: 99).Team, "switching sides switches what you drop");
    }

    [Test]
    public void LanesSplitTheSkyInThirdsAndPerfectPaysMore()
    {
        Assert.AreEqual(-Tuning.LaneWidth, Drops.LaneX(0), 1e-4);
        Assert.AreEqual(0, Drops.LaneX(1), 1e-4);
        Assert.AreEqual(Tuning.LaneWidth, Drops.LaneX(2), 1e-4);
        Assert.AreEqual(0, Drops.LaneOf(-Tuning.HalfWidth));
        Assert.AreEqual(1, Drops.LaneOf(0));
        Assert.AreEqual(2, Drops.LaneOf(Tuning.HalfWidth));
        var tail = new Drop { Team = "tail" };
        var storm = new Drop { Team = "storm" };
        Assert.Greater(Drops.Points(new Drop { Team = "tail", Perfect = true }), Drops.Points(tail));
        Assert.Greater(Drops.Points(new Drop { Team = "storm", Perfect = true }), Drops.Points(storm));
        Assert.AreEqual(6, Drops.Ahead(vy: -10), 1e-4, "a falling flyer still gets the drop in front of it");
        Assert.AreEqual(20, Drops.Ahead(vy: 40), 1e-4, "never off the top of the phone's view");
        Assert.AreEqual(10 * Tuning.DropLead, Drops.Ahead(vy: 10), 1e-4);
    }

    [Test]
    public void CreditGoesToTheThrower()
    {
        var c = new Crowd();
        c.Join(1, "Ann", "storm");
        var d = c.TryDrop(1, 1, false, now: 0);
        c.Credit(d, 10);
        Assert.AreEqual(10, c.Members[1].Points);
        c.Leave(1);
        c.Credit(d, 10);   // the thrower left mid-flight: nothing to credit, nothing breaks
        Assert.IsFalse(c.Members.ContainsKey(1));
    }

    [Test]
    public void SkySpiritsPlayOnlyTheEmptySideAndNeverOutrankPeople()
    {
        var c = new Crowd();
        CollectionAssert.AreEquivalent(new[] { "tail", "storm" }, c.EmptySides(), "a solo flyer: the sky plays both sides");
        c.Join(1, "Ann", "tail");
        CollectionAssert.AreEqual(new[] { "storm" }, c.EmptySides(), "Ann has Tailwind, the sky plays Storm");

        var spirits = new DemoCrowd { Sides = c.EmptySides() };
        spirits.Tick(5, Vector2.zero, Vector2.zero, c);
        Assert.IsTrue(c.Members.Keys.Where(Crowd.IsSpirit).All(id => c.Members[id].Team == "storm"), "no spirit joins Ann's side");
        Assert.AreEqual(1, c.People.Count(), "spirits are not people");
        Assert.AreEqual(1, c.Count("tail"));
        Assert.AreEqual(0, c.Count("storm"), "team counts are people only");

        c.Join(-9, "Sky Gale", "tail");                           // a spirit on Ann's side that out-scored her
        c.Credit(c.TryDrop(-9, 1, true, now: 0), 50);
        c.Credit(c.TryDrop(1, 1, false, now: 0), 8);
        Assert.AreEqual("Ann", c.Mvp("tail").Name, "a person is MVP over any spirit");
    }

    [Test]
    public void VerdictAndAwardsFavourTheWinningSide()
    {
        var c = new Crowd();
        c.Join(1, "Ann", "tail");
        c.Join(2, "Zed", "storm");
        var b = c.TryDrop(1, 1, false, now: 0);
        c.Credit(b, Drops.Points(b));
        c.TryDrop(2, 0, false, now: 0);
        var verdict = Crowd.Verdict(300, 300);
        Assert.AreEqual("tail", verdict);
        Assert.AreEqual("storm", Crowd.Verdict(299.99f, 300));
        c.Award(verdict);
        Assert.AreEqual(Drops.Points(b) + 10, c.Members[1].Points, "the drop that worked + 10 for the side that won");
        Assert.AreEqual(0, c.Members[2].Points, "dropped but lost, and nothing it threw landed");
        Assert.AreEqual("Ann", c.Mvp("tail").Name);
        Assert.IsNull(c.Mvp("storm"), "no points, no MVP");
        c.ResetRun();
        Assert.AreEqual(0, c.Members[1].Drops);
        Assert.IsNotNull(c.TryDrop(1, 1, false, now: 0), "a new flight forgets the last drop's time");
        Assert.AreEqual(Drops.Points(b) + 10, c.Members[1].Total, "day totals survive a new run");
    }

    [Test]
    public void LeaderboardRanksByScoreAndDropsOtherDays()
    {
        var b = new Leaderboard();
        b.entries.Add(new ScoreEntry { name = "OLD", score = 99999, day = "2000-01-01" });
        Assert.AreEqual(0, b.Submit(new ScoreEntry { name = "AAA", score = 500 }));
        Assert.AreEqual(0, b.Submit(new ScoreEntry { name = "BBB", score = 900 }));
        Assert.AreEqual(2, b.Submit(new ScoreEntry { name = "CCC", score = 100 }));
        CollectionAssert.AreEqual(new[] { "BBB", "AAA", "CCC" }, System.Linq.Enumerable.Select(b.Top(10), e => e.name));
    }

    [Test]
    public void TheNextNameToBeatIsTheLowestScoreStillAhead()
    {
        var b = new Leaderboard();
        b.entries.Add(new ScoreEntry { name = "OLD", score = 700, day = "2000-01-01" });
        Assert.IsNull(b.NextAbove(0), "yesterday's flyers are nobody to beat");
        foreach (var (n, s) in new[] { ("AAA", 500), ("BBB", 900), ("CCC", 100) }) b.Submit(new ScoreEntry { name = n, score = s });
        Assert.AreEqual("CCC", b.NextAbove(0).name);
        Assert.AreEqual("AAA", b.NextAbove(100).name, "level with CCC: CCC is passed");
        Assert.AreEqual("BBB", b.NextAbove(500).name);
        Assert.IsNull(b.NextAbove(900), "nobody left");
        Assert.AreEqual(3, b.CountToday);
    }

    [Test]
    public void ADuelLinkIsAFriendsClimbOnTheirSkyAndABrokenOneIsNothing()
    {
        var d = Duel.Parse("KAI.1840.20261229.1.60.0-600-1200");
        Assert.AreEqual("KAI", d.Ghost.name);
        Assert.AreEqual(1840, d.Ghost.score);
        Assert.AreEqual(20261229, d.Seed);
        Assert.AreEqual("STORM SEASON", d.Sky.Name);
        Assert.AreEqual(60, d.Ghost.At(30).y, 0.5, "600 m half way through the flight");
        Assert.AreEqual(120, d.Ghost.At(60).y, 0.5);
        foreach (var bad in new[] { null, "", "KAI", "KAIX.1840.20261229.1.60.0-600", "<b>.1840.20261229.1.60.0-600", "KAI.99999.20261229.1.60.0-600",
                     "KAI.1840.20261399.1.60.0-600", "KAI.1840.20261229.9.60.0-600", "KAI.1840.20261229.1.600.0-600", "KAI.1840.20261229.1.60.0",
                     "KAI.1840.20261229.1.60.0-99999", "KAI.1840.20261229.1.60.0-x" })
            Assert.IsNull(Duel.Parse(bad), bad);
    }

    [Test]
    public void ComboChainsWithinWindowAndBreaksOnHitOrTimeout()
    {
        var s = new RunStats();
        Assert.AreEqual(10, s.Ring(1f));
        Assert.AreEqual(20, s.Ring(3f), "second ring inside the window doubles");
        Assert.AreEqual(30, s.Ring(5f));
        s.Hit();
        Assert.AreEqual(0, s.Combo, "a hit breaks the chain");
        Assert.AreEqual(10, s.Ring(5.5f));
        s.Tick(5.5f + RunStats.ComboWindow + 0.1f);
        Assert.AreEqual(0, s.Combo, "waiting too long breaks the chain");
        for (var i = 0; i < 8; i++) s.Ring(20 + i);
        Assert.AreEqual(RunStats.MaxComboLevel, s.MaxCombo, "combo caps at the max level");
        Assert.AreEqual(15 * RunStats.MaxComboLevel, s.CloseCall(), "close calls scale with the live combo");
    }

    [Test]
    public void BadgesReflectTheFlight()
    {
        var clean = new RunStats();
        for (var i = 0; i < 8; i++) clean.Ring(i);
        clean.CloseCall(); clean.CloseCall(); clean.CloseCall();
        CollectionAssert.AreEquivalent(new[] { "UNTOUCHABLE", "COMBO KING", "THERMAL SURFER", "DAREDEVIL", "GHOSTBUSTER" },
            RunStats.Badges(clean, layer: 4, summit: false, beatGhost: true));

        var rough = new RunStats { CrowdDrops = 12 };
        rough.Hit(); rough.Hit(); rough.Hit();
        CollectionAssert.AreEquivalent(new[] { "CLOUD NINE", "STORM SURVIVOR", "CROWD FAVOURITE" },
            RunStats.Badges(rough, layer: 9, summit: true, beatGhost: false));
    }

    [Test]
    public void ProphetsAreTheOnesWhoCalledTheRightBracket()
    {
        var c = new Crowd();
        c.Join(1, "Ann", "tail");
        c.Join(2, "Bob", "storm");
        c.Join(3, "Cy", "tail");
        c.Predict(1, 1);                      // closed: ignored
        c.OpenPredictions();
        c.Predict(1, 1);
        c.Predict(2, 0);
        c.Predict(3, 9);                      // out of range: ignored
        c.ClosePredictions();
        c.Predict(2, 1);                      // too late: ignored
        var prophets = c.AwardPredictions(layer: 5);
        CollectionAssert.AreEqual(new[] { "Ann" }, System.Linq.Enumerable.Select(prophets, m => m.Name));
        Assert.AreEqual(20, c.Members[1].Points);
        Assert.IsTrue(c.Members[1].Prophet);
        Assert.AreEqual(3, Crowd.Bracket(9));
        c.ResetRun();
        Assert.IsFalse(c.Members[1].Prophet);
        Assert.AreEqual(0, c.Predictions.Count);
    }

    [Test]
    public void TodaysSkyRotatesAndGoldRingsPayDouble()
    {
        Assert.AreNotSame(Sky.ForDay(20261125), Sky.ForDay(20261126), "consecutive days differ");
        Assert.AreSame(Sky.ByName("STORM SEASON"), Sky.All[1]);
        Assert.IsNull(Sky.ByName("NOPE"));
        var s = new RunStats();
        Assert.AreEqual(20, s.Ring(1, gold: true));
    }

    [Test]
    public void GhostInterpolatesBetweenSamples()
    {
        var g = new GhostRun();
        g.xs.AddRange(new[] { 0f, 2f });
        g.ys.AddRange(new[] { 0f, 10f });
        Assert.AreEqual(5f, g.At(GhostRun.Step / 2).y, 1e-4);
        Assert.AreEqual(10f, g.At(99).y, 1e-4, "clamps past the end");
        Assert.AreEqual(1, Tuning.LayerOf(0));
        Assert.AreEqual(9, Tuning.LayerOf(Tuning.SummitY + 50));
    }

    [Test]
    public void GoldenFeatherPaysOnceAndGoldRingsPayDouble()
    {
        var s = new RunStats();
        Assert.AreEqual(RunStats.FeatherPoints, s.FoundFeather());
        Assert.AreEqual(0, s.FoundFeather(), "one feather per flight");
        Assert.AreEqual(20, s.Ring(1, gold: true));
        Assert.AreEqual(RunStats.FeatherPoints + 20, s.Style);
        CollectionAssert.Contains(RunStats.Badges(s, 1, false, false), "FEATHER FINDER");
        Assert.AreEqual("RAINBOW MODE", Secrets.For("RGB"));
        Assert.IsNull(Secrets.For("BOT"));
    }
}
