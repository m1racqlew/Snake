namespace SnakeEvolution.Models;

public sealed class FoodEatenEventArgs(Food food) : EventArgs
{
    public Food Food { get; } = food;
}

public sealed class ModifierEventArgs(Modifier modifier) : EventArgs
{
    public Modifier Modifier { get; } = modifier;
}

public sealed class ScoreChangedEventArgs(int score, int record) : EventArgs
{
    public int Score { get; } = score;
    public int Record { get; } = record;
}

public sealed class GameOverEventArgs(string reason) : EventArgs
{
    public string Reason { get; } = reason;
}

public sealed class StatusChangedEventArgs(string message) : EventArgs
{
    public string Message { get; } = message;
}
