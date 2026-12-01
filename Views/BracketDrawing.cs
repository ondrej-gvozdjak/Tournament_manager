using Microsoft.Maui.Graphics;
using Tournament_manager.ViewModels;

namespace Tournament_manager.Views;

public sealed class BracketDrawing : IDrawable
{
    private const float MatchWidth = 180f;
    private const float MatchHeight = 104f;
    private const float TeamBoxHeight = 36f;
    private const float TopPadding = 40f;
    private const float BottomPadding = 40f;
    private const float LeftMargin = 24f;
    private const float RightMargin = 24f;
    private const float RoundTitleHeight = 28f;
    private const float ConnectorThickness = 2f;
    private const float ConnectorInset = 34f;
    private const float MinVerticalSpacing = 14f;

    private readonly IReadOnlyList<BracketRound> _rounds;

    public BracketDrawing(IReadOnlyList<BracketRound> rounds)
    {
        _rounds = rounds;
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.Antialias = true;
        canvas.FillColor = Colors.Transparent;
        canvas.FillRectangle(dirtyRect);

        if (_rounds.Count == 0)
        {
            return;
        }

        if (_rounds.Count == 1)
        {
            DrawCenteredRound(canvas, dirtyRect, _rounds[0]);
            return;
        }

        var layouts = BuildLayouts(dirtyRect);
        DrawConnectors(canvas, layouts);
        DrawRounds(canvas, layouts);
    }

    private void DrawCenteredRound(ICanvas canvas, RectF dirtyRect, BracketRound round)
    {
        var rect = CreateCenteredMatchRect(dirtyRect);
        DrawRoundTitle(canvas, round.Title, dirtyRect.Width / 2f - MatchWidth / 2f, TopPadding);
        DrawMatch(canvas, rect, round.Matches[0]);
    }

    private void DrawRounds(ICanvas canvas, IReadOnlyList<RoundLayout> layouts)
    {
        foreach (var layout in layouts)
        {
            if (layout.Placements.Count == 1)
            {
                var x = layout.Placements[0].Rect.X;
                DrawRoundTitle(canvas, layout.Title, x, TopPadding, MatchWidth);
            }
            else
            {
                DrawRoundTitle(canvas, layout.Title, layout.LeftX, TopPadding, MatchWidth);
                DrawRoundTitle(canvas, layout.Title, layout.RightX, TopPadding, MatchWidth);
            }

            foreach (var placement in layout.Placements)
            {
                DrawMatch(canvas, placement.Rect, placement.Match);
            }
        }
    }

    private void DrawConnectors(ICanvas canvas, IReadOnlyList<RoundLayout> layouts)
    {
        for (var roundIndex = 0; roundIndex < layouts.Count - 1; roundIndex++)
        {
            var current = layouts[roundIndex];
            var next = layouts[roundIndex + 1];
            var nextIsFinal = next.Placements.Count == 1;
            var leftCount = current.LeftCount;

            for (var placementIndex = 0; placementIndex < current.Placements.Count; placementIndex++)
            {
                var placement = current.Placements[placementIndex];
                var isLeft = placementIndex < leftCount;
                var sideIndex = isLeft ? placementIndex : placementIndex - leftCount;
                var parentIndex = nextIsFinal
                    ? 0
                    : (isLeft ? 0 : next.LeftCount) + sideIndex / 2;
                var parentRect = next.Placements[parentIndex].Rect;

                var fromX = isLeft ? placement.Rect.Right : placement.Rect.X;
                var targetX = isLeft ? parentRect.X : parentRect.Right;
                var bendX = (fromX + targetX) / 2f;
                var fromY = placement.Rect.Center.Y;
                var toY = parentRect.Center.Y;

                canvas.StrokeColor = Color.FromArgb("#9A9A9A");
                canvas.StrokeSize = ConnectorThickness;
                canvas.DrawLine(fromX, fromY, bendX, fromY);
                canvas.DrawLine(bendX, fromY, bendX, toY);
                canvas.DrawLine(bendX, toY, targetX, toY);
            }
        }
    }

