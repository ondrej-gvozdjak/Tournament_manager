using System.Collections.Generic;

namespace Tournament_manager.Models.Entities
{
    public record TeamDto(int Id, string Name);

    public record MatchDto(string TopTeam, string BottomTeam, int? TopScore, int? BottomScore, bool IsFinished);

    public record RoundDto(string Title, List<MatchDto> Matches);

    public record TournamentStateDto(bool IsRoundRobin, int NumberOfTeams, int RoundRobinRoundsPerTeam, List<TeamDto> Teams, List<RoundDto> Rounds);
}
