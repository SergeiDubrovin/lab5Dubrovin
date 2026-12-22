namespace Lab5Dubrovin.Tests;

/// <summary>
/// Изолированный временный каталог для одного теста.
/// </summary>
internal sealed class TempWorkspace : IDisposable
{
    public TempWorkspace()
    {
        RootPath = Path.Combine(
            Path.GetTempPath(),
            "lab5Dubrovin-tests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(RootPath);
    }

    public string RootPath { get; }

    public string LevelsDirectory => Path.Combine(RootPath, "levels");

    public string LevelPath(string name) => Path.Combine(LevelsDirectory, $"{name}.txt");

    public void WriteLevel(string name, params string[] rows)
    {
        Directory.CreateDirectory(LevelsDirectory);
        File.WriteAllLines(LevelPath(name), rows);
    }

    public void Dispose()
    {
        if (Directory.Exists(RootPath))
        {
            Directory.Delete(RootPath, recursive: true);
        }
    }
}
