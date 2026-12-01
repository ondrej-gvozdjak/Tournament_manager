namespace Tournament_manager.Models.Entities
{
    public sealed record RoundRobinTableRow(
        string TeamName,
        int GamesPlayed,
        int Wins,
        int Draws,
        int Losses,
        int Points,
        int GoalsFor,
        int GoalsAgainst,
        int GoalDifference,
        int Seed);
}
