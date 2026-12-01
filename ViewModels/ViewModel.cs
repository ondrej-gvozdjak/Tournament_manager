using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Tournament_manager.Views;
using System.Text.Json;
using System.IO;
using System.Threading.Tasks;
using Tournament_manager.Services;
using Tournament_manager.Models.Entities;

namespace Tournament_manager.ViewModels
{
public partial class ViewModel : ObservableObject
{
    private View _currentView;

    [ObservableProperty]
    private int _numberOfTeams = 2;

    [ObservableProperty]
    private bool _isKnockout = true;

    [ObservableProperty]
    private bool _isRoundRobin;

    [ObservableProperty]
    private int _roundRobinRoundsPerTeam = 1;

    [ObservableProperty]
    private ObservableCollection<Models.Entities.RoundRobinTableRow> _roundRobinTable = new();

    [ObservableProperty]
    private ObservableCollection<BracketRound> _roundRobinRounds = new();

    [ObservableProperty]
    private int _roundRobinUnplayedGames;

    [ObservableProperty]
    private int _roundRobinTotalGames;

    [ObservableProperty]
    private string _scoreModalRoundTitle = string.Empty;

    [ObservableProperty]
    private bool _isRoundRobinVisible;

    [ObservableProperty]
    private bool _isBracketVisible;

    [ObservableProperty]
    private string _previewTitle = string.Empty;

    [ObservableProperty]
    private bool _isTournamentWinnerVisible;

    [ObservableProperty]
    private string _tournamentWinnerMessage = string.Empty;

    [ObservableProperty]
    private ObservableCollection<Models.Entities.Team> _teams;

    [ObservableProperty]
    private ObservableCollection<string> _matchups;

    [ObservableProperty]
    private ObservableCollection<BracketRound> _bracketRounds;

    [ObservableProperty]
    private IDrawable _bracketDrawable;

    [ObservableProperty]
    private bool _isScoreModalVisible;

    [ObservableProperty]
    private BracketMatch _selectedMatch;

    [ObservableProperty]
    private BracketRound _selectedRound;

    [ObservableProperty]
    private string _topTeamScoreInput = string.Empty;

    [ObservableProperty]
    private string _bottomTeamScoreInput = string.Empty;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    private Dictionary<string, int> _roundRobinSeedByTeamName = new(StringComparer.Ordinal);

    private string? _currentSavePath;

    public ViewModel()
    {
        CurrentView = new RegistrationView() { BindingContext = this }.Content;
    }

    public View CurrentView
    {
        get => _currentView;
        set => SetProperty(ref _currentView, value);
    }

    public void ShowRegistration() => CurrentView = new RegistrationView() { BindingContext = this }.Content;

    public void ShowPlay()
    {
        ContentPage view = IsRoundRobin
            ? new RoundRobinView() { BindingContext = this }
            : new EliminationBracketView() { BindingContext = this };

        CurrentView = view.Content;
    }
    
    [RelayCommand]
    public async Task Save()
    {
        if (string.IsNullOrEmpty(_currentSavePath))
        {
            await SaveAs();
            return;
        }

        await SaveToPathAsync(_currentSavePath);
    }

    [RelayCommand]
    public async Task SaveAs()
    {
        var defaultName = "tournament_save.json";
        var path = await FileDialogService.ShowSaveFileDialogAsync(defaultName);
        if (string.IsNullOrEmpty(path)) return;
        _currentSavePath = path;
        await SaveToPathAsync(path);
    }

