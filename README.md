# Tournament Manager

A .NET MAUI desktop app for running small tournaments. You can run a single-elimination (knockout) bracket or a round robin with a live standings table.

## Features

- **Two formats**
  - **Knockout:** single-elimination bracket for 2–16 teams. When the team count is not a power of two, byes are added and those teams advance automatically.
  - **Round robin:** every team plays every other team 1–10 times. If the number of teams is odd, one team sits out each round.
- **Team registration:** you can name each team. Empty names fall back to `Team_1`, `Team_2`, …
- **Score entry:** click a match to enter its score.
  - Knockout matches cannot end in a draw. The winner goes to the next round.
  - Round-robin matches can end in a draw.
- **Round-robin standings:** a win is worth 3 points and a draw 1 point. Teams are ranked by points, then goal difference, then goals scored, then registration order. The app announces the winner once every game has been played.
- **Save / Save As / Load:** saves the tournament to a JSON file and opens it again later. This only works on Windows, because the file dialogs exist only there.

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) or newer. The .NET 11 SDK that comes with Visual Studio 2026 also builds it.
- The .NET MAUI workload. Visual Studio installs it with the workload listed below; otherwise:
  ```powershell
  dotnet workload install maui
  ```
  If you only need the Windows build, `dotnet workload install maui-windows` is enough.
- **Optional:** Visual Studio 2026 with the *.NET Multi-platform App UI development* workload.

## Build and run

### Windows (main target)

```powershell
dotnet build -f net10.0-windows10.0.19041.0
dotnet run   -f net10.0-windows10.0.19041.0
```

Always pass `-f`. The project targets several platforms, and without it the build tries all of them. That fails unless every platform's tooling is installed.

In Visual Studio: open `Tournament_manager.slnx`, choose **Windows Machine** as the target and press **F5**.

### Android

You need the Android SDK and an emulator or a connected device.

```powershell
dotnet build -t:Run -f net10.0-android
```

iOS and Mac Catalyst targets are also defined, but they must be built on a Mac. Save and load do not work on any platform except Windows.

## Project structure

| Path | Contents |
| --- | --- |
| `ViewModels/ViewModel.cs` | All app logic: setup, bracket and schedule generation, scoring, standings, save/load |
| `Views/` | XAML screens: setup (`RegistrationView`), team names (`TeamRegistrationView`), `EliminationBracketView`, `RoundRobinView`, score dialog (`ScoreModalView`) |
| `Views/BracketDrawing.cs` | Draws the lines that connect matches in the knockout bracket |
| `Models/Entities/` | `Team`, standings row, and the JSON save-file records |
| `Services/FileDialogService.cs` | Opens the file dialogs; the Windows version is in `Platforms/Windows/` |
| `Platforms/` | Code for each platform's startup |

Built with [CommunityToolkit.Mvvm](https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/) for the MVVM pattern.
