using System.Drawing.Drawing2D;

namespace SlingshotGame;

public partial class GameForm : Form
{
    // Game objects
    private PointF ballPosition;
    private PointF ballVelocity;
    private Point dragStart;
    private Point dragEnd;
    private bool isDragging = false;
    private bool isLaunched = false;

    // Two-player turn state and throws
    private bool isGameStarted = false;
    private bool isGameCompleted = false;
    private bool isShowingWinner = false;
    private bool isPlayerOneTurn = true;
    private bool playerOneFinished = false;
    private bool playerTwoFinished = false;
    private int playerOneThrows = 0;
    private int playerTwoThrows = 0;

    // Dirt layer (grid for progress, bitmap for visuals)
    private const int GridCellSize = 8; // pixels per cell
    private int gridCols;
    private int gridRows;
    private bool[,]? dirtGrid;
    private int remainingDirtCells;
    private Bitmap? dirtBitmap;

    // Obstacles
    private List<Rectangle> obstacles = new List<Rectangle>();
    private readonly Random rng = new Random();

    // Animated background
    private float backgroundOffset = 0f;
    private float colorHue = 0f;

    // Game settings
    private const int BallRadius = 15;
    private const float BounceLoss = 0.8f; // energy loss on bounce
    private const float FrictionFactor = 0.985f; // speed damping each tick
    private const int FixedLaunchSpeed = 18; // fixed speed regardless of drag distance
    private const int MaxDragDistance = 100; // only for UI/aiming

    // Timer
    private System.Windows.Forms.Timer? restartTimer = null;

    public GameForm()
    {
        InitializeComponent();
        InitializeGame();
    }

    private void InitializeGame()
    {
        // Set form properties
        this.Text = "Slingshot Dirt Duel";
        this.Size = new Size(800, 600);
        this.DoubleBuffered = true;
        this.BackColor = Color.Black;

        // Initialize game state
        isGameStarted = false;
        isGameCompleted = false;
        isShowingWinner = false;
        isPlayerOneTurn = true;
        playerOneFinished = false;
        playerTwoFinished = false;
        playerOneThrows = 0;
        playerTwoThrows = 0;

        // Initialize ball position (center of screen)
        ResetBall();

        // Set up event handlers
        this.MouseDown += GameForm_MouseDown;
        this.MouseMove += GameForm_MouseMove;
        this.MouseUp += GameForm_MouseUp;
        this.Paint += GameForm_Paint;

        // Start game timer
        System.Windows.Forms.Timer gameTimer = new System.Windows.Forms.Timer();
        gameTimer.Interval = 16; // ~60 FPS
        gameTimer.Tick += GameTimer_Tick;
        gameTimer.Start();
    }

    private void ResetBall()
    {
        ballPosition = new PointF(this.ClientSize.Width / 2f, this.ClientSize.Height / 2f);
        ballVelocity = new PointF(0, 0);
        isLaunched = false;
        isDragging = false;
    }

    private void StartGame()
    {
        // Start a new two-player match
        isGameStarted = true;
        isGameCompleted = false;
        isShowingWinner = false;
        isPlayerOneTurn = true;
        playerOneFinished = false;
        playerTwoFinished = false;
        playerOneThrows = 0;
        playerTwoThrows = 0;
        this.Text = "Slingshot Dirt Duel - Player 1";

        ResetBall();
        InitializeDirtLayer();
        GenerateObstacles();
    }

    private void StartNextTurn()
    {
        // Switch turns or finish game
        if (isPlayerOneTurn)
        {
            isPlayerOneTurn = false;
            this.Text = "Slingshot Dirt Duel - Player 2";
        }
        else
        {
            // Both players finished
            isGameCompleted = true;
            isShowingWinner = true;
        }

        ResetBall();
        InitializeDirtLayer();
        GenerateObstacles();
    }

