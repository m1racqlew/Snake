using SnakeEvolution.Models;

namespace SnakeEvolution.Services;

public sealed class GameEngine
{
    private readonly Random _random = new();
    private readonly ScoreManager _score;
    private int _modifierTicks;
    private int _shieldCharges;
    private bool _ghost;
    private bool _magnet;
    private double _speedFactor = 1.0;
    private bool _magnetAwardedForCurrentFood;
    private int _foodLifetimeTicks;
    private int _modifierLifetimeTicks;
    private const int FoodLifetime = 80;
    private const int ModifierLifetime = 50;

    public GameEngine(GameMode mode)
    {
        Mode = mode;
        Field = new GameField();
        Snake = new Snake();
        _score = new ScoreManager(mode);
        _score.ScoreChanged += (_, e) => ScoreChanged?.Invoke(this, e);
        Field.CreateObstacles(mode, Snake.Body, _random);
        SpawnFood();
        SpawnModifier();
    }

    public GameMode Mode { get; }
    public GameField Field { get; }
    public Snake Snake { get; }
    public Food? Food { get; private set; }
    public Modifier? Modifier { get; private set; }
    public int Score => _score.Score;
    public int Record => _score.Record;
    public int Level { get; private set; } = 1;
    public int SpeedMilliseconds
    {
        get
        {
            int baseSpeed = Math.Max(65, (int)(175 - (Snake.Length - 3) * 2.5));
            return Math.Clamp((int)(baseSpeed / _speedFactor), 65, 320);
        }
    }
    public bool IsGameOver { get; private set; }
    public bool IsPaused { get; set; }
    public bool HasShield => _shieldCharges > 0;
    public bool IsGhost => _ghost;

    public event EventHandler<FoodEatenEventArgs>? FoodEaten;
    public event EventHandler<ModifierEventArgs>? ModifierActivated;
    public event EventHandler<ScoreChangedEventArgs>? ScoreChanged;
    public event EventHandler<GameOverEventArgs>? GameOver;
    public event EventHandler? SnakeMoved;
    public event EventHandler? LevelChanged;
    public event EventHandler<StatusChangedEventArgs>? StatusChanged;

    public void SetDirection(Direction direction) => Snake.ChangeDirection(direction);

