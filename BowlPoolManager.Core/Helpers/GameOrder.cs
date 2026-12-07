using BowlPoolManager.Core.Domain;

namespace BowlPoolManager.Core.Helpers
{
    /// <summary>
    /// The one order for a football pool's games on My Picks and Entry Details (<see cref="ForPaperForm"/> is the printed form's order): regular bowls first, then playoff games, each group by kickoff
    /// (id breaks ties so the order never depends on the order the games arrive in).
    /// </summary>
    public static class GameOrder
    {
        public static List<BowlGame> ForEntry(IEnumerable<BowlGame> games) =>
            games.OrderBy(g => g.IsPlayoff)
                 .ThenBy(g => g.StartTime)
                 .ThenBy(g => g.Id, StringComparer.Ordinal)
                 .ToList();

        /// <summary>
        /// The order of the printed blank form, which fast paper entry follows (owner, 2026-12-06): regular bowls by
        /// kickoff, then the playoff bracket read left to right and top to bottom (<see cref="PlayoffColumns"/>).
        /// Playoff games outside the four rounds go last, by kickoff.
        /// </summary>
        public static List<BowlGame> ForPaperForm(IEnumerable<BowlGame> games)
        {
            var ordered = ForEntry(games);
            var columns = PlayoffColumns.Build(ordered);
            var bracket = columns.FirstRound.Concat(columns.Quarterfinals).Concat(columns.SemiFinals).Concat(columns.Championship).ToList();
            var inBracket = bracket.Select(g => g.Id).ToHashSet(StringComparer.Ordinal);
            return ordered.Where(g => !g.IsPlayoff)
                          .Concat(bracket)
                          .Concat(ordered.Where(g => g.IsPlayoff && !inBracket.Contains(g.Id)))
                          .ToList();
        }
    }
}
