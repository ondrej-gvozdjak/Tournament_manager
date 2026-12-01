using Tournament_manager.ViewModels;
using Microsoft.Maui.Controls;

namespace Tournament_manager.Views;

public partial class EliminationBracketView : ContentPage
{
	public EliminationBracketView()
	{
		InitializeComponent();
		ScoreModal.ScoreSubmitted += OnScoreSubmitted;
	}

	private void OnScoreSubmitted(object? sender, EventArgs e)
	{
		BracketGraphicsView.Invalidate();
	}

	private void OnPageSizeChanged(object? sender, EventArgs e)
	{
		if (this.BindingContext is not ViewModel vm) return;

		var roundsCount = vm.BracketRounds.Count;
		if (roundsCount == 0) return;

		var minWidth = roundsCount * 180f * 2 + 100f;
		var viewportWidth = this.Width;

		BracketGraphicsView.WidthRequest = Math.Max(minWidth, viewportWidth);
		BracketGraphicsView.HeightRequest = Math.Max(800, this.Height);
		BracketGraphicsView.Invalidate();
	}

	private async void OnBracketInteraction(object? sender, TouchEventArgs e)
	{
		if (this.BindingContext is not ViewModel vm) return;
		if (e.Touches is not { Length: > 0 }) return;

		var touchPoint = e.Touches[0];

		foreach (var round in vm.BracketRounds)
		{
			foreach (var match in round.Matches)
			{
				if (match.HitRect.Contains(touchPoint))
				{
					await vm.ProcessMatchTapAsync(round, match);
					BracketGraphicsView.Invalidate();
					return;
				}
			}
		}
	}
}