    public void Tick()
    {
        if (IsGameOver || IsPaused) return;

        Position next = Snake.NextHead();
        bool eating = Food?.Position == next;
        bool growsThisStep = eating && Food?.Type != FoodType.Poison;
        bool tailWillMove = Snake.WillTailMove(growsThisStep);

        // The wall is always solid. Ghost mode affects obstacles and the snake's own body.
        if (!Field.IsInside(next))
        {
            EndGame("Змея врезалась в границу поля.");
            return;
        }

        if (Field.HasObstacle(next) && !_ghost)
        {
            if (ConsumeShield("препятствия")) return;
            EndGame("Змея врезалась в препятствие.");
            return;
        }

        // Moving into the current tail cell is legal when the tail moves away this tick.
        // Ghost mode lets the snake pass through its own body as well as obstacles.
        if (!_ghost && Snake.Contains(next, includeTail: !tailWillMove))
        {
            if (ConsumeShield("собственного тела")) return;
            EndGame("Змея столкнулась сама с собой.");
            return;
        }

        Snake.Move(growsThisStep);
        _score.UpdateLengthRecord(Mode, Snake.Length);

        if (eating && Food is not null)
        {
            Food consumed = Food;
            if (consumed.Type == FoodType.Poison) Snake.Shrink(2);
            _score.Add(consumed.Points);
            FoodEaten?.Invoke(this, new FoodEatenEventArgs(consumed));
            Food = null;
            SpawnFood();

            int nextLevelScore = Level * 100;
            if (Score >= nextLevelScore)
            {
                Level++;
                LevelChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        // Food has a limited lifetime. If the player avoids a harmful berry,
        // it disappears on its own and a new food item is placed elsewhere.
        if (!eating && Food is not null)
        {
            _foodLifetimeTicks--;
            if (_foodLifetimeTicks <= 0)
            {
                string expiredName = Food.Label;
                Food = null;
                SpawnFood();
                StatusChanged?.Invoke(this, new StatusChangedEventArgs(
                    $"{expiredName} исчезла. На поле появилась новая еда."));
            }
        }

        if (Modifier?.Position == Snake.Head)
        {
            Modifier collected = Modifier;
            Modifier = null;
            ActivateModifier(collected);
            SpawnModifier();
        }
        else if (Modifier is not null)
        {
            _modifierLifetimeTicks--;
            if (_modifierLifetimeTicks <= 0)
            {
                string expiredName = Modifier.Label;
                Modifier = null;
                SpawnModifier();
                StatusChanged?.Invoke(this, new StatusChangedEventArgs(
                    $"Модификатор «{expiredName}» исчез. Появился новый."));
            }
        }

        if (_magnet && !_magnetAwardedForCurrentFood && Food is not null && Manhattan(Snake.Head, Food.Position) <= 2)
        {
            _magnetAwardedForCurrentFood = true;
            _score.Add(1);
        }

        if (_modifierTicks > 0)
        {
            _modifierTicks--;
            if (_modifierTicks == 0)
            {
                _ghost = false;
                _magnet = false;
                _speedFactor = 1.0;
                StatusChanged?.Invoke(this, new StatusChangedEventArgs("Временный эффект закончился."));
            }
        }

        SnakeMoved?.Invoke(this, EventArgs.Empty);
    }

    private bool ConsumeShield(string collision)
    {
        if (_shieldCharges <= 0) return false;
        _shieldCharges--;
        StatusChanged?.Invoke(this, new StatusChangedEventArgs(
            $"Щит поглотил столкновение с {collision}. Осталось зарядов: {_shieldCharges}. Измени направление!"));
        // Do not move on the collision tick; the player gets one tick to turn away.
        Snake.CancelTurnLock();
        SnakeMoved?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private void EndGame(string reason)
    {
        IsGameOver = true;
        _score.UpdateLengthRecord(Mode, Snake.Length);
        GameOver?.Invoke(this, new GameOverEventArgs(reason));
    }

    private void ActivateModifier(Modifier modifier)
    {
        switch (modifier.Type)
        {
            case ModifierType.SpeedUp: _speedFactor = 1.45; _modifierTicks = 45; break;
            case ModifierType.SlowDown: _speedFactor = 0.70; _modifierTicks = 45; break;
            case ModifierType.Ghost: _ghost = true; _modifierTicks = 45; break;
            case ModifierType.Shield: _shieldCharges++; break;
            case ModifierType.Growth: Snake.Grow(4); break;
            case ModifierType.Shrink: Snake.Shrink(3); break;
            case ModifierType.Magnet: _magnet = true; _modifierTicks = 45; break;
        }
        ModifierActivated?.Invoke(this, new ModifierEventArgs(modifier));
        StatusChanged?.Invoke(this, new StatusChangedEventArgs(modifier.Description));
    }

    private void SpawnFood()
    {
        _magnetAwardedForCurrentFood = false;
        Food = new Food(GetFreePosition(), (FoodType)_random.Next(Enum.GetValues<FoodType>().Length));
        _foodLifetimeTicks = FoodLifetime;
    }

    private void SpawnModifier()
    {
        Modifier = new Modifier(GetFreePosition(),
            (ModifierType)_random.Next(Enum.GetValues<ModifierType>().Length));
        _modifierLifetimeTicks = ModifierLifetime;
    }

    private Position GetFreePosition()
    {
        for (int i = 0; i < GameField.Columns * GameField.Rows * 2; i++)
        {
            var p = new Position(_random.Next(GameField.Columns), _random.Next(GameField.Rows));
            if (!Snake.Contains(p) && !Field.HasObstacle(p) && Food?.Position != p && Modifier?.Position != p)
                return p;
        }

        for (int y = 0; y < GameField.Rows; y++)
        for (int x = 0; x < GameField.Columns; x++)
        {
            var p = new Position(x, y);
            if (!Snake.Contains(p) && !Field.HasObstacle(p) && Food?.Position != p && Modifier?.Position != p)
                return p;
        }
        return Snake.Head;
    }

    private static int Manhattan(Position a, Position b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
}
