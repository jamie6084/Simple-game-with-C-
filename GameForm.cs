using System.Drawing.Drawing2D;

namespace SlingshotGame;

public partial class GameForm : Form
{
    // Game objects
    private Point ballPosition;
    private Point targetPosition;
    private Point dragStart;
    private Point dragEnd;
    private bool isDragging = false;
    private bool isLaunched = false;
    private Point ballVelocity = Point.Empty;
    
    // Game state
    private int currentLevel = 1;
    private const int TotalLevels = 5;
    private DateTime levelStartTime;
    private TimeSpan totalGameTime;
    private List<TimeSpan> leaderboard = new List<TimeSpan>();
    private bool isGameCompleted = false;
    private bool isGameStarted = false;
    private bool isShowingLeaderboard = false;
    private System.Windows.Forms.Timer? restartTimer = null;
    
    // Animated background
    private float backgroundOffset = 0f;
    private float colorHue = 0f;
    private readonly Random backgroundRandom = new Random();
    
    // Game settings
    private const int BallRadius = 15;
    private const int TargetRadius = 20;
    private const float Friction = 0.92f;
    private const float Gravity = 0.1f;
    private const int LaunchPowerMultiplier = 1;
    private const int MaxDragDistance = 100; // Maximum drag distance
    
    // Timing
    private DateTime launchTime;
    private DateTime? hitTime;
    private TimeSpan currentReactionTime;
    private TimeSpan bestReactionTime = TimeSpan.MaxValue;
    
    // Random for target placement
    private Random random = new Random();
    
    public GameForm()
    {
        InitializeComponent();
        InitializeGame();
    }
    
    private void InitializeGame()
    {
        // Set form properties
        this.Text = "Slingshot Reaction Game";
        this.Size = new Size(800, 600);
        this.DoubleBuffered = true;
        this.BackColor = Color.Black;
        
        // Initialize game state
        currentLevel = 1;
        levelStartTime = DateTime.Now;
        totalGameTime = TimeSpan.Zero;
        isGameStarted = false;
        isShowingLeaderboard = false;
        
        // Initialize ball position (center of screen)
        ResetBall();
        
        // Place first target
        PlaceNewTarget();
        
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
        ballPosition = new Point(this.ClientSize.Width / 2, this.ClientSize.Height / 2);
        ballVelocity = Point.Empty;
        isLaunched = false;
        isDragging = false;
    }
    
    private void StartGame()
    {
        isGameStarted = true;
        isShowingLeaderboard = false;
        currentLevel = 1;
        levelStartTime = DateTime.Now;
        totalGameTime = TimeSpan.Zero;
        bestReactionTime = TimeSpan.MaxValue;
        this.Text = $"Slingshot Reaction Game - Level {currentLevel}";
        ResetBall();
        PlaceNewTarget();
    }
    
