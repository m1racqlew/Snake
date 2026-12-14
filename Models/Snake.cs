namespace SnakeEvolution.Models;

public sealed class Snake
{
    private readonly LinkedList<Position> _body = new();
    private int _growthPending;
    private bool _turnUsedThisStep;

    public Snake()
    {
        _body.AddFirst(new Position(9, 9));
        _body.AddLast(new Position(8, 9));
        _body.AddLast(new Position(7, 9));
        Direction = Direction.Right;
    }

    public IReadOnlyCollection<Position> Body => _body;
    public Position Head => _body.First!.Value;
    public Direction Direction { get; private set; }
    public int Length => _body.Count;

    // Accept only one turn between movement ticks. This prevents rapid key presses
    // from queuing two turns and making the snake reverse into itself.
    public void ChangeDirection(Direction next)
    {
        if (_turnUsedThisStep || IsOpposite(Direction, next) || Direction == next)
            return;

        Direction = next;
        _turnUsedThisStep = true;
    }

    public Position NextHead()
    {
        Position delta = Direction switch
        {
            Direction.Up => new Position(0, -1),
            Direction.Down => new Position(0, 1),
            Direction.Left => new Position(-1, 0),
            _ => new Position(1, 0)
        };
        return Head + delta;
    }

    public void Move(bool grow = false)
    {
        _body.AddFirst(NextHead());
        if (grow || _growthPending > 0)
        {
            if (_growthPending > 0) _growthPending--;
        }
        else
        {
            _body.RemoveLast();
        }
        _turnUsedThisStep = false;
    }

    public void CancelTurnLock() => _turnUsedThisStep = false;

    public bool WillTailMove(bool growsThisStep) => !growsThisStep && _growthPending == 0;

    public void Grow(int amount = 1) => _growthPending += Math.Max(0, amount);

    public void Shrink(int amount = 1)
    {
        for (int i = 0; i < amount && _body.Count > 2; i++)
            _body.RemoveLast();
        _growthPending = 0;
    }

    public bool Contains(Position position, bool includeTail = true)
    {
        IEnumerable<Position> cells = _body;
        if (!includeTail) cells = _body.Take(Math.Max(0, _body.Count - 1));
        return cells.Contains(position);
    }

    private static bool IsOpposite(Direction current, Direction next) =>
        (current == Direction.Up && next == Direction.Down) ||
        (current == Direction.Down && next == Direction.Up) ||
        (current == Direction.Left && next == Direction.Right) ||
        (current == Direction.Right && next == Direction.Left);
}
