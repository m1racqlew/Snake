namespace SnakeEvolution.Models;

public sealed class GameField
{
    public const int Columns = 24;
    public const int Rows = 20;
    private readonly HashSet<Position> _obstacles = new();
    public IReadOnlyCollection<Position> Obstacles => _obstacles;

    public bool IsInside(Position p) => p.X >= 0 && p.X < Columns && p.Y >= 0 && p.Y < Rows;
    public bool HasObstacle(Position p) => _obstacles.Contains(p);

    public void CreateObstacles(GameMode mode, IEnumerable<Position> protectedCells, Random random)
    {
        _obstacles.Clear();
        if (mode == GameMode.Classic) return;

        var protectedSet = protectedCells.ToHashSet();
        int target = 24;
        int attempts = 0;
        while (_obstacles.Count < target && attempts++ < 500)
        {
            var p = new Position(random.Next(2, Columns - 2), random.Next(2, Rows - 2));
            if (protectedSet.Contains(p)) continue;
            // Keep a small safe starting area around the snake.
            if (p.Y == 9 && p.X >= 6 && p.X <= 13) continue;
            _obstacles.Add(p);
        }
    }
}