    [RelayCommand]
    public async Task Load()
    {
        var path = await FileDialogService.ShowOpenFileDialogAsync();
        if (string.IsNullOrEmpty(path)) return;

        string json = await File.ReadAllTextAsync(path);
        var state = JsonSerializer.Deserialize<TournamentStateDto>(json);
        if (state is null) return;

        // Map back to ViewModel
        IsRoundRobin = state.IsRoundRobin;
        IsKnockout = !state.IsRoundRobin;
        NumberOfTeams = state.NumberOfTeams;
        RoundRobinRoundsPerTeam = state.RoundRobinRoundsPerTeam;
        Teams = new ObservableCollection<Models.Entities.Team>(state.Teams.Select(t => new Models.Entities.Team(t.Name)));

        var loadedRounds = new ObservableCollection<BracketRound>(state.Rounds.Select(r => {
            var round = new BracketRound(r.Title);
            foreach (var m in r.Matches)
            {
                var match = new BracketMatch(m.TopTeam, m.BottomTeam)
                {
                    TopScore = m.TopScore,
                    BottomScore = m.BottomScore,
                    IsFinished = m.IsFinished
                };
                round.Matches.Add(match);
            }
            return round;
        }));

        if (IsRoundRobin)
        {
            BracketRounds = new ObservableCollection<BracketRound>();
            RoundRobinRounds = loadedRounds;
            _roundRobinSeedByTeamName = Teams
                .Select((t, index) => (t.Name, index))
                .ToDictionary(x => x.Name, x => x.index, StringComparer.Ordinal);
            RecalculateRoundRobinTable();
            UpdateRoundRobinGameCounters();
        }
        else
        {
            BracketRounds = loadedRounds;
            BracketDrawable = new BracketDrawing(BracketRounds.ToList());
            RecalculateRoundRobinTable();
        }

        _currentSavePath = path;
        ShowPlay();
    }

    private async Task SaveToPathAsync(string path)
    {
        var roundsToSave = IsRoundRobin ? RoundRobinRounds : BracketRounds;
        var dto = new TournamentStateDto(
            IsRoundRobin: IsRoundRobin,
            NumberOfTeams: NumberOfTeams,
            RoundRobinRoundsPerTeam: RoundRobinRoundsPerTeam,
            Teams: Teams.Select(t => new TeamDto(t.Id, t.Name)).ToList(),
            Rounds: roundsToSave.Select(r => new RoundDto(r.Title, r.Matches.Select(m => new MatchDto(m.TopTeam, m.BottomTeam, m.TopScore, m.BottomScore, m.IsFinished)).ToList())).ToList()
        );

        var json = JsonSerializer.Serialize(dto, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(path, json);
    }
    [RelayCommand]
    private void Next()
    {
        Teams = new ObservableCollection<Models.Entities.Team>();
        for (int i = 1; i <= NumberOfTeams; i++)
        {
            Teams.Add(new Models.Entities.Team($"Team_{i}"));
        }
        CurrentView = new TeamRegistrationView() { BindingContext = this }.Content;
    }

    [RelayCommand]
    private void Start()
    {
        EnsureTeamNames();
        GenerateTournamentPreview();
     ShowPlay();
    }

    private void EnsureTeamNames()
    {
        for (int i = 0; i < Teams.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(Teams[i].Name))
            {
                Teams[i].Name = $"Team_{i + 1}";
            }
        }
    }

    private void GenerateTournamentPreview()
    {
        IsTournamentWinnerVisible = false;
        TournamentWinnerMessage = string.Empty;

        if (IsRoundRobin)
        {
            PreviewTitle = "Round Robin";
            IsRoundRobinVisible = true;
            IsBracketVisible = false;
            Matchups = new ObservableCollection<string>(Teams.Select(team => team.Name));
            BracketRounds = new ObservableCollection<BracketRound>();
            BracketDrawable = null;

            InitializeRoundRobin();
            return;
        }

        PreviewTitle = "Single Elimination Bracket";
        IsRoundRobinVisible = false;
        IsBracketVisible = true;
        Matchups = new ObservableCollection<string>();
        BracketRounds = BuildKnockoutRounds();
        BracketDrawable = new BracketDrawing(BracketRounds.ToList());
    }

    private void InitializeRoundRobin()
    {
        _roundRobinSeedByTeamName = Teams
            .Select((t, index) => (t.Name, index))
            .ToDictionary(x => x.Name, x => x.index, StringComparer.Ordinal);

        RoundRobinRounds = BuildRoundRobinRounds();
        RecalculateRoundRobinTable();
        UpdateRoundRobinGameCounters();
    }

