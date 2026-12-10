using NUnit.Framework;
using Updraft;

public class LogicTests
{
    [Test]
    public void CardPlaysCostEnergyStayOnYourTeamAndRespectTheTeamCap()
    {
        var c = new Crowd();
        c.Join(1, "Ann", "tail");
        c.Join(2, "Zed", "storm");
        Assert.AreEqual("team", c.CheckPlay(1, Cards.Squall, 0, out _), "a Storm card from a Tailwind phone");
        Assert.AreEqual("team", c.CheckPlay(99, Cards.Thermal, 0, out _), "unknown phone");
        Assert.IsNull(c.CheckPlay(1, Cards.Flare, 0, out var ann));   // starts with 5 energy, a flare costs 5
        c.Spend(ann, Cards.Flare);
        Assert.AreEqual("energy", c.CheckPlay(1, Cards.Thermal, 0, out _));
        c.Tick(2.5f);                                                   // 0.8 a second: 2 energy back
        Assert.IsNull(c.CheckPlay(1, Cards.Thermal, 0, out _));
        Assert.AreEqual("full", c.CheckPlay(2, Cards.Cloud, Tuning.TeamCap(1), out _), "a team holds at most its cap");
        c.Tick(100);
        Assert.AreEqual(Tuning.EnergyMax, c.Members[2].Energy, "energy tops out");
        Assert.AreEqual(1, ann.Plays);
        Assert.AreEqual(6, Tuning.TeamCap(30), "a huge team still holds 6 cards");
    }

    [Test]
    public void VotesAreOnePerPhoneAndStaleBallotsAreIgnored()
    {
        var c = new Crowd();
        for (var i = 1; i <= 3; i++) c.Join(i, "p" + i, "tail");
        var old = c.OpenVote();
        c.CloseVote(new System.Random(0));
        var vid = c.OpenVote();
        c.Vote(1, old, 1);      // ballot for a closed vote
        c.Vote(1, vid, 1);
        c.Vote(1, vid, 0);      // changed mind: last ballot counts
        c.Vote(2, vid, 1);
        c.Vote(3, vid, 1);
        c.Vote(42, vid, 0);     // not in the crowd
        Assert.AreEqual((1, 2), c.Tally());
        Assert.AreEqual(1, c.CloseVote(new System.Random(0)));
        Assert.IsFalse(c.VoteIsOpen);
    }

    [Test]
    public void VerdictAndAwardsFavourTheWinningSide()
    {
        var c = new Crowd();
        c.Join(1, "Ann", "tail");
        c.Join(2, "Zed", "storm");
        c.Spend(c.Members[1], Cards.Thermal);
        c.Credit(1, Cards.Points(Cards.Thermal));
        c.Spend(c.Members[2], Cards.Cloud);
        var verdict = Crowd.Verdict(Tuning.ParY);
        Assert.AreEqual("tail", verdict);
        Assert.AreEqual("storm", Crowd.Verdict(Tuning.ParY - 0.01f));
        c.Award(verdict);
        Assert.AreEqual(18, c.Members[1].Points);   // 8 for the thermal taken + 10 for the side that won
        Assert.AreEqual(0, c.Members[2].Points);
        Assert.AreEqual("Ann", c.Mvp("tail").Name);
        c.ResetRun();
        Assert.AreEqual(0, c.Members[1].Plays);
        Assert.AreEqual(Tuning.EnergyStart, c.Members[1].Energy);
        Assert.AreEqual(18, c.Members[1].Total, "day totals survive a new run");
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

        var rough = new RunStats { Reactions = 12 };
        rough.Hit(); rough.Hit(); rough.Hit();
        CollectionAssert.AreEquivalent(new[] { "CLOUD NINE", "STORM SURVIVOR", "CROWD FAVOURITE" },
            RunStats.Badges(rough, layer: 9, summit: true, beatGhost: false));
    }

    [Test]
    public void SpecialsNeedPointsAndFireOncePerFlight()
    {
        var c = new Crowd();
        c.Join(1, "Ann", "storm");
        c.Credit(1, Tuning.SpecialPoints - 1);
        Assert.IsFalse(c.TrySpecial(1, out _), "not earned yet");
        c.Credit(1, 1);
        Assert.IsTrue(c.TrySpecial(1, out var m));
        Assert.AreEqual("Ann", m.Name);
        Assert.IsFalse(c.TrySpecial(1, out _), "one per flight");
        c.ResetRun();
        c.Credit(1, Tuning.SpecialPoints);
        Assert.IsTrue(c.TrySpecial(1, out _), "earned again next flight");
        Assert.IsFalse(c.TrySpecial(99, out _), "unknown phone");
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
