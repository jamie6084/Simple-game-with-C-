# Slingshot Dirt Duel

A 2-player, turn-based dirt-clearing game.

## Run (Windows)

Run the original WinForms project (Windows only):

```bash
dotnet run --project SlingshotGame.csproj
```

## Run (Windows or macOS)

Use the included cross-platform Avalonia project:

```bash
# Install .NET SDK if needed: https://dotnet.microsoft.com/download
cd "Simple-game-with-C-"
dotnet restore "CrossPlatformGame/CrossPlatformGame.csproj"
dotnet run --project "CrossPlatformGame/CrossPlatformGame.csproj"
```

## Gameplay

- **Drag-based throw**: Drag and release to throw at a fixed speed.
- **Dirt layer**: Brown dirt is cleared wherever the ball rolls.
- **Random obstacles**: New rectangles each turn; the ball bounces off.
- **Turn-based**: Player 1 then Player 2; each gets fresh dirt and obstacles.
- **Bounce damping**: Wall/obstacle bounces lose speed with friction.
- **Throw tracking**: On-screen counts for each player.
- **Winner screen**: Shows both throw counts and declares the winner.