    private void UpdateRoundRobinGameCounters()
    {
        var total = 0;
        var finished = 0;

        foreach (var round in RoundRobinRounds)
        {
            foreach (var match in round.Matches)
            {
                if (match.TopTeam == "Bye" || match.BottomTeam == "Bye")
                {
                    continue;
                }

                total++;
                if (match.IsFinished)
                {
                    finished++;
                }
            }
        }

        RoundRobinTotalGames = total;
        RoundRobinUnplayedGames = total - finished;

        if (RoundRobinTotalGames > 0 && RoundRobinUnplayedGames == 0)
        {
            var winner = RoundRobinTable.FirstOrDefault();
            if (winner is not null)
            {
                TournamentWinnerMessage = $"{winner.TeamName} won the tournament";
                IsTournamentWinnerVisible = true;
            }
        }
    }
    
    public async Task ProcessMatchTapAsync(BracketRound currentRound, BracketMatch match)
    {
        if (match.IsFinished) return;
        
        if (match.TopTeam.StartsWith("Winner of") || match.BottomTeam.StartsWith("Winner of") || match.TopTeam == "Bye" || match.BottomTeam == "Bye")
            return;

        SelectedMatch = match;
        SelectedRound = currentRound;
        ScoreModalRoundTitle = currentRound.Title;
        TopTeamScoreInput = string.Empty;
        BottomTeamScoreInput = string.Empty;
        ErrorMessage = string.Empty;
        IsScoreModalVisible = true;
    }

    public void SubmitScoreAsync(int topScore, int bottomScore)
    {
        if (SelectedMatch == null || SelectedRound == null) return;

        SelectedMatch.TopScore = topScore;
        SelectedMatch.BottomScore = bottomScore;
        SelectedMatch.IsFinished = true;

        string winner = topScore > bottomScore ? SelectedMatch.TopTeam : SelectedMatch.BottomTeam;
        UpdateNextMatch(SelectedRound, SelectedMatch, winner);
    }

    public void SubmitRoundRobinScore(int topScore, int bottomScore)
    {
        if (SelectedMatch == null) return;

        SelectedMatch.TopScore = topScore;
        SelectedMatch.BottomScore = bottomScore;
        SelectedMatch.IsFinished = true;

        RecalculateRoundRobinTable();
        UpdateRoundRobinGameCounters();
    }

    [RelayCommand]
    private async Task RoundRobinMatchTapAsync(BracketMatch match)
    {
        if (match is null) return;

        var round = RoundRobinRounds.FirstOrDefault(r => r.Matches.Contains(match));
        if (round is null) return;

        await ProcessMatchTapAsync(round, match);
    }

    private void RecalculateRoundRobinTable()
    {
        var seedByTeam = _roundRobinSeedByTeamName;

        var statsByTeam = Teams
            .Select(t => t.Name)
            .Distinct(StringComparer.Ordinal)
            .ToDictionary(
                n => n,
                n => new MutableTeamStats(n, seedByTeam.TryGetValue(n, out var seed) ? seed : int.MaxValue),
                StringComparer.Ordinal);

        foreach (var round in RoundRobinRounds)
        {
            foreach (var match in round.Matches)
            {
                if (match.TopTeam == "Bye" || match.BottomTeam == "Bye")
                {
                    continue;
                }

                if (!match.IsFinished || match.TopScore is null || match.BottomScore is null)
                {
                    continue;
                }

                if (!statsByTeam.TryGetValue(match.TopTeam, out var top))
                {
                    top = new MutableTeamStats(match.TopTeam, int.MaxValue);
                    statsByTeam[match.TopTeam] = top;
                }

                if (!statsByTeam.TryGetValue(match.BottomTeam, out var bottom))
                {
                    bottom = new MutableTeamStats(match.BottomTeam, int.MaxValue);
                    statsByTeam[match.BottomTeam] = bottom;
                }

                top.GamesPlayed++;
                bottom.GamesPlayed++;

                var topScore = match.TopScore.Value;
                var bottomScore = match.BottomScore.Value;

                top.GoalsFor += topScore;
                top.GoalsAgainst += bottomScore;
                bottom.GoalsFor += bottomScore;
                bottom.GoalsAgainst += topScore;

                if (topScore > bottomScore)
                {
                    top.Wins++;
                    bottom.Losses++;
                    top.Points += 3;
                }
                else if (topScore < bottomScore)
                {
                    bottom.Wins++;
                    top.Losses++;
                    bottom.Points += 3;
                }
                else
                {
                    top.Draws++;
                    bottom.Draws++;
                    top.Points += 1;
                    bottom.Points += 1;
                }
            }
        }

        var ordered = statsByTeam.Values
            .Select(s => new Models.Entities.RoundRobinTableRow(
                TeamName: s.TeamName,
                GamesPlayed: s.GamesPlayed,
                Wins: s.Wins,
                Draws: s.Draws,
                Losses: s.Losses,
                Points: s.Points,
                GoalsFor: s.GoalsFor,
                GoalsAgainst: s.GoalsAgainst,
                GoalDifference: s.GoalsFor - s.GoalsAgainst,
                Seed: s.Seed))
            .OrderByDescending(r => r.Points)
            .ThenByDescending(r => r.GoalDifference)
            .ThenByDescending(r => r.GoalsFor)
            .ThenBy(r => r.Seed)
            .ToList();

        RoundRobinTable = new ObservableCollection<Models.Entities.RoundRobinTableRow>(ordered);
    }

