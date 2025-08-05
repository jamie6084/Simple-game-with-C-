# Slingshot Reaction Game

A simple 2D Windows Forms game built with C# where you test your reaction time by launching a ball at targets.

## Game Features

- **Red Ball**: Starts in the center of the screen
- **Slingshot Mechanics**: Click and drag the ball backward to launch it
- **Green Targets**: Randomly placed targets to hit
- **Reaction Time Tracking**: Measures and displays your reaction time
- **Best Time Tracking**: Keeps track of your fastest hit
- **Physics**: Realistic ball physics with gravity and friction
- **Wall Bouncing**: Ball bounces off the screen boundaries

## How to Play

1. **Launch the Ball**: Click and drag the red ball backward (like a slingshot)
2. **Aim at Target**: The ball will launch in the opposite direction of your drag
3. **Hit the Target**: Try to hit the green target with the ball
4. **Track Your Time**: Your reaction time is measured from launch to hit
5. **Beat Your Best**: Try to improve your fastest time!

## Controls

- **Mouse Click + Drag**: Grab and pull the ball to launch it
- **Mouse Release**: Launch the ball in the opposite direction

## Building and Running

### Prerequisites
- .NET 6.0 SDK or later
- Windows operating system

### Build and Run
1. Open a terminal in the project directory
2. Run: `dotnet build`
3. Run: `dotnet run`

Or simply double-click the `.exe` file after building.

## Game Mechanics

- **Ball Physics**: The ball is affected by gravity and friction
- **Collision Detection**: Precise collision detection between ball and targets
- **Auto-Reset**: Ball automatically resets when it stops moving or hits a target
- **New Targets**: A new target appears at a random location after each hit

## Code Structure

- `Program.cs`: Application entry point
- `GameForm.cs`: Main game logic and rendering
- `GameForm.Designer.cs`: Windows Forms designer code
- `SlingshotGame.csproj`: Project configuration

The code is written to be beginner-friendly with clear comments and simple game mechanics. 