    private IReadOnlyList<RoundLayout> BuildLayouts(RectF dirtyRect)
    {
        var layouts = new List<RoundLayout>(_rounds.Count);

        var availableWidthForColumns = dirtyRect.Width - LeftMargin - RightMargin - MatchWidth;
        var requiredColumns = (_rounds.Count - 1) * 2;
        var columnGap = requiredColumns > 0 ? availableWidthForColumns / requiredColumns : 0;

        var finalRect = CreateCenteredMatchRect(dirtyRect);

        for (var roundIndex = 0; roundIndex < _rounds.Count; roundIndex++)
        {
            var round = _rounds[roundIndex];
            if (round.Matches.Count == 1)
            {
                layouts.Add(new RoundLayout(round.Title, dirtyRect.Width, 0, [new MatchPlacement(finalRect, round.Matches[0])], 0, 0));
                continue;
            }

            var leftCount = round.Matches.Count / 2;
            var rightCount = round.Matches.Count - leftCount;

            var x = LeftMargin + roundIndex * columnGap;
            var oppositeX = dirtyRect.Width - RightMargin - MatchWidth - roundIndex * columnGap;

            var availableHeight = Math.Max(0, dirtyRect.Height - TopPadding - BottomPadding - RoundTitleHeight - 24f);
            var perSideCount = Math.Max(leftCount, rightCount);

            var spacing = perSideCount <= 1 ? 0f : (availableHeight - MatchHeight * perSideCount) / (perSideCount - 1);
            spacing = Math.Max(MinVerticalSpacing, spacing); // Ensure minimum gap so bubbles don't overlap vertically
            var totalHeight = (perSideCount - 1) * (MatchHeight + spacing) + MatchHeight;
            var startY = TopPadding + RoundTitleHeight + Math.Max(0f, (availableHeight - totalHeight) / 2f);

            var placements = new List<MatchPlacement>(round.Matches.Count);
            for (var i = 0; i < leftCount; i++)
            {
                var y = startY + i * (MatchHeight + spacing);
                placements.Add(new MatchPlacement(new RectF(x, y, MatchWidth, MatchHeight), round.Matches[i]));
            }

            for (var i = 0; i < rightCount; i++)
            {
                var y = startY + i * (MatchHeight + spacing);
                placements.Add(new MatchPlacement(new RectF(oppositeX, y, MatchWidth, MatchHeight), round.Matches[leftCount + i]));
            }

            layouts.Add(new RoundLayout(round.Title, dirtyRect.Width, leftCount, placements, x, oppositeX));
        }

        return layouts;
    }

    private static RectF CreateCenteredMatchRect(RectF dirtyRect)
    {
        var x = dirtyRect.Width / 2f - MatchWidth / 2f;
        var y = dirtyRect.Height / 2f - MatchHeight / 2f + TopPadding / 2f;
        return new RectF(x, y, MatchWidth, MatchHeight);
    }

    private void DrawRoundTitle(ICanvas canvas, string title, float x, float y, float titleWidth = MatchWidth)
    {
        canvas.FontColor = Color.FromArgb("#1976D2");
        canvas.FontSize = 18;
        canvas.DrawString(title, x, y, titleWidth, RoundTitleHeight, HorizontalAlignment.Center, VerticalAlignment.Center);
    }