    private ObservableCollection<BracketRound> BuildRoundRobinRounds()
    {
        var teamNames = Teams.Select(t => t.Name).ToList();

        if (teamNames.Count % 2 == 1)
        {
            teamNames.Add("Bye");
        }

        var n = teamNames.Count;
        if (n < 2)
        {
            return new ObservableCollection<BracketRound>();
        }

        var roundsPerCycle = n - 1;
        var cycles = Math.Clamp(RoundRobinRoundsPerTeam, 1, 10);
        var schedule = new ObservableCollection<BracketRound>();

        for (var cycleIndex = 0; cycleIndex < cycles; cycleIndex++)
        {
            var rotation = new List<string>(teamNames);
            var swapHomeAway = cycleIndex % 2 == 1;

            for (var roundIndex = 0; roundIndex < roundsPerCycle; roundIndex++)
            {
                var globalRound = cycleIndex * roundsPerCycle + roundIndex + 1;
                var round = new BracketRound($"Round {globalRound}");

                for (var i = 0; i < n / 2; i++)
                {
                    var home = rotation[i];
                    var away = rotation[n - 1 - i];

                    if (swapHomeAway)
                    {
                        (home, away) = (away, home);
                    }

                    round.Matches.Add(new BracketMatch(home, away));
                }

                schedule.Add(round);

                // Rotate all teams except the first.
                var last = rotation[^1];
                rotation.RemoveAt(rotation.Count - 1);
                rotation.Insert(1, last);
            }
        }

        return schedule;
    }
    
    private void UpdateNextMatch(BracketRound currentRound, BracketMatch match, string winner)
    {
        int roundIndex = BracketRounds.IndexOf(currentRound);
        if (roundIndex < 0 || roundIndex == BracketRounds.Count - 1)
        {
            TournamentWinnerMessage = $"{winner} won the tournament";
            IsTournamentWinnerVisible = true;
            return;
        }
        
        var nextRound = BracketRounds[roundIndex + 1];
        int matchIndex = currentRound.Matches.IndexOf(match);
        if (matchIndex < 0) return;
        
        // Because of the layout architecture: left side matches flow to next round's left.
        // But wait, the standard BuildKnockoutRounds matches in pairs.
        // It's 2 matches mapping into 1 match for next round.
        int nextMatchIndex = matchIndex / 2;
        bool isTopSlot = (matchIndex % 2 == 0);
        
        var nextMatch = nextRound.Matches[nextMatchIndex];
        if (isTopSlot)
        {
            nextMatch.TopTeam = winner;
        }
        else
        {
            nextMatch.BottomTeam = winner;
        }
        
        // Process next match automatically if opponent is a Bye
        if (nextMatch.TopTeam == "Bye" || nextMatch.BottomTeam == "Bye")
        {
            nextMatch.TopScore = 1;
            nextMatch.BottomScore = 0;
            if (nextMatch.BottomTeam == "Bye") {
                 nextMatch.TopScore = 1; nextMatch.BottomScore = 0;
                 nextMatch.IsFinished = true;
                 UpdateNextMatch(nextRound, nextMatch, nextMatch.TopTeam);
            } else {
                 nextMatch.TopScore = 0; nextMatch.BottomScore = 1;
                 nextMatch.IsFinished = true;
                 UpdateNextMatch(nextRound, nextMatch, nextMatch.BottomTeam);
            }
        }
    }