    // Major addition: Dirt grid for progress tracking and a bitmap mask for visuals
    private void InitializeDirtLayer()
    {
        gridCols = Math.Max(1, this.ClientSize.Width / GridCellSize);
        gridRows = Math.Max(1, this.ClientSize.Height / GridCellSize);
        dirtGrid = new bool[gridRows, gridCols];
        for (int r = 0; r < gridRows; r++)
        {
            for (int c = 0; c < gridCols; c++)
            {
                dirtGrid[r, c] = true;
            }
        }
        remainingDirtCells = gridRows * gridCols;

        dirtBitmap?.Dispose();
        dirtBitmap = new Bitmap(this.ClientSize.Width, this.ClientSize.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(dirtBitmap))
        {
            g.Clear(Color.Transparent);
            using (SolidBrush dirtBrush = new SolidBrush(Color.FromArgb(200, 139, 69, 19))) // semi-transparent brown
            {
                g.FillRectangle(dirtBrush, 0, 0, dirtBitmap.Width, dirtBitmap.Height);
            }
        }
    }

    // Major addition: Random rectangular obstacles each turn
    private void GenerateObstacles()
    {
        obstacles.Clear();
        int obstacleCount = 6; // reasonable number
        int attempts = 0;
        int maxAttempts = 200;
        Rectangle playArea = new Rectangle(20, 20, this.ClientSize.Width - 40, this.ClientSize.Height - 40);
        PointF startPos = new PointF(this.ClientSize.Width / 2f, this.ClientSize.Height / 2f);

        while (obstacleCount > 0 && attempts < maxAttempts)
        {
            attempts++;
            int w = rng.Next(50, 110);
            int h = rng.Next(40, 100);
            int x = rng.Next(playArea.Left, Math.Max(playArea.Left, playArea.Right - w));
            int y = rng.Next(playArea.Top, Math.Max(playArea.Top, playArea.Bottom - h));
            Rectangle rect = new Rectangle(x, y, w, h);

            // Keep spacing from start position and walls (no overlap, no touching)
            if (Distance(new PointF(x + w / 2f, y + h / 2f), startPos) < 120f) continue;

            bool overlaps = false;
            foreach (var existing in obstacles)
            {
                Rectangle inflated = existing;
                inflated.Inflate(10, 10); // spacing between obstacles
                if (inflated.IntersectsWith(rect)) { overlaps = true; break; }
            }
            if (overlaps) continue;

            obstacles.Add(rect);
            obstacleCount--;
        }
    }

    private static float Distance(PointF a, PointF b)
    {
        float dx = a.X - b.X;
        float dy = a.Y - b.Y;
        return (float)Math.Sqrt(dx * dx + dy * dy);
    }

    private void GameForm_MouseDown(object? sender, MouseEventArgs e)
    {
        if (!isGameStarted)
        {
            // Check if clicking on start button
            Rectangle startButton = new Rectangle(300, 250, 200, 50);
            if (startButton.Contains(e.Location))
            {
                StartGame();
                return;
            }
            return;
        }

        if (isShowingWinner)
        {
            // Check if clicking on play again button
            Rectangle playAgainButton = new Rectangle(300, 400, 200, 50);
            if (playAgainButton.Contains(e.Location))
            {
                StartGame();
                return;
            }
            return;
        }

        // Check if click is near the ball center
        int distance = (int)Math.Sqrt(
            Math.Pow(e.X - ballPosition.X, 2) +
            Math.Pow(e.Y - ballPosition.Y, 2)
        );

        if (distance <= BallRadius)
        {
            isDragging = true;
            dragStart = new Point((int)ballPosition.X, (int)ballPosition.Y); // Start drag from ball center
            dragEnd = e.Location;
        }
    }

    private void GameForm_MouseMove(object? sender, MouseEventArgs e)
    {
        if (!isGameStarted || isShowingWinner) return;

        if (isDragging)
        {
            // Calculate distance from drag start and clamp for UI
            int dragDistance = (int)Math.Sqrt(
                Math.Pow(e.X - dragStart.X, 2) +
                Math.Pow(e.Y - dragStart.Y, 2)
            );

            if (dragDistance > MaxDragDistance)
            {
                double angle = Math.Atan2(e.Y - dragStart.Y, e.X - dragStart.X);
                dragEnd = new Point(
                    dragStart.X + (int)(MaxDragDistance * Math.Cos(angle)),
                    dragStart.Y + (int)(MaxDragDistance * Math.Sin(angle))
                );
            }
            else
            {
                dragEnd = e.Location;
            }

            this.Invalidate();
        }
    }

