using BowlPoolManager.Core.Domain;

namespace BowlPoolManager.Core.Helpers
{
    /// <summary>
    /// The football playoff games of a pool, grouped by round for the printed form and laid out as a bracket: each
    /// round lists its games in the order that puts every game beside the game it feeds. The championship is first;
    /// each earlier round follows the later round's order, taking a game's feeders earliest kickoff first
    /// (<see cref="BracketSlots.FeedersOf"/>, the same order that fills the home slot). Games with no link into the
    /// later round (data not linked yet) go last in <see cref="GameOrder"/> order.
    /// </summary>
    public sealed class PlayoffColumns
    {
        public List<BowlGame> FirstRound { get; init; } = new();
        public List<BowlGame> Quarterfinals { get; init; } = new();
        public List<BowlGame> SemiFinals { get; init; } = new();
        public List<BowlGame> Championship { get; init; } = new();

        public static PlayoffColumns Build(IEnumerable<BowlGame> games)
        {
            var playoff = GameOrder.ForEntry(games.Where(g => g.IsPlayoff)).ToList();
            List<BowlGame> Round(TournamentRound round) => playoff.Where(g => g.Round == round).ToList();

            var championship = Round(TournamentRound.Championship);
            var semis = FollowingFeeders(Round(TournamentRound.SemiFinal), championship, playoff);
            var quarters = FollowingFeeders(Round(TournamentRound.QuarterFinal), semis, playoff);
            var firstRound = FollowingFeeders(Round(TournamentRound.Round1), quarters, playoff);
            return new PlayoffColumns { FirstRound = firstRound, Quarterfinals = quarters, SemiFinals = semis, Championship = championship };
        }

        // The round's games in the order of the games they feed; unlinked games keep kickoff order at the end.
        private static List<BowlGame> FollowingFeeders(List<BowlGame> round, List<BowlGame> nextRound, List<BowlGame> all)
        {
            var ordered = new List<BowlGame>();
            foreach (var next in nextRound)
                foreach (var feeder in BracketSlots.FeedersOf(next, all))
                    if (round.Any(g => g.Id == feeder.Id) && ordered.All(g => g.Id != feeder.Id)) ordered.Add(feeder);
            ordered.AddRange(round.Where(g => ordered.All(o => o.Id != g.Id)));
            return ordered;
        }
    }
}
