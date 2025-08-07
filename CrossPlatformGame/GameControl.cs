using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace CrossPlatformGame;

// A custom control implementing the same gameplay for macOS/Windows using Avalonia
public class GameControl : Control
{
    // Game objects
    private Point ballPosition;
    private Vector ballVelocity;
    private Point dragStart;
    private Point dragEnd;
    private bool isDragging = false;
    private bool isLaunched = false;

    // Players
    private bool isGameStarted = false;
    private bool isGameCompleted = false;
    private bool isShowingWinner = false;
    private bool isPlayerOneTurn = true;
    private int playerOneThrows = 0;
    private int playerTwoThrows = 0;
    private const int ThrowsPerPlayer = 5; // fixed throws per player
    private double playerOneProgress = 0.0; // percent cleared after session
    private double playerTwoProgress = 0.0;

    // Dirt grid (larger cell for faster runs)
    private const int GridCellSize = 24;
    private int gridCols;
    private int gridRows;
    private bool[,]? dirtGrid;
    private int remainingDirtCells;

    // Obstacles
    private readonly List<Rect> obstacles = new();
    private readonly Random rng = new();

    // Settings
    private const int BallRadius = 18;
    private const double BounceLoss = 0.8;
    private const double FrictionFactor = 0.985;
    private const double FixedLaunchSpeed = 24;
    private const int MaxDragDistance = 100;

    // Animation timer
    private readonly DispatcherTimer timer;
    private Point lastBallPosition;

    public GameControl()
    {
        Focusable = true;
        // Transparent background for input

        timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        timer.Tick += (_, _) => { Update(); InvalidateVisual(); };
        timer.Start();

        PointerPressed += OnPointerPressed;
        PointerMoved += OnPointerMoved;
        PointerReleased += OnPointerReleased;
    }

    // New: configure player display names
    private string playerOneName = "Player 1";
    private string playerTwoName = "Player 2";
    public void SetPlayerNames(string p1, string p2)
    {
        playerOneName = p1;
        playerTwoName = p2;
    }
    public void BeginGame()
    {
        StartGame();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        return base.MeasureOverride(availableSize);
    }

    private void StartGame()
    {
        isGameStarted = true;
        isGameCompleted = false;
        isShowingWinner = false;
        isPlayerOneTurn = true;
        playerOneThrows = 0;
        playerTwoThrows = 0;
        playerOneProgress = 0.0;
        playerTwoProgress = 0.0;
        ResetBall();
        InitializeDirtLayer();
        GenerateObstacles();
    }

    private void StartNextTurn()
    {
        if (isPlayerOneTurn)
        {
            isPlayerOneTurn = false;
        }
        else
        {
            isGameCompleted = true;
            isShowingWinner = true;
        }
        ResetBall();
        InitializeDirtLayer();
        GenerateObstacles();
    }

    private void ResetBall()
    {
        var size = Bounds.Size;
        ballPosition = new Point(size.Width / 2, size.Height / 2);
        ballVelocity = new Vector(0, 0);
        isLaunched = false;
        isDragging = false;
        lastBallPosition = ballPosition;
    }

    private void InitializeDirtLayer()
    {
        var size = Bounds.Size;
        gridCols = Math.Max(1, (int)(size.Width / GridCellSize));
        gridRows = Math.Max(1, (int)(size.Height / GridCellSize));
        dirtGrid = new bool[gridRows, gridCols];
        for (int r = 0; r < gridRows; r++)
            for (int c = 0; c < gridCols; c++)
                dirtGrid[r, c] = true;
        remainingDirtCells = gridRows * gridCols;

        // Dirt bitmap removed; dirt is rendered per-cell for portability
    }

    private void GenerateObstacles()
    {
        obstacles.Clear();
        var size = Bounds.Size;
        Rect playArea = new Rect(60, 60, Math.Max(1, size.Width - 120), Math.Max(1, size.Height - 120));
        Point startPos = new Point(size.Width / 2, size.Height / 2);
        int remaining = 3;
        int attempts = 0;
        while (remaining > 0 && attempts < 200)
        {
            attempts++;
            double w = rng.Next(60, 120);
            double h = rng.Next(50, 110);
            double x = playArea.X + rng.Next(0, Math.Max(1, (int)(playArea.Width - w)));
            double y = playArea.Y + rng.Next(0, Math.Max(1, (int)(playArea.Height - h)));
            Rect r = new Rect(x, y, w, h);
            if (Distance(new Point(x + w / 2, y + h / 2), startPos) < 160) continue;
            bool overlaps = false;
            foreach (var ex in obstacles)
            {
                var inflated = ex.Inflate(20);
                if (inflated.Intersects(r)) { overlaps = true; break; }
            }
            if (overlaps) continue;
            if (w < 40 || h < 40) continue;
            obstacles.Add(r);
            remaining--;
        }
    }

