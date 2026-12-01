using Microsoft.Maui.Controls;
using Tournament_manager.ViewModels;

namespace Tournament_manager.Views;

public partial class ScoreModalView : ContentView
{
	public event EventHandler? ScoreSubmitted;

	public ScoreModalView()
	{
		InitializeComponent();
	}

	private void OnCancelScore(object? sender, EventArgs e)
	{
		if (BindingContext is not ViewModel vm) return;

		vm.IsScoreModalVisible = false;
		vm.TopTeamScoreInput = string.Empty;
		vm.BottomTeamScoreInput = string.Empty;
		vm.ErrorMessage = string.Empty;
		ErrorLabel.IsVisible = false;
	}

	private void OnSubmitScore(object? sender, EventArgs e)
	{
		if (BindingContext is not ViewModel vm) return;

		if (!int.TryParse(vm.TopTeamScoreInput, out var topScore) || topScore < 0)
		{
			vm.ErrorMessage = "Top team score must be a non-negative integer";
			ErrorLabel.IsVisible = true;
			return;
		}

		if (!int.TryParse(vm.BottomTeamScoreInput, out var bottomScore) || bottomScore < 0)
		{
			vm.ErrorMessage = "Bottom team score must be a non-negative integer";
			ErrorLabel.IsVisible = true;
			return;
		}

		if (!vm.IsRoundRobinVisible && topScore == bottomScore)
		{
			vm.ErrorMessage = "Draws are not allowed. Must have a decisive result.";
			ErrorLabel.IsVisible = true;
			return;
		}

		if (vm.IsRoundRobinVisible)
		{
			vm.SubmitRoundRobinScore(topScore, bottomScore);
		}
		else
		{
			vm.SubmitScoreAsync(topScore, bottomScore);
		}

		vm.IsScoreModalVisible = false;
		vm.TopTeamScoreInput = string.Empty;
		vm.BottomTeamScoreInput = string.Empty;
		vm.ErrorMessage = string.Empty;
		ErrorLabel.IsVisible = false;

		ScoreSubmitted?.Invoke(this, EventArgs.Empty);
	}
}
