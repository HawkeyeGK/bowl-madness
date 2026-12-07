using FluentAssertions;
using BowlPoolManager.Core.Domain;
using BowlPoolManager.Core.Helpers;

namespace BowlPoolManager.Tests.Core
{
    // Issues 125 (tiebreaker line names the pool's game) and 126 (header year comes from the season, not the clock).
    public class PrintFormTextTests
    {
        private static BowlGame Game(string id, string bowl, string home, string away) =>
            new BowlGame { Id = id, BowlName = bowl, TeamHome = home, TeamAway = away };

        [Fact]
        public void TieBreakerLine_ShouldNameThePoolsGame_WhenPoolHasATiebreakerGame()
        {
            var pool = new BowlPool { TieBreakerGameId = "g2" };
            var games = new[] { Game("g1", "Rose Bowl", "Ohio State", "Oregon"), Game("g2", "Citrus Bowl", "Iowa", "Tennessee") };

            PrintFormText.TieBreakerLine(pool, games)
                .Should().Be("Tiebreaker: Total points in the Citrus Bowl (Iowa vs Tennessee)");
        }

        [Fact]
        public void TieBreakerLine_ShouldLeaveOutTheTeams_WhenTheTiebreakerGameHasNoTeamsYet()
        {
            var pool = new BowlPool { TieBreakerGameId = "ch" };
            var games = new[] { Game("ch", "National Championship", "Winner of Orange Bowl", "TBD") };

            PrintFormText.TieBreakerLine(pool, games).Should().Be("Tiebreaker: Total points in the National Championship");
        }

        [Fact]
        public void TieBreakerLine_ShouldFollowThePool_WhenPoolChanges()
        {
            var games = new[] { Game("g1", "Rose Bowl", "Ohio State", "Oregon"), Game("g2", "Citrus Bowl", "Iowa", "Tennessee") };

            PrintFormText.TieBreakerLine(new BowlPool { TieBreakerGameId = "g1" }, games).Should().Contain("Rose Bowl");
            PrintFormText.TieBreakerLine(new BowlPool { TieBreakerGameId = "g2" }, games).Should().Contain("Citrus Bowl");
        }

        [Fact]
        public void TieBreakerLine_ShouldBeNull_WhenPoolHasNoTiebreakerGame()
        {
            var games = new[] { Game("g1", "Rose Bowl", "Ohio State", "Oregon") };

            PrintFormText.TieBreakerLine(new BowlPool { TieBreakerGameId = "" }, games).Should().BeNull();
        }

        [Fact]
        public void TieBreakerLine_ShouldBeNull_WhenTiebreakerGameIsNotAmongTheGames()
        {
            var games = new[] { Game("g1", "Rose Bowl", "Ohio State", "Oregon") };

            PrintFormText.TieBreakerLine(new BowlPool { TieBreakerGameId = "gone" }, games).Should().BeNull();
            PrintFormText.TieBreakerLine(null, games).Should().BeNull();
        }

        [Fact]
        public void Title_ShouldUseTheSeasonYear_WhenSeasonIsKnown()
        {
            var season = new Season { Id = "guid", SeasonId = "2026" };

            PrintFormText.Title("BOWL MADNESS", new BowlPool { Season = 1999 }, season).Should().Be("BOWL MADNESS 2026");
        }

        [Fact]
        public void Title_ShouldUseThePoolsYear_WhenSeasonIsMissing()
        {
            PrintFormText.Title("BOWL MADNESS", new BowlPool { Season = 2026 }, null).Should().Be("BOWL MADNESS 2026");
        }

        // The form must not read the clock: printed in January 2027 it still says the season's year.
        [Fact]
        public void Title_ShouldLeaveTheYearOut_WhenNeitherSeasonNorPoolHasOne()
        {
            PrintFormText.Title("BOWL MADNESS", new BowlPool { Season = 0 }, new Season { SeasonId = "not a year" })
                .Should().Be("BOWL MADNESS");
        }

        private static BowlGame Pts(bool playoff, TournamentRound round, int points) =>
            new BowlGame { Id = Guid.NewGuid().ToString(), IsPlayoff = playoff, Round = round, PointValue = points };

        [Fact]
        public void PointsFor_ShouldReadThePoolsGames_WhenRoundIsPresent()
        {
            var games = new[] { Pts(false, TournamentRound.Standard, 1), Pts(true, TournamentRound.QuarterFinal, 4) };

            PrintFormText.PointsFor(games, TournamentRound.Standard).Should().Be(1);
            PrintFormText.PointsFor(games, TournamentRound.QuarterFinal).Should().Be(4);
            PrintFormText.PointsFor(games, TournamentRound.SemiFinal).Should().BeNull();
        }

        [Fact]
        public void PointsLine_ShouldListEachRoundInPlayOrder_WhenAllRoundsArePresent()
        {
            var games = new[]
            {
                Pts(true, TournamentRound.Championship, 10), Pts(false, TournamentRound.Standard, 1), Pts(true, TournamentRound.SemiFinal, 5),
                Pts(true, TournamentRound.Round1, 3), Pts(true, TournamentRound.QuarterFinal, 4),
            };

            PrintFormText.PointsLine(games).Should().Be("Bowls 1 pt · First round 3 · Quarters 4 · Semis 5 · Final 10");
        }

        [Fact]
        public void PointsLine_ShouldLeaveOutMissingRounds_WhenPoolHasNoPlayoff()
        {
            PrintFormText.PointsLine(new[] { Pts(false, TournamentRound.Standard, 2) }).Should().Be("Bowls 2 pts");
        }
    }
}
