using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using SnakeEvolution.Models;
using SnakeEvolution.Services;

namespace SnakeEvolution;

public partial class MainWindow : Window
{
    private const double Cell = 30;
    private GameEngine _engine = null!;
    private readonly DispatcherTimer _timer = new();
    private bool _started;
    private bool _helpWasRunning;

    private static readonly Brush SnakeBrush = Brush("#438D36");
    private static readonly Brush SnakeLightBrush = Brush("#70B84B");
    private static readonly Brush EyeWhite = Brushes.White;
    private static readonly Brush EyePupil = Brush("#263B22");

    public MainWindow()
    {
        InitializeComponent();
        CreateEngine(GameMode.Classic);
        _timer.Interval = TimeSpan.FromMilliseconds(_engine.SpeedMilliseconds);
        _timer.Tick += (_, _) =>
        {
            _engine.Tick();
            _timer.Interval = TimeSpan.FromMilliseconds(_engine.SpeedMilliseconds);
            RenderGame();
            UpdateStats();
        };
        RenderGame();
        UpdateStats();
    }

    private static SolidColorBrush Brush(string color) => new((Color)ColorConverter.ConvertFromString(color));

    private GameMode CurrentMode => ModeCombo.SelectedIndex == 1 ? GameMode.Advanced : GameMode.Classic;

