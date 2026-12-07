using FluentAssertions;
using BowlPoolManager.Core.Domain;
using BowlPoolManager.Core.Helpers;

namespace BowlPoolManager.Tests.Core
{
    // The printed form is a bracket (owner, 2026-12-06): each round lists its games beside the game they feed, so a blank
    // slot needs no "winner of" text and leaves room to write.
    public class PlayoffColumnsTests
    {
        private static BowlGame G(string id, TournamentRound round, string? next, int mins) =>
            new BowlGame { Id = id, BowlName = id, IsPlayoff = true, Round = round, NextGameId = next,
                           StartTime = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc).AddMinutes(mins) };

        [Fact]
        public void Build_ShouldPlaceEachGameBesideTheGameItFeeds_WhenTreeOrderDiffersFromKickoff()
        {
            var ch = G("ch", TournamentRound.Championship, null, 500);
            var sfA = G("sfA", TournamentRound.SemiFinal, "ch", 300);
            var sfB = G("sfB", TournamentRound.SemiFinal, "ch", 400);
            var qf1 = G("qf1", TournamentRound.QuarterFinal, "sfB", 100);   // feeds the later semifinal but kicks off first
            var qf2 = G("qf2", TournamentRound.QuarterFinal, "sfA", 200);
            var r1a = G("r1a", TournamentRound.Round1, "qf2", 10);
            var r1b = G("r1b", TournamentRound.Round1, "qf1", 20);

            var cols = PlayoffColumns.Build(new[] { r1b, ch, qf2, sfB, r1a, qf1, sfA });

            cols.Championship.Select(g => g.Id).Should().Equal("ch");
            cols.SemiFinals.Select(g => g.Id).Should().Equal("sfA", "sfB");
            cols.Quarterfinals.Select(g => g.Id).Should().Equal("qf2", "qf1");
            cols.FirstRound.Select(g => g.Id).Should().Equal("r1a", "r1b");
        }

        [Fact]
        public void Build_ShouldPutTheEarlierFeederFirst_WhenTwoGamesFeedOneGame()
        {
            var games = new[]
            {
                G("ch", TournamentRound.Championship, null, 500), G("sf", TournamentRound.SemiFinal, "ch", 300),
                G("qf2", TournamentRound.QuarterFinal, "sf", 200), G("qf1", TournamentRound.QuarterFinal, "sf", 100),
                G("r1b", TournamentRound.Round1, "qf2", 20), G("r1a", TournamentRound.Round1, "qf1", 10),
            };

            var cols = PlayoffColumns.Build(games);

            cols.Quarterfinals.Select(g => g.Id).Should().Equal("qf1", "qf2");
            cols.FirstRound.Select(g => g.Id).Should().Equal("r1a", "r1b");
        }

        [Fact]
        public void Build_ShouldKeepKickoffOrderAtTheEnd_WhenGamesAreNotLinked()
        {
            var ch = G("ch", TournamentRound.Championship, null, 500);
            var sf = G("sf", TournamentRound.SemiFinal, "ch", 300);
            var linked = G("linked", TournamentRound.QuarterFinal, "sf", 200);
            var loose2 = G("loose2", TournamentRound.QuarterFinal, null, 120);
            var loose1 = G("loose1", TournamentRound.QuarterFinal, null, 110);

            var cols = PlayoffColumns.Build(new[] { loose2, ch, linked, sf, loose1 });

            cols.Quarterfinals.Select(g => g.Id).Should().Equal("linked", "loose1", "loose2");
        }

        [Fact]
        public void Build_ShouldBreakTiesById_WhenKickoffsAreEqual()
        {
            var b = G("b", TournamentRound.Round1, null, 0);
            var a = G("a", TournamentRound.Round1, null, 0);

            PlayoffColumns.Build(new[] { b, a }).FirstRound.Select(g => g.Id).Should().Equal("a", "b");
        }

        [Fact]
        public void Build_ShouldIgnoreStandardBowls()
        {
            var std = new BowlGame { Id = "std", IsPlayoff = false };

            var cols = PlayoffColumns.Build(new[] { std });

            cols.FirstRound.Should().BeEmpty();
            cols.Championship.Should().BeEmpty();
        }
    }
}