    private static double Distance(Point a, Point b)
    {
        double dx = a.X - b.X, dy = a.Y - b.Y; return Math.Sqrt(dx * dx + dy * dy);
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var p = e.GetPosition(this);
        if (!isGameStarted) return; // Start is controlled by window overlay
        if (isShowingWinner)
        {
            var rect = new Rect(300, 400, 200, 50);
            if (rect.Contains(p)) StartGame();
            return;
        }
        if (Distance(p, ballPosition) <= BallRadius)
        {
            isDragging = true;
            dragStart = ballPosition;
            dragEnd = p;
        }
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (!isGameStarted || isShowingWinner) return;
        if (!isDragging) return;
        var p = e.GetPosition(this);
        double dx = p.X - dragStart.X; double dy = p.Y - dragStart.Y;
        double dist = Math.Sqrt(dx * dx + dy * dy);
        if (dist > MaxDragDistance)
        {
            double angle = Math.Atan2(dy, dx);
            dragEnd = new Point(dragStart.X + Math.Cos(angle) * MaxDragDistance,
                                dragStart.Y + Math.Sin(angle) * MaxDragDistance);
        }
        else dragEnd = p;
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!isGameStarted || isShowingWinner) return;
        if (!isDragging) return;
        isDragging = false;
        var p = e.GetPosition(this);
        dragEnd = p;
        double dx = dragStart.X - dragEnd.X;
        double dy = dragStart.Y - dragEnd.Y;
        double len = Math.Sqrt(dx * dx + dy * dy);
        if (len > 0.001)
        {
            double nx = dx / len, ny = dy / len;
            ballVelocity = new Vector(nx * FixedLaunchSpeed, ny * FixedLaunchSpeed);
            isLaunched = true;
            if (isPlayerOneTurn) playerOneThrows++; else playerTwoThrows++;
        }
    }

    private void Update()
    {
        if (!isLaunched)
        {
            // If the ball has stopped, check if the player's session should end
            if (isGameStarted && !isShowingWinner)
            {
                bool outOfThrows = isPlayerOneTurn ? (playerOneThrows >= ThrowsPerPlayer) : (playerTwoThrows >= ThrowsPerPlayer);
                bool fullyCleared = remainingDirtCells == 0;
                if (outOfThrows || fullyCleared)
                {
                    double progress = ComputeProgressPercent();
                    if (isPlayerOneTurn) playerOneProgress = progress; else playerTwoProgress = progress;
                    if (isPlayerOneTurn) { StartNextTurn(); }
                    else { isGameCompleted = true; isShowingWinner = true; }
                }
            }
            return;
        }

        const int steps = 4;
        for (int i = 0; i < steps; i++)
        {
            var next = new Point(ballPosition.X + ballVelocity.X / steps,
                                  ballPosition.Y + ballVelocity.Y / steps);

            // Walls
            if (next.X - BallRadius <= 0 || next.X + BallRadius >= Bounds.Width)
            {
                ballVelocity = new Vector(-ballVelocity.X * BounceLoss, ballVelocity.Y);
                next = new Point(Math.Clamp(next.X, BallRadius, Bounds.Width - BallRadius), next.Y);
            }
            if (next.Y - BallRadius <= 0 || next.Y + BallRadius >= Bounds.Height)
            {
                ballVelocity = new Vector(ballVelocity.X, -ballVelocity.Y * BounceLoss);
                next = new Point(next.X, Math.Clamp(next.Y, BallRadius, Bounds.Height - BallRadius));
            }

            // Obstacles
            foreach (var rect in obstacles)
            {
                // Circle-rectangle collision resolution (prevents getting stuck)
                double closestX = Math.Clamp(next.X, rect.Left, rect.Right);
                double closestY = Math.Clamp(next.Y, rect.Top, rect.Bottom);

                double dx = next.X - closestX;
                double dy = next.Y - closestY;
                double distSq = dx * dx + dy * dy;
                double radius = BallRadius;
                if (distSq < radius * radius)
                {
                    double nx, ny;
                    if (distSq <= 1e-6)
                    {
                        // Center is inside rectangle center; choose normal by minimal penetration axis
                        double leftPen = Math.Abs(next.X - rect.Left);
                        double rightPen = Math.Abs(rect.Right - next.X);
                        double topPen = Math.Abs(next.Y - rect.Top);
                        double bottomPen = Math.Abs(rect.Bottom - next.Y);
                        double minPen = Math.Min(Math.Min(leftPen, rightPen), Math.Min(topPen, bottomPen));
                        if (minPen == leftPen) { nx = -1; ny = 0; closestX = rect.Left; }
                        else if (minPen == rightPen) { nx = 1; ny = 0; closestX = rect.Right; }
                        else if (minPen == topPen) { nx = 0; ny = -1; closestY = rect.Top; }
                        else { nx = 0; ny = 1; closestY = rect.Bottom; }
                    }
                    else
                    {
                        double len = Math.Sqrt(distSq);
                        nx = dx / len; ny = dy / len;
                    }

                    // Reposition the center just outside the rectangle along the collision normal
                    next = new Point(closestX + nx * (radius + 0.5), closestY + ny * (radius + 0.5));

                    // Reflect velocity about the normal with energy loss
                    double dot = ballVelocity.X * nx + ballVelocity.Y * ny;
                    ballVelocity = new Vector(
                        ballVelocity.X - 2 * dot * nx,
                        ballVelocity.Y - 2 * dot * ny
                    );
                    ballVelocity *= BounceLoss;
                }
            }

            // Clear dirt along the path between last and next to avoid gaps
            ClearDirtAt((int)lastBallPosition.X, (int)lastBallPosition.Y, BallRadius);
            // midpoints for wider sweep
            var mid1 = new Point((lastBallPosition.X * 2 + next.X) / 3, (lastBallPosition.Y * 2 + next.Y) / 3);
            var mid2 = new Point((lastBallPosition.X + next.X * 2) / 3, (lastBallPosition.Y + next.Y * 2) / 3);
            ClearDirtAt((int)mid1.X, (int)mid1.Y, BallRadius);
            ClearDirtAt((int)mid2.X, (int)mid2.Y, BallRadius);
            ClearDirtAt((int)next.X, (int)next.Y, BallRadius);

            ballPosition = next;
            lastBallPosition = ballPosition;
        }

        ballVelocity *= FrictionFactor;
        if (Math.Abs(ballVelocity.X) < 0.05 && Math.Abs(ballVelocity.Y) < 0.05)
        {
            ballVelocity = default;
            isLaunched = false;
        }

        // progress-based end of session handled above when ball stops
    }

    private void ClearDirtAt(int cx, int cy, int radius)
    {
        if (dirtGrid == null) return;

        int effectiveRadius = (int)(radius * 2.2); // much larger radius to target ~5-7 throws
        int minCol = Math.Max(0, (cx - effectiveRadius) / GridCellSize);
        int maxCol = Math.Min(gridCols - 1, (cx + effectiveRadius) / GridCellSize);
        int minRow = Math.Max(0, (cy - effectiveRadius) / GridCellSize);
        int maxRow = Math.Min(gridRows - 1, (cy + effectiveRadius) / GridCellSize);
        int r2 = effectiveRadius * effectiveRadius;
        for (int r = minRow; r <= maxRow; r++)
            for (int c = minCol; c <= maxCol; c++)
            {
                if (dirtGrid[r, c])
                {
                    int cellX = c * GridCellSize + GridCellSize / 2;
                    int cellY = r * GridCellSize + GridCellSize / 2;
                    int dx = cellX - cx, dy = cellY - cy;
                    if (dx * dx + dy * dy <= r2)
                    {
                        dirtGrid[r, c] = false; remainingDirtCells--;
                    }
                }
            }

        // Visuals are handled in Render by skipping cleared cells
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var size = Bounds.Size;
        // Background
        var bg = new LinearGradientBrush
        {
            GradientStops = new GradientStops
            {
                new GradientStop(Colors.MidnightBlue, 0),
                new GradientStop(Colors.DarkSlateBlue, 1)
            }
        };
        context.FillRectangle(bg, new Rect(0, 0, size.Width, size.Height));

        if (!isGameStarted) return; // Window overlay handles start screen
        if (isShowingWinner)
        {
            DrawWinnerScreen(context);
            return;
        }

        DrawObstacles(context);
        DrawDirt(context);
        DrawBall(context);
        if (isDragging) DrawTrajectory(context);
        DrawHud(context);
    }

    private void DrawDirt(DrawingContext ctx)
    {
        if (dirtGrid == null) return;
        var dirtBrush = new SolidColorBrush(Color.FromArgb(200, 139, 69, 19));
        for (int r = 0; r < gridRows; r++)
        {
            for (int c = 0; c < gridCols; c++)
            {
                if (!dirtGrid[r, c]) continue;
                double x = c * GridCellSize;
                double y = r * GridCellSize;
                ctx.FillRectangle(dirtBrush, new Rect(x, y, GridCellSize, GridCellSize));
            }
        }
    }

    private void DrawObstacles(DrawingContext ctx)
    {
        var brush = new SolidColorBrush(Color.FromArgb(220, 80, 80, 80));
        var pen = new Pen(Brushes.White, 2);
        foreach (var r in obstacles)
        {
            ctx.FillRectangle(brush, r);
            ctx.DrawRectangle(pen, r);
        }
    }

    private void DrawBall(DrawingContext ctx)
    {
        var bx = ballPosition.X; var by = ballPosition.Y;
        var gradient = new RadialGradientBrush
        {
            Center = new RelativePoint(0.4, 0.4, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop(Colors.Red, 0),
                new GradientStop(Colors.DarkRed, 1)
            }
        };
        var ballRect = new Rect(bx - BallRadius, by - BallRadius, BallRadius * 2, BallRadius * 2);
        var ballGeom = new EllipseGeometry(ballRect);
        ctx.DrawGeometry(gradient, null, ballGeom);
        ctx.DrawGeometry(null, new Pen(Brushes.White, 2), ballGeom);
    }

    private void DrawTrajectory(DrawingContext ctx)
    {
        var pen = new Pen(Brushes.White, 2) { DashStyle = DashStyle.Dash };
        ctx.DrawLine(pen, dragStart, dragEnd);
        var circlePen = new Pen(Brushes.Orange, 1) { DashStyle = DashStyle.Dot };
        var limitRect = new Rect(dragStart.X - MaxDragDistance, dragStart.Y - MaxDragDistance, MaxDragDistance * 2, MaxDragDistance * 2);
        ctx.DrawGeometry(null, circlePen, new EllipseGeometry(limitRect));
    }

    private void DrawHud(DrawingContext ctx)
    {
        var typeface = new Typeface("Arial");
        var turnText = isPlayerOneTurn ? playerOneName : playerTwoName;
        var throwsUsed = isPlayerOneTurn ? playerOneThrows : playerTwoThrows;
        var throwsText = $"Turn: {turnText}   Throws: {throwsUsed}/{ThrowsPerPlayer}";
        var progressText = $"Progress: {ComputeProgressPercent():F0}%";
        DrawText(ctx, throwsText, 10, 10, typeface);
        DrawText(ctx, progressText, 10, 35, typeface);
        // Progress bar
        double barX = 10, barY = 58, barW = Math.Max(200, Bounds.Width * 0.25), barH = 12;
        ctx.DrawRectangle(new Pen(Brushes.White, 1), new Rect(barX, barY, barW, barH));
        var fillW = barW * ComputeProgressPercent() / 100.0;
        ctx.FillRectangle(new SolidColorBrush(Color.FromRgb(76, 175, 80)), new Rect(barX + 1, barY + 1, Math.Max(0, fillW - 2), barH - 2));
        DrawText(ctx, "Drag and release to throw.", 10, Bounds.Height - 28, typeface);
    }

    // Start screen is handled by the window overlay

    private void DrawWinnerScreen(DrawingContext ctx)
    {
        var typeface = new Typeface("Arial");
        DrawCenteredText(ctx, "ROUND COMPLETE", 80, 20, typeface, Brushes.White);
        string result;
        if (Math.Abs(playerOneProgress - playerTwoProgress) < 0.5)
            result = $"{playerOneName}: {playerOneProgress:F0}% vs {playerTwoName}: {playerTwoProgress:F0}% — It's a tie!";
        else if (playerOneProgress > playerTwoProgress)
            result = $"{playerOneName}: {playerOneProgress:F0}% vs {playerTwoName}: {playerTwoProgress:F0}% — {playerOneName} wins!";
        else
            result = $"{playerOneName}: {playerOneProgress:F0}% vs {playerTwoName}: {playerTwoProgress:F0}% — {playerTwoName} wins!";
        DrawCenteredText(ctx, result, 140, 16, typeface, Brushes.Yellow);
        var playAgainRect = new Rect(300, 400, 200, 50);
        ctx.FillRectangle(Brushes.LimeGreen, playAgainRect);
        ctx.DrawRectangle(new Pen(Brushes.White, 2), playAgainRect);
        DrawCenteredText(ctx, "PLAY AGAIN", 412, 16, typeface, Brushes.Black);
    }

    private void DrawText(DrawingContext ctx, string text, double x, double y, Typeface typeface)
    {
        var ft = new FormattedText(text, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 12, Brushes.White);
        ctx.DrawText(ft, new Point(x, y));
    }

    private void DrawCenteredText(DrawingContext ctx, string text, double y, double fontSize, Typeface typeface, IBrush brush)
    {
        var ft = new FormattedText(text, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, fontSize, brush);
        double x = Math.Max(0, (Bounds.Width - ft.Width) / 2);
        ctx.DrawText(ft, new Point(x, y));
    }

    private double ComputeProgressPercent()
    {
        if (dirtGrid == null || gridRows == 0 || gridCols == 0) return 0;
        int total = gridRows * gridCols;
        int cleared = total - remainingDirtCells;
        return Math.Clamp(cleared * 100.0 / Math.Max(1, total), 0, 100);
    }
}