    private void GameForm_MouseUp(object? sender, MouseEventArgs e)
    {
        if (!isGameStarted || isShowingWinner) return;

        if (isDragging)
        {
            isDragging = false;
            // Fixed-speed launch in the opposite direction of the drag
            float dx = dragStart.X - dragEnd.X;
            float dy = dragStart.Y - dragEnd.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len > 0.0001f)
            {
                float nx = dx / len;
                float ny = dy / len;
                ballVelocity = new PointF(nx * FixedLaunchSpeed, ny * FixedLaunchSpeed);
                isLaunched = true;

                if (isPlayerOneTurn) playerOneThrows++;
                else playerTwoThrows++;
            }
            this.Invalidate();
        }
    }

    private void GameTimer_Tick(object? sender, EventArgs e)
    {
        // Update animated background
        backgroundOffset += 0.5f;
        if (backgroundOffset > 100) backgroundOffset = 0;

        // Update shifting colors
        colorHue += 0.5f;
        if (colorHue > 360) colorHue = 0;

        if (isLaunched)
        {
            // Update ball physics with smaller steps for better collision detection
            const int physicsSteps = 4;
            for (int step = 0; step < physicsSteps; step++)
            {
                PointF nextPosition = new PointF(
                    ballPosition.X + ballVelocity.X / physicsSteps,
                    ballPosition.Y + ballVelocity.Y / physicsSteps
                );

                // Wall collisions
                if (nextPosition.X - BallRadius <= 0 || nextPosition.X + BallRadius >= this.ClientSize.Width)
                {
                    ballVelocity.X = -ballVelocity.X * BounceLoss;
                    nextPosition.X = Math.Max(BallRadius, Math.Min(this.ClientSize.Width - BallRadius, nextPosition.X));
                }
                if (nextPosition.Y - BallRadius <= 0 || nextPosition.Y + BallRadius >= this.ClientSize.Height)
                {
                    ballVelocity.Y = -ballVelocity.Y * BounceLoss;
                    nextPosition.Y = Math.Max(BallRadius, Math.Min(this.ClientSize.Height - BallRadius, nextPosition.Y));
                }

                // Obstacle collisions
                for (int i = 0; i < obstacles.Count; i++)
                {
                    Rectangle inflated = obstacles[i];
                    inflated.Inflate(BallRadius, BallRadius);
                    if (inflated.Contains((int)nextPosition.X, (int)nextPosition.Y))
                    {
                        int distLeft = Math.Abs((int)nextPosition.X - inflated.Left);
                        int distRight = Math.Abs(inflated.Right - (int)nextPosition.X);
                        int distTop = Math.Abs((int)nextPosition.Y - inflated.Top);
                        int distBottom = Math.Abs(inflated.Bottom - (int)nextPosition.Y);

                        int minX = Math.Min(distLeft, distRight);
                        int minY = Math.Min(distTop, distBottom);
                        if (minX < minY)
                        {
                            // Horizontal collision
                            ballVelocity.X = -ballVelocity.X * BounceLoss;
                            if (distLeft < distRight) nextPosition.X = inflated.Left + 1;
                            else nextPosition.X = inflated.Right - 1;
                        }
                        else
                        {
                            // Vertical collision
                            ballVelocity.Y = -ballVelocity.Y * BounceLoss;
                            if (distTop < distBottom) nextPosition.Y = inflated.Top + 1;
                            else nextPosition.Y = inflated.Bottom - 1;
                        }
                    }
                }

                // Update position
                ballPosition = nextPosition;

                // Clear dirt at the current position
                ClearDirtAt((int)ballPosition.X, (int)ballPosition.Y, BallRadius);
            }

            // Apply friction after physics steps
            ballVelocity.X *= FrictionFactor;
            ballVelocity.Y *= FrictionFactor;

            // Stop ball if it's moving very slowly
            if (Math.Abs(ballVelocity.X) < 0.05f && Math.Abs(ballVelocity.Y) < 0.05f)
            {
                ballVelocity = new PointF(0, 0);
                isLaunched = false;
            }
        }

        // Check win condition for current player
        if (isGameStarted && !isShowingWinner && remainingDirtCells == 0)
        {
            if (isPlayerOneTurn)
            {
                playerOneFinished = true;
            }
            else
            {
                playerTwoFinished = true;
            }

            if (playerOneFinished && playerTwoFinished)
            {
                isGameCompleted = true;
                isShowingWinner = true;
            }
            else
            {
                StartNextTurn();
            }
        }

        this.Invalidate();
    }

    private void ClearDirtAt(int centerX, int centerY, int radius)
    {
        if (dirtGrid == null || dirtBitmap == null) return;

        // Update progress grid
        int minCol = Math.Max(0, (centerX - radius) / GridCellSize);
        int maxCol = Math.Min(gridCols - 1, (centerX + radius) / GridCellSize);
        int minRow = Math.Max(0, (centerY - radius) / GridCellSize);
        int maxRow = Math.Min(gridRows - 1, (centerY + radius) / GridCellSize);

        int r2 = radius * radius;
        for (int r = minRow; r <= maxRow; r++)
        {
            for (int c = minCol; c <= maxCol; c++)
            {
                if (dirtGrid[r, c])
                {
                    // Cell center
                    int cellCenterX = c * GridCellSize + GridCellSize / 2;
                    int cellCenterY = r * GridCellSize + GridCellSize / 2;
                    int dx = cellCenterX - centerX;
                    int dy = cellCenterY - centerY;
                    if (dx * dx + dy * dy <= r2)
                    {
                        dirtGrid[r, c] = false;
                        remainingDirtCells--;
                    }
                }
            }
        }

        // Update visuals by erasing a transparent circle in the dirt bitmap
        using (Graphics g = Graphics.FromImage(dirtBitmap))
        using (SolidBrush eraseBrush = new SolidBrush(Color.FromArgb(0, 0, 0, 0)))
        {
            g.CompositingMode = CompositingMode.SourceCopy;
            g.FillEllipse(eraseBrush, centerX - radius, centerY - radius, radius * 2, radius * 2);
            g.CompositingMode = CompositingMode.SourceOver;
        }
    }

    private void GameForm_Paint(object? sender, PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // Draw modern shifting background
        DrawModernBackground(g);

        if (!isGameStarted)
        {
            DrawStartScreen(g);
            return;
        }

        if (isShowingWinner)
        {
            DrawWinnerScreen(g);
            return;
        }

        // Draw obstacles beneath dirt
        DrawObstacles(g);

        // Draw dirt mask on top of background/obstacles
        if (dirtBitmap != null)
        {
            g.DrawImage(dirtBitmap, 0, 0);
        }

        // Draw ball with gradient and effects
        DrawBall(g);

        // Draw trajectory line when dragging
        if (isDragging)
        {
            DrawTrajectory(g);
        }

        // Draw UI text
        DrawStatus(g);
    }

    private void DrawModernBackground(Graphics g)
    {
        int width = this.ClientSize.Width;
        int height = this.ClientSize.Height;

        // Create shifting color gradient background
        Color color1 = ColorFromHue(colorHue);
        Color color2 = ColorFromHue(colorHue + 60);
        Color color3 = ColorFromHue(colorHue + 120);

        using (LinearGradientBrush backgroundBrush = new LinearGradientBrush(
            new Point(0, 0),
            new Point(width, height),
            color1,
            color2))
        {
            g.FillRectangle(backgroundBrush, 0, 0, width, height);
        }

        // Add subtle animated circles for modern effect
        for (int i = 0; i < 8; i++)
        {
            float angle = (backgroundOffset + i * 45) * (float)Math.PI / 180f;
            int x = (int)(width / 2 + Math.Cos(angle) * 200);
            int y = (int)(height / 2 + Math.Sin(angle) * 150);
            int size = 50 + (int)(Math.Sin(backgroundOffset * 0.1f + i) * 20);

            using (SolidBrush circleBrush = new SolidBrush(Color.FromArgb(30, color3)))
            {
                g.FillEllipse(circleBrush, x - size / 2, y - size / 2, size, size);
            }
        }
    }

    private Color ColorFromHue(float hue)
    {
        // Convert HSV to RGB for smooth color transitions
        float h = hue / 60f;
        float c = 0.3f; // Saturation
        float x = c * (1 - Math.Abs(h % 2 - 1));
        float m = 0.1f; // Value offset for darker colors

        float r, g, b;
        if (h < 1) { r = c; g = x; b = 0; }
        else if (h < 2) { r = x; g = c; b = 0; }
        else if (h < 3) { r = 0; g = c; b = x; }
        else if (h < 4) { r = 0; g = x; b = c; }
        else if (h < 5) { r = x; g = 0; b = c; }
        else { r = c; g = 0; b = x; }

        return Color.FromArgb(
            (int)((r + m) * 255),
            (int)((g + m) * 255),
            (int)((b + m) * 255));
    }

    private void DrawObstacles(Graphics g)
    {
        using (SolidBrush brush = new SolidBrush(Color.FromArgb(220, 80, 80, 80)))
        using (Pen border = new Pen(Color.White, 2))
        {
            foreach (var rect in obstacles)
            {
                g.FillRectangle(brush, rect);
                g.DrawRectangle(border, rect);
            }
        }
    }

    private void DrawBall(Graphics g)
    {
        int bx = (int)ballPosition.X;
        int by = (int)ballPosition.Y;

        using (LinearGradientBrush ballBrush = new LinearGradientBrush(
            new Point(bx - BallRadius, by - BallRadius),
            new Point(bx + BallRadius, by + BallRadius),
            Color.Red,
            Color.DarkRed))
        {
            g.FillEllipse(ballBrush,
                bx - BallRadius,
                by - BallRadius,
                BallRadius * 2,
                BallRadius * 2);
        }

        using (SolidBrush highlightBrush = new SolidBrush(Color.FromArgb(150, Color.White)))
        {
            g.FillEllipse(highlightBrush,
                bx - BallRadius + 3,
                by - BallRadius + 3,
                BallRadius - 3,
                BallRadius - 3);
        }

        using (Pen ballPen = new Pen(Color.White, 2))
        {
            g.DrawEllipse(ballPen,
                bx - BallRadius,
                by - BallRadius,
                BallRadius * 2,
                BallRadius * 2);
        }

        if (isLaunched)
        {
            using (Pen glowPen = new Pen(Color.FromArgb(50, Color.Orange), 8))
            {
                g.DrawEllipse(glowPen,
                    bx - BallRadius - 2,
                    by - BallRadius - 2,
                    BallRadius * 2 + 4,
                    BallRadius * 2 + 4);
            }
        }
    }

    private void DrawTrajectory(Graphics g)
    {
        // Draw the slingshot line
        using (Pen slingshotPen = new Pen(Color.White, 3))
        {
            slingshotPen.DashStyle = DashStyle.Dash;
            g.DrawLine(slingshotPen, dragStart, dragEnd);
        }

        // Draw drag limit circle
        using (Pen limitPen = new Pen(Color.FromArgb(100, Color.Orange), 1))
        {
            limitPen.DashStyle = DashStyle.Dot;
            g.DrawEllipse(limitPen,
                dragStart.X - MaxDragDistance,
                dragStart.Y - MaxDragDistance,
                MaxDragDistance * 2,
                MaxDragDistance * 2);
        }
    }

    private void DrawStartScreen(Graphics g)
    {
        using (Font titleFont = new Font("Arial", 24, FontStyle.Bold))
        using (Font buttonFont = new Font("Arial", 16, FontStyle.Bold))
        using (Brush titleBrush = new SolidBrush(Color.White))
        using (Brush buttonBrush = new SolidBrush(Color.LimeGreen))
        using (Brush buttonTextBrush = new SolidBrush(Color.Black))
        {
            string title = "Slingshot Dirt Duel";
            SizeF titleSize = g.MeasureString(title, titleFont);
            g.DrawString(title, titleFont, titleBrush,
                (this.ClientSize.Width - titleSize.Width) / 2, 150);

            Rectangle startButton = new Rectangle(300, 250, 200, 50);
            g.FillRectangle(buttonBrush, startButton);
            g.DrawRectangle(new Pen(Color.White, 2), startButton);

            string startText = "START GAME";
            SizeF startTextSize = g.MeasureString(startText, buttonFont);
            g.DrawString(startText, buttonFont, buttonTextBrush,
                startButton.X + (startButton.Width - startTextSize.Width) / 2,
                startButton.Y + (startButton.Height - startTextSize.Height) / 2);

            using (Font instructionFont = new Font("Arial", 12))
            {
                string instruction = "Click START GAME. Drag and release to throw the ball and clear the dirt.";
                SizeF instructionSize = g.MeasureString(instruction, instructionFont);
                g.DrawString(instruction, instructionFont, titleBrush,
                    (this.ClientSize.Width - instructionSize.Width) / 2, 320);
            }
        }
    }

    private void DrawStatus(Graphics g)
    {
        using (Font uiFont = new Font("Arial", 12, FontStyle.Bold))
        using (Brush textBrush = new SolidBrush(Color.White))
        {
            string turnText = isPlayerOneTurn ? "Player 1" : "Player 2";
            string throwsText = $"P1: {playerOneThrows}  |  P2: {playerTwoThrows}  |  Turn: {turnText}";
            string progressText = dirtGrid == null || remainingDirtCells <= 0
                ? "Progress: 100%"
                : $"Progress: {100 - (int)(remainingDirtCells * 100.0 / (gridRows * gridCols))}%";

            g.DrawString(throwsText, uiFont, textBrush, 10, 10);
            g.DrawString(progressText, uiFont, textBrush, 10, 35);

            string instructions = "Drag the red ball and release to throw. Clear all dirt.";
            g.DrawString(instructions, uiFont, textBrush, 10, this.ClientSize.Height - 30);
        }
    }

    private void DrawWinnerScreen(Graphics g)
    {
        using (Font titleFont = new Font("Arial", 20, FontStyle.Bold))
        using (Font scoreFont = new Font("Arial", 14, FontStyle.Bold))
        using (Font buttonFont = new Font("Arial", 16, FontStyle.Bold))
        using (Brush titleBrush = new SolidBrush(Color.White))
        using (Brush scoreBrush = new SolidBrush(Color.Yellow))
        using (Brush buttonBrush = new SolidBrush(Color.LimeGreen))
        using (Brush buttonTextBrush = new SolidBrush(Color.Black))
        {
            string title = "ROUND COMPLETE";
            SizeF titleSize = g.MeasureString(title, titleFont);
            g.DrawString(title, titleFont, titleBrush,
                (this.ClientSize.Width - titleSize.Width) / 2, 80);

            string winner;
            if (playerOneThrows < playerTwoThrows) winner = $"Player 1: {playerOneThrows} throws, Player 2: {playerTwoThrows} throws — Player 1 wins!";
            else if (playerTwoThrows < playerOneThrows) winner = $"Player 1: {playerOneThrows} throws, Player 2: {playerTwoThrows} throws — Player 2 wins!";
            else winner = $"Player 1: {playerOneThrows} throws, Player 2: {playerTwoThrows} throws — It's a tie!";

            SizeF winnerSize = g.MeasureString(winner, scoreFont);
            g.DrawString(winner, scoreFont, scoreBrush,
                (this.ClientSize.Width - winnerSize.Width) / 2, 140);

            Rectangle playAgainButton = new Rectangle(300, 400, 200, 50);
            g.FillRectangle(buttonBrush, playAgainButton);
            g.DrawRectangle(new Pen(Color.White, 2), playAgainButton);

            string playAgainText = "PLAY AGAIN";
            SizeF playAgainTextSize = g.MeasureString(playAgainText, buttonFont);
            g.DrawString(playAgainText, buttonFont, buttonTextBrush,
                playAgainButton.X + (playAgainButton.Width - playAgainTextSize.Width) / 2,
                playAgainButton.Y + (playAgainButton.Height - playAgainTextSize.Height) / 2);
        }
    }
}