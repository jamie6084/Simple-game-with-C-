using Avalonia.Controls;
using Avalonia.Interactivity;

namespace CrossPlatformGame;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void OnStartClicked(object? sender, RoutedEventArgs e)
    {
        if (this.FindControl<TextBox>("P1NameBox") is { } p1 &&
            this.FindControl<TextBox>("P2NameBox") is { } p2 &&
            this.FindControl<Border>("StartOverlay") is { } overlay &&
            this.FindControl<GameControl>("Game") is { } game)
        {
            var name1 = string.IsNullOrWhiteSpace(p1.Text) ? "Player 1" : p1.Text!;
            var name2 = string.IsNullOrWhiteSpace(p2.Text) ? "Player 2" : p2.Text!;
            game.SetPlayerNames(name1, name2);
            game.BeginGame();
            overlay.IsVisible = false;
        }
    }
}