    private ObservableCollection<BracketRound> BuildKnockoutRounds()
    {
        var rounds = new ObservableCollection<BracketRound>();
        var names = Teams.Select(team => team.Name).ToList();
        var bracketSize = 1;

        while (bracketSize < names.Count)
        {
            bracketSize *= 2;
        }

        while (names.Count < bracketSize)
        {
            names.Add("Bye");
        }

        // Apply standard tournament seeding so 1 plays N, 2 plays N-1, etc.
        var seededNames = GetSeededOrder(names);

        var roundNames = GetRoundNames(bracketSize).ToList();
        var currentNames = seededNames;
        
        List<BracketMatch> previousMatches = new();

        for (var roundIndex = 0; roundIndex < roundNames.Count; roundIndex++)
        {
            var round = new BracketRound(roundNames[roundIndex]);
            var matchCount = currentNames.Count / 2;
            List<BracketMatch> currentMatches = new();

            for (var matchIndex = 0; matchIndex < matchCount; matchIndex++)
            {
                var top = currentNames[matchIndex * 2];
                var bottom = currentNames[matchIndex * 2 + 1];

                if (roundIndex > 0)
                {
                    top = $"Winner of {roundNames[roundIndex - 1]} {matchIndex * 2 + 1}";
                    bottom = $"Winner of {roundNames[roundIndex - 1]} {matchIndex * 2 + 2}";
                }
                else
                {
                    if (top == "Bye" && bottom != "Bye")
                    {
                        top = bottom;
                        bottom = "Bye";
                    }
                }

                var match = new BracketMatch(top, bottom);
                round.Matches.Add(match);
                currentMatches.Add(match);
            }

            rounds.Add(round);
            currentNames = Enumerable.Range(1, matchCount).Select(i => $"Winner {i}").ToList();
            
            // Auto win if byes
            if (roundIndex == 0)
            {
                foreach (var match in currentMatches)
                {
                    if (match.BottomTeam == "Bye")
                    {
                        match.IsFinished = true;
                        match.TopScore = 1;
                        match.BottomScore = 0;
                    }
                }
            }
            else
            {
                // Cascade byes from previous matches
                for (int i = 0; i < currentMatches.Count; i++)
                {
                    var m1 = previousMatches[i * 2];
                    var m2 = previousMatches[i * 2 + 1];
                    
                    if (m1.IsFinished)
                    {
                        currentMatches[i].TopTeam = m1.TopScore > m1.BottomScore ? m1.TopTeam : m1.BottomTeam;
                    }
                    if (m2.IsFinished)
                    {
                        currentMatches[i].BottomTeam = m2.TopScore > m2.BottomScore ? m2.TopTeam : m2.BottomTeam;
                    }
                    
                    if (currentMatches[i].TopTeam == "Bye" && currentMatches[i].BottomTeam != "Bye")
                    {
                        currentMatches[i].TopTeam = currentMatches[i].BottomTeam;
                        currentMatches[i].BottomTeam = "Bye";
                    }
                    
                    if (currentMatches[i].BottomTeam == "Bye" && !currentMatches[i].TopTeam.StartsWith("Winner of"))
                    {
                        currentMatches[i].IsFinished = true;
                        currentMatches[i].TopScore = 1;
                        currentMatches[i].BottomScore = 0;
                    }
                }
            }
            previousMatches = currentMatches;
        }

        return rounds;
    }