    private void DrawMatch(ICanvas canvas, RectF rect, BracketMatch match)
    {
        var isLockedMatch = !match.IsFinished
            && !match.IsByeMatch
            && (match.TopTeam.StartsWith("Winner of", StringComparison.Ordinal) || match.BottomTeam.StartsWith("Winner of", StringComparison.Ordinal));

        var isTopUndecided = !match.IsFinished
            && !match.IsByeMatch
            && match.TopTeam.StartsWith("Winner of", StringComparison.Ordinal);

        var isBottomUndecided = !match.IsFinished
            && !match.IsByeMatch
            && match.BottomTeam.StartsWith("Winner of", StringComparison.Ordinal);

        canvas.StrokeColor = match.IsFinished ? Color.FromArgb("#007ACC") : Color.FromArgb("#CFCFCF");
        canvas.StrokeSize = 2;
        canvas.Alpha = match.IsByeMatch ? 0.55f : 1.0f;

        canvas.FillColor = Colors.White;
        canvas.FillRoundedRectangle(rect, 14);

        var topHalf = new RectF(rect.X, rect.Y, rect.Width, rect.Height / 2f);
        var bottomHalf = new RectF(rect.X, rect.Y + rect.Height / 2f, rect.Width, rect.Height / 2f);

        if (match.IsFinished)
        {
            canvas.FillColor = Color.FromArgb("#96F2FF");
            canvas.FillRoundedRectangle(rect, 14);
        }
        else if (isLockedMatch)
        {
            canvas.FillColor = Color.FromArgb("#FFF3CD");
            var roundedMatchPath = new PathF();
            roundedMatchPath.AppendRoundedRectangle(rect, 14f);

            if (isTopUndecided && !isBottomUndecided)
            {
                // Clip to the rounded bubble so only the outer corners are rounded.
                canvas.SaveState();
                canvas.ClipPath(roundedMatchPath);
                canvas.FillRectangle(topHalf);
                canvas.RestoreState();
            }
            else if (isBottomUndecided && !isTopUndecided)
            {
                // Clip to the rounded bubble so only the outer corners are rounded.
                canvas.SaveState();
                canvas.ClipPath(roundedMatchPath);
                canvas.FillRectangle(bottomHalf);
                canvas.RestoreState();
            }
            else if (isTopUndecided && isBottomUndecided)
            {
                // Both are undecided - fill entire bubble yellow with rounded corners
                canvas.FillRoundedRectangle(rect, 14);
            }
        }

        canvas.DrawRoundedRectangle(rect, 14);

        var topRect = new RectF(rect.X + 10, rect.Y + 10, rect.Width - 20, TeamBoxHeight);
        var bottomRect = new RectF(rect.X + 10, rect.Bottom - 10 - TeamBoxHeight, rect.Width - 20, TeamBoxHeight);
        var namePadding = 8f;
        var scoreSeparatorX = rect.Right - 54f;

        canvas.FontColor = Colors.Black;
        canvas.FontSize = 13;
        canvas.DrawString(match.TopTeam, new RectF(topRect.X + namePadding, topRect.Y, scoreSeparatorX - topRect.X - namePadding - 8f, topRect.Height), HorizontalAlignment.Left, VerticalAlignment.Center);
        canvas.DrawString(match.BottomTeam, new RectF(bottomRect.X + namePadding, bottomRect.Y, scoreSeparatorX - bottomRect.X - namePadding - 8f, bottomRect.Height), HorizontalAlignment.Left, VerticalAlignment.Center);

        canvas.StrokeColor = Color.FromArgb("#8AAFD6");
        canvas.StrokeSize = 1.5f;
        canvas.DrawLine(scoreSeparatorX, topRect.Y + 2, scoreSeparatorX, bottomRect.Bottom - 2);

        canvas.FontColor = match.IsFinished ? Color.FromArgb("#005A9E") : Colors.Black;
        canvas.FontSize = 14;
        canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
        canvas.DrawString(match.TopScore?.ToString() ?? string.Empty, new RectF(scoreSeparatorX + 8f, topRect.Y, rect.Right - scoreSeparatorX - 16f, topRect.Height), HorizontalAlignment.Right, VerticalAlignment.Center);
        canvas.DrawString(match.BottomScore?.ToString() ?? string.Empty, new RectF(scoreSeparatorX + 8f, bottomRect.Y, rect.Right - scoreSeparatorX - 16f, bottomRect.Height), HorizontalAlignment.Right, VerticalAlignment.Center);
        canvas.Font = Microsoft.Maui.Graphics.Font.Default;

        // Reset Alpha in case it was modified
        canvas.Alpha = 1.0f;

        // Store the rect for hit testing
        match.HitRect = rect;
    }

    private sealed record MatchPlacement(RectF Rect, BracketMatch Match);

    private sealed record RoundLayout(
        string Title,
        float TitleWidth,
        int LeftCount,
        IReadOnlyList<MatchPlacement> Placements,
        float LeftX,
        float RightX);
}
