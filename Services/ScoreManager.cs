using System.IO;
using System.Text.Json;
using SnakeEvolution.Models;

namespace SnakeEvolution.Services;

public sealed class ScoreManager
{
    private readonly string _filePath = GetRecordsFilePath();

    private static string GetRecordsFilePath()
    {
        // При запуске из Visual Studio ищем корневую папку проекта
        // (там, где лежит SnakeEvolution.csproj). Если приложение запущено
        // отдельно, сохраняем файл рядом с исполняемым файлом.
        DirectoryInfo? directory = new(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (System.IO.File.Exists(System.IO.Path.Combine(directory.FullName, "SnakeEvolution.csproj")))
                return System.IO.Path.Combine(directory.FullName, "records.json");

            directory = directory.Parent;
        }

        return System.IO.Path.Combine(AppContext.BaseDirectory, "records.json");
    }
    private Dictionary<string, int> _records = new(StringComparer.OrdinalIgnoreCase);

    public int Score { get; private set; }
    public int Record { get; private set; }
    public event EventHandler<ScoreChangedEventArgs>? ScoreChanged;

    public ScoreManager(GameMode mode)
    {
        Load();
        Record = GetRecord(mode);
    }

    public int GetRecord(GameMode mode) => _records.TryGetValue(mode.ToString(), out int value) ? value : 0;

    public void Add(int points)
    {
        Score = Math.Max(0, Score + points);
        ScoreChanged?.Invoke(this, new ScoreChangedEventArgs(Score, Record));
    }

    public void UpdateLengthRecord(GameMode mode, int length)
    {
        string key = mode.ToString();
        int current = GetRecord(mode);
        if (length <= current) return;

        _records[key] = length;
        Record = length;
        Save();
        ScoreChanged?.Invoke(this, new ScoreChangedEventArgs(Score, Record));
    }

    public void Reset()
    {
        Score = 0;
        ScoreChanged?.Invoke(this, new ScoreChangedEventArgs(Score, Record));
    }

    private void Load()
    {
        try
        {
            if (!System.IO.File.Exists(_filePath)) return;
            _records = JsonSerializer.Deserialize<Dictionary<string, int>>(System.IO.File.ReadAllText(_filePath))
                       ?? new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
            _records = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        }
    }

    private void Save()
    {
        try
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(_filePath)!);
            System.IO.File.WriteAllText(_filePath, JsonSerializer.Serialize(_records,
                new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // The game remains playable if records cannot be written.
        }
    }
}
