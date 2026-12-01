using Tournament_manager.ViewModels;
using Microsoft.Maui.Controls;

namespace Tournament_manager.Views;

public partial class RoundRobinView : ContentPage
{
	public RoundRobinView()
	{
		InitializeComponent();
	}

	private void OnCancelScore(object? sender, EventArgs e)
	{
		if (this.BindingContext is not ViewModel vm) return;
		vm.IsScoreModalVisible = false;
		vm.TopTeamScoreInput = string.Empty;
		vm.BottomTeamScoreInput = string.Empty;
		vm.ErrorMessage = string.Empty;
		if (this.FindByName<Label>("ErrorLabel") is Label errorLabel)
		{
			errorLabel.IsVisible = false;
		}
	}

	private void OnSubmitScore(object? sender, EventArgs e)
	{
		if (this.BindingContext is not ViewModel vm) return;

		if (!int.TryParse(vm.TopTeamScoreInput, out var topScore) || topScore < 0)
		{
			vm.ErrorMessage = "Top team score must be a non-negative integer";
			if (this.FindByName<Label>("ErrorLabel") is Label errorLabel)
			{
				errorLabel.IsVisible = true;
			}
			return;
		}

		if (!int.TryParse(vm.BottomTeamScoreInput, out var bottomScore) || bottomScore < 0)
		{
			vm.ErrorMessage = "Bottom team score must be a non-negative integer";
			if (this.FindByName<Label>("ErrorLabel") is Label errorLabel)
			{
				errorLabel.IsVisible = true;
			}
			return;
		}

		vm.SubmitRoundRobinScore(topScore, bottomScore);

		vm.IsScoreModalVisible = false;
		vm.TopTeamScoreInput = string.Empty;
		vm.BottomTeamScoreInput = string.Empty;
		vm.ErrorMessage = string.Empty;
		if (this.FindByName<Label>("ErrorLabel") is Label el)
		{
			el.IsVisible = false;
		}
	}
}