    private void ModeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_engine is null || ModeCombo.SelectedIndex < 0) return;
        ResetEngine();
        OverlayTitle.Text = "ЗМЕЙКА";
        OverlayMessage.Text = "Нажми «Начать», чтобы играть";
        Overlay.Visibility = Visibility.Visible;
    }

    private void CreateEngine(GameMode mode)
    {
        _engine = new GameEngine(mode);
        _engine.FoodEaten += Engine_FoodEaten;
        _engine.ModifierActivated += Engine_ModifierActivated;
        _engine.ScoreChanged += Engine_ScoreChanged;
        _engine.GameOver += Engine_GameOver;
        _engine.LevelChanged += Engine_LevelChanged;
        _engine.StatusChanged += Engine_StatusChanged;
    }

    private void StartButton_Click(object sender, RoutedEventArgs e)
    {
        if (_engine.IsGameOver) ResetEngine();
        _started = true;
        _engine.IsPaused = false;
        Overlay.Visibility = Visibility.Collapsed;
        _timer.Interval = TimeSpan.FromMilliseconds(_engine.SpeedMilliseconds);
        _timer.Start();
        Keyboard.Focus(this);
    }

    private void PauseButton_Click(object sender, RoutedEventArgs e) => TogglePause();

    private void RestartButton_Click(object sender, RoutedEventArgs e)
    {
        ResetEngine();
        _started = true;
        Overlay.Visibility = Visibility.Collapsed;
        _timer.Start();
        Keyboard.Focus(this);
    }

    private void ResetEngine()
    {
        _timer.Stop();
        CreateEngine(CurrentMode);
        _started = false;
        _timer.Interval = TimeSpan.FromMilliseconds(_engine.SpeedMilliseconds);
        EventText.Text = "Новая игра началась";
        StatusText.Text = "Собирай фрукты и избегай столкновений";
        RenderGame();
        UpdateStats();
    }

    private void TogglePause()
    {
        if (HelpOverlay.Visibility == Visibility.Visible) return;
        if (!_started || _engine.IsGameOver) return;
        _engine.IsPaused = !_engine.IsPaused;
        if (_engine.IsPaused)
        {
            _timer.Stop();
            OverlayTitle.Text = "ПАУЗА";
            OverlayMessage.Text = "Нажми пробел или кнопку «Пауза», чтобы продолжить";
            Overlay.Visibility = Visibility.Visible;
        }
        else
        {
            Overlay.Visibility = Visibility.Collapsed;
            _timer.Start();
        }
    }

    private void ConditionsButton_Click(object sender, RoutedEventArgs e) => OpenConditions("all");

    private void OpenConditions(string section)
    {
        if (HelpOverlay.Visibility == Visibility.Visible) return;

        _helpWasRunning = _started && !_engine.IsPaused && !_engine.IsGameOver;
        if (_started && !_engine.IsGameOver)
        {
            _timer.Stop();
            _engine.IsPaused = true;
            OverlayTitle.Text = "ПАУЗА";
            OverlayMessage.Text = "Игра остановлена. Закрой окно условий, чтобы продолжить.";
            Overlay.Visibility = Visibility.Visible;
        }

        ModifiersExpander.IsExpanded = section == "modifiers";
        FoodExpander.IsExpanded = section == "food";
        RulesExpander.IsExpanded = section == "rules" || section == "all";
        HelpOverlay.Visibility = Visibility.Visible;
    }

    private void CloseConditionsButton_Click(object sender, RoutedEventArgs e)
    {
        if (HelpOverlay.Visibility != Visibility.Visible) return;
        HelpOverlay.Visibility = Visibility.Collapsed;

        if (_helpWasRunning && _started && !_engine.IsGameOver)
        {
            _engine.IsPaused = false;
            Overlay.Visibility = Visibility.Collapsed;
            _timer.Interval = TimeSpan.FromMilliseconds(_engine.SpeedMilliseconds);
            _timer.Start();
        }
        else if (_started && !_engine.IsGameOver)
        {
            _engine.IsPaused = true;
            OverlayTitle.Text = "ПАУЗА";
            OverlayMessage.Text = "Нажми пробел или кнопку «Начать», чтобы продолжить";
            Overlay.Visibility = Visibility.Visible;
        }
        else if (!_engine.IsGameOver)
        {
            OverlayTitle.Text = "ЗМЕЙКА";
            OverlayMessage.Text = "Нажми «Начать», чтобы играть";
            Overlay.Visibility = Visibility.Visible;
        }
        _helpWasRunning = false;
        Keyboard.Focus(this);
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (HelpOverlay.Visibility == Visibility.Visible)
        {
            if (e.Key == Key.Escape)
            {
                CloseConditionsButton_Click(this, new RoutedEventArgs());
                e.Handled = true;
            }
            return;
        }

        switch (e.Key)
        {
            case Key.Up: case Key.W: _engine.SetDirection(Direction.Up); e.Handled = true; break;
            case Key.Down: case Key.S: _engine.SetDirection(Direction.Down); e.Handled = true; break;
            case Key.Left: case Key.A: _engine.SetDirection(Direction.Left); e.Handled = true; break;
            case Key.Right: case Key.D: _engine.SetDirection(Direction.Right); e.Handled = true; break;
            case Key.Space: TogglePause(); e.Handled = true; break;
            case Key.Enter when !_started: StartButton_Click(this, new RoutedEventArgs()); e.Handled = true; break;
        }
    }

    private void Engine_FoodEaten(object? sender, FoodEatenEventArgs e) =>
        EventText.Text = $"{e.Food.Label}: {e.Food.Points:+#;-#;0} очков";

    private void Engine_ModifierActivated(object? sender, ModifierEventArgs e)
    {
        EventText.Text = $"Бонус: {e.Modifier.Label}";
        StatusText.Text = e.Modifier.Type switch
        {
            ModifierType.Shield => "Щит: одно столкновение будет поглощено",
            ModifierType.Growth => "Рост: змея увеличится на 4 сегмента",
            ModifierType.Shrink => "Укорочение: минус 3 сегмента",
            ModifierType.Ghost => "Призрак: можно проходить сквозь препятствия и собственное тело",
            ModifierType.Magnet => "Магнит активен",
            ModifierType.SpeedUp => "Ускорение активно",
            _ => "Замедление активно"
        };
    }

    private void Engine_ScoreChanged(object? sender, ScoreChangedEventArgs e) => UpdateStats();
    private void Engine_LevelChanged(object? sender, EventArgs e) =>
        StatusText.Text = $"Уровень {_engine.Level}: продолжай собирать еду — скорость зависит от длины змеи.";
    private void Engine_StatusChanged(object? sender, StatusChangedEventArgs e) => StatusText.Text = e.Message;

    private void Engine_GameOver(object? sender, GameOverEventArgs e)
    {
        _timer.Stop();
        OverlayTitle.Text = "ИГРА ОКОНЧЕНА";
        OverlayMessage.Text = $"{e.Reason}\nСчёт: {_engine.Score}\nНажми «Заново», чтобы попробовать ещё раз.";
        Overlay.Visibility = Visibility.Visible;
        EventText.Text = "Игра завершена";
        _started = false;
    }

    private void UpdateStats()
    {
        ScoreText.Text = _engine.Score.ToString();
        RecordText.Text = _engine.Record.ToString();
        LevelText.Text = _engine.Level.ToString();
        LengthText.Text = _engine.Snake.Length.ToString();
    }

    private void RenderGame()
    {
        GameCanvas.Children.Clear();
        DrawCheckerboard();

        foreach (Position obstacle in _engine.Field.Obstacles)
            DrawObstacle(obstacle);

        if (_engine.Food is not null)
            DrawFood(_engine.Food);

        if (_engine.Modifier is not null)
            DrawModifier(_engine.Modifier);

        DrawSnake();
        GameCanvas.Children.Add(new Rectangle
        {
            Width = GameCanvas.Width, Height = GameCanvas.Height,
            Stroke = Brush("#D7EF9A"), StrokeThickness = 2,
            IsHitTestVisible = false
        });
    }

    private void DrawCheckerboard()
    {
        Brush light = Brush("#A9D950");
        Brush dark = Brush("#A2D148");
        for (int y = 0; y < GameField.Rows; y++)
        for (int x = 0; x < GameField.Columns; x++)
        {
            var tile = new Rectangle
            {
                Width = Cell, Height = Cell,
                Fill = (x + y) % 2 == 0 ? light : dark,
                IsHitTestVisible = false
            };
            Canvas.SetLeft(tile, x * Cell);
            Canvas.SetTop(tile, y * Cell);
            GameCanvas.Children.Add(tile);
        }
    }

    private void DrawSnake()
    {
        Point[] points = _engine.Snake.Body
            .Select(p => new Point(p.X * Cell + Cell / 2, p.Y * Cell + Cell / 2)).ToArray();
        if (points.Length == 0) return;

        if (points.Length > 1)
        {
            var bodyLine = new Polyline
            {
                Points = new PointCollection(points),
                Stroke = _engine.IsGhost ? Brush("#9A9BC5") : SnakeBrush,
                StrokeThickness = 22,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                IsHitTestVisible = false
            };
            GameCanvas.Children.Add(bodyLine);

            foreach (Point point in points.Skip(1))
                AddEllipse(point.X - 10.5, point.Y - 10.5, 21, 21,
                    _engine.IsGhost ? Brush("#9A9BC5") : SnakeBrush);
        }

        Point head = points[0];
        AddEllipse(head.X - 12, head.Y - 12, 24, 24,
            _engine.IsGhost ? Brush("#B7B6DD") : SnakeLightBrush);
        DrawSnakeEyes(head);
    }

    private void DrawSnakeEyes(Point head)
    {
        Vector forward = _engine.Snake.Direction switch
        {
            Direction.Up => new Vector(0, -1),
            Direction.Down => new Vector(0, 1),
            Direction.Left => new Vector(-1, 0),
            _ => new Vector(1, 0)
        };
        Vector side = new(-forward.Y, forward.X);
        foreach (double offset in new[] { -5.0, 5.0 })
        {
            Point eye = head + forward * 3 + side * offset;
            AddEllipse(eye.X - 3.8, eye.Y - 3.8, 7.6, 7.6, EyeWhite);
            Point pupil = eye + forward * 1.4;
            AddEllipse(pupil.X - 1.7, pupil.Y - 1.7, 3.4, 3.4, EyePupil);
        }
    }

    private void DrawFood(Food food)
    {
        Point c = Center(food.Position);
        switch (food.Type)
        {
            case FoodType.Apple:
                AddEllipse(c.X - 9, c.Y - 7, 18, 17, Brush("#E84A32"));
                AddEllipse(c.X - 7, c.Y - 8, 8, 9, Brush("#F05A3E"));
                AddLine(c.X + 1, c.Y - 8, c.X + 3, c.Y - 14, Brush("#76502D"), 2);
                AddEllipse(c.X + 2, c.Y - 15, 7, 4, Brush("#4C963D"), -25);
                break;
            case FoodType.Banana:
                var banana = new System.Windows.Shapes.Path
                {
                    Data = Geometry.Parse("M 7,10 C 12,24 27,23 29,7 C 24,17 16,17 10,7 Z"),
                    Fill = Brush("#F3C944"), Stroke = Brush("#D7A92C"), StrokeThickness = 1,
                    IsHitTestVisible = false
                };
                Canvas.SetLeft(banana, c.X - 17); Canvas.SetTop(banana, c.Y - 14);
                GameCanvas.Children.Add(banana);
                break;
            case FoodType.Grapes:
                foreach (var (dx, dy) in new[] { (-5,-5), (3,-7), (9,-1), (-7,3), (1,3), (6,8) })
                    AddEllipse(c.X + dx - 4, c.Y + dy - 4, 8, 8, Brush("#7651A8"));
                AddLine(c.X, c.Y - 8, c.X + 2, c.Y - 14, Brush("#5D7735"), 2);
                break;
            default:
                // Poison berry: a clearly recognizable dark berry cluster with a short label.
                AddEllipse(c.X - 9, c.Y - 3, 10, 10, Brush("#713A86"));
                AddEllipse(c.X - 1, c.Y - 5, 10, 10, Brush("#8B4A9D"));
                AddEllipse(c.X - 5, c.Y + 3, 10, 9, Brush("#623477"));
                AddLine(c.X, c.Y - 7, c.X + 2, c.Y - 12, Brush("#557C3A"), 2);
                var poisonLabel = new TextBlock { Text = "!", FontSize = 10, FontWeight = FontWeights.Black,
                    Foreground = Brushes.White, Width = Cell, Height = Cell, TextAlignment = TextAlignment.Center,
                    IsHitTestVisible = false };
                Canvas.SetLeft(poisonLabel, c.X - Cell / 2); Canvas.SetTop(poisonLabel, c.Y - 6);
                GameCanvas.Children.Add(poisonLabel);
                break;
        }
    }

    private void DrawModifier(Modifier modifier)
    {
        Point c = Center(modifier.Position);
        Brush fill = modifier.Type switch
        {
            ModifierType.SpeedUp => Brush("#E9A83C"),
            ModifierType.SlowDown => Brush("#5A91C9"),
            ModifierType.Ghost => Brush("#8277B5"),
            ModifierType.Shield => Brush("#4F9B9A"),
            ModifierType.Growth => Brush("#659B42"),
            ModifierType.Shrink => Brush("#C87979"),
            _ => Brush("#B28A45")
        };
        AddEllipse(c.X - 10, c.Y - 10, 20, 20, fill);
        string mark = modifier.Type switch
        {
            ModifierType.SpeedUp => "⚡", ModifierType.SlowDown => "🐢",
            ModifierType.Ghost => "👻", ModifierType.Shield => "🛡️",
            ModifierType.Growth => "↑", ModifierType.Shrink => "↓", _ => "🧲"
        };
        var label = new TextBlock { Text = mark, FontSize = 14, FontWeight = FontWeights.Bold, FontFamily = new FontFamily("Segoe UI"),
            Foreground = Brushes.White, Width = Cell, Height = Cell, TextAlignment = TextAlignment.Center,
            IsHitTestVisible = false };
        Canvas.SetLeft(label, c.X - Cell / 2); Canvas.SetTop(label, c.Y - 10);
        GameCanvas.Children.Add(label);
    }

    private void DrawObstacle(Position p)
    {
        double x = p.X * Cell + 3, y = p.Y * Cell + 3;
        var stone = new Rectangle { Width = 24, Height = 24, RadiusX = 5, RadiusY = 5,
            Fill = Brush("#78905B"), Stroke = Brush("#60794A"), StrokeThickness = 1, IsHitTestVisible = false };
        Canvas.SetLeft(stone, x); Canvas.SetTop(stone, y); GameCanvas.Children.Add(stone);
        AddLine(x + 6, y + 7, x + 17, y + 7, Brush("#91A875"), 2);
    }

    private void AddEllipse(double x, double y, double width, double height, Brush fill, double rotation = 0)
    {
        var shape = new Ellipse { Width = width, Height = height, Fill = fill, IsHitTestVisible = false };
        if (rotation != 0) shape.RenderTransform = new RotateTransform(rotation, width / 2, height / 2);
        Canvas.SetLeft(shape, x); Canvas.SetTop(shape, y); GameCanvas.Children.Add(shape);
    }

    private void AddLine(double x1, double y1, double x2, double y2, Brush stroke, double thickness)
    {
        GameCanvas.Children.Add(new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
            Stroke = stroke, StrokeThickness = thickness, StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round, IsHitTestVisible = false });
    }

    private static Point Center(Position p) => new(p.X * Cell + Cell / 2, p.Y * Cell + Cell / 2);
}