    private void PlaceNewTarget()
    {
        int margin = 50;
        targetPosition = new Point(
            random.Next(margin, this.ClientSize.Width - margin),
            random.Next(margin, this.ClientSize.Height - margin)
        );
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
        
        if (isShowingLeaderboard)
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
            dragStart = ballPosition; // Start drag from ball center
            dragEnd = e.Location;
        }
    }
    
    private void GameForm_MouseMove(object? sender, MouseEventArgs e)
    {
        if (!isGameStarted || isShowingLeaderboard) return;
        
        if (isDragging)
        {
            // Calculate distance from drag start
            int dragDistance = (int)Math.Sqrt(
                Math.Pow(e.X - dragStart.X, 2) + 
                Math.Pow(e.Y - dragStart.Y, 2)
            );
            
            // Limit drag distance
            if (dragDistance > MaxDragDistance)
            {
                // Calculate the limited position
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
        if (!isGameStarted || isShowingLeaderboard) return;
        
        if (isDragging)
        {
            isDragging = false;
            isLaunched = true;
            
            // Calculate launch velocity (opposite direction of drag)
            ballVelocity = new Point(
                (dragStart.X - dragEnd.X) * LaunchPowerMultiplier,
                (dragStart.Y - dragEnd.Y) * LaunchPowerMultiplier
            );
            
            // Record launch time
            launchTime = DateTime.Now;
            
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
        
        // Update total game time
        totalGameTime = DateTime.Now - levelStartTime;
        
        if (isLaunched)
        {
            // Update ball physics with smaller steps for better collision detection
            const int physicsSteps = 4;
            for (int step = 0; step < physicsSteps; step++)
            {
                // Calculate next position
                Point nextPosition = new Point(
                    ballPosition.X + ballVelocity.X / physicsSteps,
                    ballPosition.Y + ballVelocity.Y / physicsSteps
                );
                
                // Check for wall collisions before moving
                if (nextPosition.X - BallRadius <= 0 || nextPosition.X + BallRadius >= this.ClientSize.Width)
                {
                    ballVelocity.X = -(int)(ballVelocity.X * 0.8f); // Energy loss on bounce
                    nextPosition.X = Math.Max(BallRadius, Math.Min(this.ClientSize.Width - BallRadius, nextPosition.X));
                }
                
                if (nextPosition.Y - BallRadius <= 0 || nextPosition.Y + BallRadius >= this.ClientSize.Height)
                {
                    ballVelocity.Y = -(int)(ballVelocity.Y * 0.8f); // Energy loss on bounce
                    nextPosition.Y = Math.Max(BallRadius, Math.Min(this.ClientSize.Height - BallRadius, nextPosition.Y));
                }
                
                // Check for target collision with improved detection
                int distanceToTarget = (int)Math.Sqrt(
                    Math.Pow(nextPosition.X - targetPosition.X, 2) + 
                    Math.Pow(nextPosition.Y - targetPosition.Y, 2)
                );
                
                if (distanceToTarget <= BallRadius + TargetRadius)
                {
                    // Target hit!
                    hitTime = DateTime.Now;
                    currentReactionTime = hitTime.Value - launchTime;
                    
                    // Update best time if this is faster
                    if (currentReactionTime < bestReactionTime)
                    {
                        bestReactionTime = currentReactionTime;
                    }
                    
                    // Check if level is complete
                    if (currentLevel < TotalLevels)
                    {
                        // Move to next level
                        currentLevel++;
                        this.Text = $"Slingshot Reaction Game - Level {currentLevel}";
                        ResetBall();
                        PlaceNewTarget();
                    }
                    else if (!isGameCompleted)
                    {
                        // Game completed!
                        isGameCompleted = true;
                        totalGameTime = DateTime.Now - levelStartTime;
                        leaderboard.Add(totalGameTime);
                        leaderboard.Sort(); // Sort by fastest times
                        if (leaderboard.Count > 10) leaderboard.RemoveRange(10, leaderboard.Count - 10); // Keep top 10
                        
                        // Stop ball and show leaderboard
                        ballVelocity = Point.Empty;
                        isLaunched = false;
                        isDragging = false;
                        isShowingLeaderboard = true;
                        this.Text = "Slingshot Reaction Game - Leaderboard";
                    }
                    
                    // Stop processing physics after collision
                    break;
                }
                
                // Update position
                ballPosition = nextPosition;
            }
            
            // Apply gravity and friction after physics steps
            ballVelocity.Y += (int)Gravity;
            ballVelocity.X = (int)(ballVelocity.X * Friction);
            ballVelocity.Y = (int)(ballVelocity.Y * Friction);
            
            // Stop ball if it's moving very slowly
            if (Math.Abs(ballVelocity.X) < 2 && Math.Abs(ballVelocity.Y) < 2)
            {
                // Don't reset ball, just stop it
                ballVelocity = Point.Empty;
                isLaunched = false;
            }
        }
        
        this.Invalidate();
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
        
        if (isShowingLeaderboard)
        {
            DrawLeaderboardScreen(g);
            return;
        }
        
        // Draw target with gradient
        DrawTarget(g);
        
        // Draw ball with gradient and effects
        DrawBall(g);
        
        // Draw trajectory line when dragging
        if (isDragging)
        {
            DrawTrajectory(g);
        }
        
        // Draw UI text
        using (Font uiFont = new Font("Arial", 12, FontStyle.Bold))
        using (Brush textBrush = new SolidBrush(Color.White))
        {
            string levelText = $"Level: {currentLevel}/{TotalLevels}";
            string currentTimeText = $"Current: {currentReactionTime.TotalMilliseconds:F0}ms";
            string bestTimeText = $"Best: {(bestReactionTime == TimeSpan.MaxValue ? "N/A" : $"{bestReactionTime.TotalMilliseconds:F0}ms")}";
            string totalTimeText = $"Total: {totalGameTime.TotalSeconds:F1}s";
            
            g.DrawString(levelText, uiFont, textBrush, 10, 10);
            g.DrawString(currentTimeText, uiFont, textBrush, 10, 35);
            g.DrawString(bestTimeText, uiFont, textBrush, 10, 60);
            g.DrawString(totalTimeText, uiFont, textBrush, 10, 85);
            
            // Draw instructions
            string instructions = "Click and drag the red ball to launch it at the green target!";
            g.DrawString(instructions, uiFont, textBrush, 10, this.ClientSize.Height - 30);
        }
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
                g.FillEllipse(circleBrush, x - size/2, y - size/2, size, size);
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
    
    private void DrawTarget(Graphics g)
    {
        // Create gradient brush for target
        using (LinearGradientBrush targetBrush = new LinearGradientBrush(
            new Point(targetPosition.X - TargetRadius, targetPosition.Y - TargetRadius),
            new Point(targetPosition.X + TargetRadius, targetPosition.Y + TargetRadius),
            Color.LimeGreen,
            Color.DarkGreen))
        {
            g.FillEllipse(targetBrush, 
                targetPosition.X - TargetRadius, 
                targetPosition.Y - TargetRadius, 
                TargetRadius * 2, 
                TargetRadius * 2);
        }
        
        // Add highlight
        using (SolidBrush highlightBrush = new SolidBrush(Color.FromArgb(100, Color.White)))
        {
            g.FillEllipse(highlightBrush, 
                targetPosition.X - TargetRadius + 5, 
                targetPosition.Y - TargetRadius + 5, 
                TargetRadius, 
                TargetRadius);
        }
        
        // Add border
        using (Pen targetPen = new Pen(Color.White, 2))
        {
            g.DrawEllipse(targetPen, 
                targetPosition.X - TargetRadius, 
                targetPosition.Y - TargetRadius, 
                TargetRadius * 2, 
                TargetRadius * 2);
        }
    }
    
    private void DrawBall(Graphics g)
    {
        // Create gradient brush for ball
        using (LinearGradientBrush ballBrush = new LinearGradientBrush(
            new Point(ballPosition.X - BallRadius, ballPosition.Y - BallRadius),
            new Point(ballPosition.X + BallRadius, ballPosition.Y + BallRadius),
            Color.Red,
            Color.DarkRed))
        {
            g.FillEllipse(ballBrush, 
                ballPosition.X - BallRadius, 
                ballPosition.Y - BallRadius, 
                BallRadius * 2, 
                BallRadius * 2);
        }
        
        // Add highlight
        using (SolidBrush highlightBrush = new SolidBrush(Color.FromArgb(150, Color.White)))
        {
            g.FillEllipse(highlightBrush, 
                ballPosition.X - BallRadius + 3, 
                ballPosition.Y - BallRadius + 3, 
                BallRadius - 3, 
                BallRadius - 3);
        }
        
        // Add border
        using (Pen ballPen = new Pen(Color.White, 2))
        {
            g.DrawEllipse(ballPen, 
                ballPosition.X - BallRadius, 
                ballPosition.Y - BallRadius, 
                BallRadius * 2, 
                BallRadius * 2);
        }
        
        // Add glow effect when launched
        if (isLaunched)
        {
            using (Pen glowPen = new Pen(Color.FromArgb(50, Color.Orange), 8))
            {
                g.DrawEllipse(glowPen, 
                    ballPosition.X - BallRadius - 2, 
                    ballPosition.Y - BallRadius - 2, 
                    BallRadius * 2 + 4, 
                    BallRadius * 2 + 4);
            }
        }
    }
    
    private void DrawTrajectory(Graphics g)
    {
        // Calculate launch velocity (opposite direction of drag)
        Point velocity = new Point(
            (dragStart.X - dragEnd.X) * LaunchPowerMultiplier,
            (dragStart.Y - dragEnd.Y) * LaunchPowerMultiplier
        );
        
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
        
        // Draw trajectory path
        Point currentPos = ballPosition;
        Point currentVel = velocity;
        const int maxSteps = 8; // Shorter trajectory for better gameplay
        
        using (Pen trajectoryPen = new Pen(Color.FromArgb(100, Color.Yellow), 2))
        {
            trajectoryPen.DashStyle = DashStyle.Dot;
            
            for (int step = 0; step < maxSteps; step++)
            {
                Point nextPos = new Point(
                    currentPos.X + currentVel.X,
                    currentPos.Y + currentVel.Y
                );
                
                // Apply gravity
                currentVel.Y += (int)Gravity;
                
                // Apply friction
                currentVel.X = (int)(currentVel.X * Friction);
                currentVel.Y = (int)(currentVel.Y * Friction);
                
                // Check for wall collisions
                if (nextPos.X - BallRadius <= 0 || nextPos.X + BallRadius >= this.ClientSize.Width)
                {
                    currentVel.X = -(int)(currentVel.X * 0.8f);
                    nextPos.X = Math.Max(BallRadius, Math.Min(this.ClientSize.Width - BallRadius, nextPos.X));
                }
                
                if (nextPos.Y - BallRadius <= 0 || nextPos.Y + BallRadius >= this.ClientSize.Height)
                {
                    currentVel.Y = -(int)(currentVel.Y * 0.8f);
                    nextPos.Y = Math.Max(BallRadius, Math.Min(this.ClientSize.Height - BallRadius, nextPos.Y));
                }
                
                // Draw trajectory segment
                g.DrawLine(trajectoryPen, currentPos, nextPos);
                
                // Draw small dots along the path
                using (SolidBrush dotBrush = new SolidBrush(Color.FromArgb(150, Color.Yellow)))
                {
                    g.FillEllipse(dotBrush, nextPos.X - 2, nextPos.Y - 2, 4, 4);
                }
                
                currentPos = nextPos;
                
                // Stop if velocity is very low
                if (Math.Abs(currentVel.X) < 2 && Math.Abs(currentVel.Y) < 2)
                    break;
            }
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
            // Draw title
            string title = "Slingshot Reaction Game";
            SizeF titleSize = g.MeasureString(title, titleFont);
            g.DrawString(title, titleFont, titleBrush, 
                (this.ClientSize.Width - titleSize.Width) / 2, 150);
            
            // Draw start button
            Rectangle startButton = new Rectangle(300, 250, 200, 50);
            g.FillRectangle(buttonBrush, startButton);
            g.DrawRectangle(new Pen(Color.White, 2), startButton);
            
            string startText = "START GAME";
            SizeF startTextSize = g.MeasureString(startText, buttonFont);
            g.DrawString(startText, buttonFont, buttonTextBrush,
                startButton.X + (startButton.Width - startTextSize.Width) / 2,
                startButton.Y + (startButton.Height - startTextSize.Height) / 2);
            
            // Draw instructions
            using (Font instructionFont = new Font("Arial", 12))
            {
                string instruction = "Click START GAME to begin!";
                SizeF instructionSize = g.MeasureString(instruction, instructionFont);
                g.DrawString(instruction, instructionFont, titleBrush,
                    (this.ClientSize.Width - instructionSize.Width) / 2, 320);
            }
        }
    }
    
    private void DrawLeaderboardScreen(Graphics g)
    {
        using (Font titleFont = new Font("Arial", 20, FontStyle.Bold))
        using (Font scoreFont = new Font("Arial", 14, FontStyle.Bold))
        using (Font buttonFont = new Font("Arial", 16, FontStyle.Bold))
        using (Brush titleBrush = new SolidBrush(Color.White))
        using (Brush scoreBrush = new SolidBrush(Color.Yellow))
        using (Brush buttonBrush = new SolidBrush(Color.LimeGreen))
        using (Brush buttonTextBrush = new SolidBrush(Color.Black))
        {
            // Draw title
            string title = "GAME COMPLETED!";
            SizeF titleSize = g.MeasureString(title, titleFont);
            g.DrawString(title, titleFont, titleBrush,
                (this.ClientSize.Width - titleSize.Width) / 2, 50);
            
            // Draw completion time
            string completionText = $"Total Time: {totalGameTime.TotalSeconds:F1} seconds";
            SizeF completionSize = g.MeasureString(completionText, scoreFont);
            g.DrawString(completionText, scoreFont, scoreBrush,
                (this.ClientSize.Width - completionSize.Width) / 2, 100);
            
            // Draw leaderboard
            string leaderboardTitle = "Best Times:";
            g.DrawString(leaderboardTitle, scoreFont, titleBrush, 50, 150);
            
            for (int i = 0; i < Math.Min(leaderboard.Count, 5); i++)
            {
                string scoreText = $"{i + 1}. {leaderboard[i].TotalSeconds:F1}s";
                g.DrawString(scoreText, scoreFont, scoreBrush, 50, 180 + i * 25);
            }
            
            // Draw play again button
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