    private static List<string> GetSeededOrder(List<string> teams)
    {
        var size = teams.Count;
        var order = new List<int> { 0 };

        while (order.Count < size)
        {
            var nextOrder = new List<int>(order.Count * 2);
            var currentSize = order.Count * 2;
            foreach (var seed in order)
            {
                nextOrder.Add(seed);
                nextOrder.Add(currentSize - 1 - seed);
            }
            order = nextOrder;
        }

        return order.Select(i => teams[i]).ToList();
    }

    private static IEnumerable<string> GetRoundNames(int bracketSize)
    {
        return bracketSize switch
        {
            2 => ["Finals"],
            4 => ["Semifinals", "Finals"],
            8 => ["Quarter finals", "Semifinals", "Finals"],
            16 => ["1/8 finals", "Quarter finals", "Semifinals", "Finals"],
            _ => ["Finals"]
        };
    }

    private sealed class MutableTeamStats
    {
        public MutableTeamStats(string teamName, int seed)
        {
            TeamName = teamName;
            Seed = seed;
        }

        public string TeamName { get; }
        public int Seed { get; }
        public int GamesPlayed { get; set; }
        public int Wins { get; set; }
        public int Draws { get; set; }
        public int Losses { get; set; }
        public int Points { get; set; }
        public int GoalsFor { get; set; }
        public int GoalsAgainst { get; set; }
    }
}



public class BracketRound
{
    public BracketRound(string title)
    {
        Title = title;
    }

    public string Title { get; }

    public ObservableCollection<BracketMatch> Matches { get; } = new();
}

public partial class BracketMatch : ObservableObject
{
    public BracketMatch(string topTeam, string bottomTeam)
    {
        _topTeam = topTeam;
        _bottomTeam = bottomTeam;
        _isFinished = false;
    }

    private string _topTeam;
    public string TopTeam
    {
        get => _topTeam;
        set
        {
            if (SetProperty(ref _topTeam, value))
            {
                OnPropertyChanged(nameof(IsByeMatch));
                OnPropertyChanged(nameof(ByeMessage));
                OnPropertyChanged(nameof(ResultText));
            }
        }
    }

    private string _bottomTeam;
    public string BottomTeam
    {
        get => _bottomTeam;
        set
        {
            if (SetProperty(ref _bottomTeam, value))
            {
                OnPropertyChanged(nameof(IsByeMatch));
                OnPropertyChanged(nameof(ByeMessage));
                OnPropertyChanged(nameof(ResultText));
            }
        }
    }

    private int? _topScore;
    public int? TopScore
    {
        get => _topScore;
        set
        {
            if (SetProperty(ref _topScore, value))
            {
                OnPropertyChanged(nameof(ResultText));
            }
        }
    }

    private int? _bottomScore;
    public int? BottomScore
    {
        get => _bottomScore;
        set
        {
            if (SetProperty(ref _bottomScore, value))
            {
                OnPropertyChanged(nameof(ResultText));
            }
        }
    }

    private bool _isFinished;
    public bool IsFinished
    {
        get => _isFinished;
        set
        {
            if (SetProperty(ref _isFinished, value))
            {
                OnPropertyChanged(nameof(ResultText));
            }
        }
    }

    public bool IsByeMatch => TopTeam == "Bye" || BottomTeam == "Bye";

    public string ByeMessage
    {
        get
        {
            if (!IsByeMatch)
            {
                return string.Empty;
            }

            if (TopTeam == "Bye" && BottomTeam == "Bye")
            {
                return "No match";
            }

            return TopTeam == "Bye"
                ? $"{BottomTeam} has a bye"
                : $"{TopTeam} has a bye";
        }
    }

    public string ResultText
    {
        get
        {
            if (IsByeMatch)
            {
                return ByeMessage;
            }

            if (!IsFinished || TopScore is null || BottomScore is null)
            {
                return "Tap to enter result";
            }

            return $"{TopScore.Value} : {BottomScore.Value}";
        }
    }
    
    public Microsoft.Maui.Graphics.RectF HitRect { get; set; }
}
}
