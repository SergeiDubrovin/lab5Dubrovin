using System.Text;

namespace Lab5Dubrovin.Levels;

/// <summary>
/// Создаёт уровни, хранит их в каталоге levels и изменяет отдельные клетки.
/// </summary>
public sealed class LevelGenerator
{
    private const int MinimumDimension = 2;

    private static readonly UTF8Encoding Utf8WithoutBom =
        new(encoderShouldEmitUTF8Identifier: false);

    private static readonly HashSet<string> ReservedWindowsNames =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

    public LevelGenerator(string? baseDirectory = null)
    {
        var rootDirectory = baseDirectory ?? Environment.CurrentDirectory;
        LevelsDirectory = Path.Combine(rootDirectory, "levels");
    }

    /// <summary>
    /// Каталог, в котором хранятся txt-файлы уровней.
    /// </summary>
    public string LevelsDirectory { get; }

    public IReadOnlyList<string> GetLevelNames()
    {
        if (!Directory.Exists(LevelsDirectory))
        {
            return Array.Empty<string>();
        }

        return Directory
            .EnumerateFiles(LevelsDirectory, "*", SearchOption.TopDirectoryOnly)
            .Where(path => string.Equals(
                Path.GetExtension(path),
                ".txt",
                StringComparison.OrdinalIgnoreCase))
            .Select(Path.GetFileNameWithoutExtension)
            .Where(name => !string.IsNullOrEmpty(name))
            .Select(name => name!)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
    }

    /// <summary>
    /// Создаёт допустимый уровень и возвращает путь к его txt-файлу.
    /// </summary>
    public string CreateLevel(string name, int height, int width)
    {
        ValidateName(name);
        ValidateDimensions(height, width);

        var path = GetLevelPath(name);
        if (File.Exists(path) || Directory.Exists(path))
        {
            throw new LevelAlreadyExistsException($"Уровень «{name}» уже существует.");
        }

        Directory.CreateDirectory(LevelsDirectory);
        var rows = GenerateLayout(height, width);

        try
        {
            using var stream = new FileStream(
                path,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None);
            using var writer = new StreamWriter(stream, Utf8WithoutBom);
            foreach (var row in rows)
            {
                writer.WriteLine(row);
            }
        }
        catch (IOException ex) when (File.Exists(path) || Directory.Exists(path))
        {
            throw new LevelAlreadyExistsException($"Уровень «{name}» уже существует.", ex);
        }

        return path;
    }

    public string[] LoadLevel(string name)
    {
        ValidateName(name);
        var path = GetLevelPath(name);
        if (!File.Exists(path))
        {
            throw new LevelNotFoundException($"Уровень «{name}» не найден.");
        }

        var rows = File.ReadAllLines(path, Encoding.UTF8);
        ValidateLevelMatrix(rows, name);
        return rows;
    }

    public void DeleteLevel(string name)
    {
        ValidateName(name);
        var path = GetLevelPath(name);
        if (!File.Exists(path))
        {
            throw new LevelNotFoundException($"Уровень «{name}» не найден.");
        }

        File.Delete(path);
    }

    /// <summary>
    /// Меняет клетку уровня. Координаты x и y начинаются с единицы.
    /// </summary>
    public void SetCell(string name, int x, int y, char symbol)
    {
        var rows = LoadLevel(name);
        var width = rows[0].Length;
        var height = rows.Length;

        if (x < 1 || x > width || y < 1 || y > height)
        {
            throw new LevelValidationException(
                $"Координаты ({x}; {y}) находятся за пределами поля {width}×{height}.");
        }

        if (!LevelSymbols.IsValid(symbol))
        {
            throw new LevelValidationException(
                $"Недопустимый символ «{symbol}». Используйте #, @, $ или .");
        }

        var row = rows[y - 1].ToCharArray();
        row[x - 1] = symbol;
        rows[y - 1] = new string(row);

        if (!ContainsRequiredObjects(rows))
        {
            throw new LevelValidationException(
                "После изменения в уровне должны остаться игрок, ящик и стена.");
        }

        File.WriteAllLines(GetLevelPath(name), rows, Utf8WithoutBom);
    }

    private static string[] GenerateLayout(int height, int width)
    {
        var hasInterior = height >= 3 && width >= 3 && (height > 3 || width > 3);
        return hasInterior
            ? GenerateWalledLayout(height, width)
            : GenerateCompactLayout(height, width);
    }

    /// <summary>
    /// Строит поле со стенами по периметру, игроком в левом верхнем углу
    /// внутренней области и ящиками в шахматном порядке.
    /// </summary>
    private static string[] GenerateWalledLayout(int height, int width)
    {
        var cells = CreateEmptyGrid(height, width);

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var onBorder = x == 0 || y == 0 || x == width - 1 || y == height - 1;
                if (onBorder)
                {
                    cells[y][x] = LevelSymbols.Wall;
                }
                else if ((x + y) % 2 == 1)
                {
                    cells[y][x] = LevelSymbols.Box;
                }
            }
        }

        cells[1][1] = LevelSymbols.Player;
        return ToRows(cells);
    }

    /// <summary>
    /// Для полей 2×2, 2×N, N×2 и 3×3, где рамка не оставляет места
    /// для игрока и ящика, создаёт минимальную допустимую раскладку.
    /// </summary>
    private static string[] GenerateCompactLayout(int height, int width)
    {
        var cells = CreateEmptyGrid(height, width);
        cells[0][0] = LevelSymbols.Wall;
        cells[0][1] = LevelSymbols.Player;

        if (width >= 3)
        {
            cells[0][2] = LevelSymbols.Box;
        }
        else
        {
            cells[1][1] = LevelSymbols.Box;
        }

        return ToRows(cells);
    }

    private static char[][] CreateEmptyGrid(int height, int width)
    {
        var cells = new char[height][];
        for (var y = 0; y < height; y++)
        {
            cells[y] = new char[width];
            Array.Fill(cells[y], LevelSymbols.Empty);
        }

        return cells;
    }

    private static string[] ToRows(char[][] cells) =>
        cells.Select(row => new string(row)).ToArray();

    private static bool ContainsRequiredObjects(IEnumerable<string> rows)
    {
        var cells = string.Concat(rows);
        return cells.Contains(LevelSymbols.Player)
            && cells.Contains(LevelSymbols.Box)
            && cells.Contains(LevelSymbols.Wall);
    }

    private static void ValidateDimensions(int height, int width)
    {
        if (height < MinimumDimension || width < MinimumDimension)
        {
            throw new LevelValidationException(
                $"Высота и ширина поля должны быть целыми числами не меньше {MinimumDimension}.");
        }
    }

    private static void ValidateLevelMatrix(string[] rows, string name)
    {
        if (rows.Length < MinimumDimension)
        {
            throw new LevelValidationException(
                $"Файл уровня «{name}» должен содержать не меньше {MinimumDimension} строк.");
        }

        var width = rows[0].Length;
        if (width < MinimumDimension)
        {
            throw new LevelValidationException(
                $"Строка уровня «{name}» должна содержать не меньше {MinimumDimension} клеток.");
        }

        for (var y = 0; y < rows.Length; y++)
        {
            if (rows[y].Length != width)
            {
                throw new LevelValidationException(
                    $"Уровень «{name}» не является прямоугольной матрицей: строка {y + 1} имеет другую ширину.");
            }

            foreach (var symbol in rows[y])
            {
                if (!LevelSymbols.IsValid(symbol))
                {
                    throw new LevelValidationException(
                        $"Уровень «{name}» содержит недопустимый символ «{symbol}».");
                }
            }
        }

        if (!ContainsRequiredObjects(rows))
        {
            throw new LevelValidationException(
                $"В уровне «{name}» должны быть игрок, ящик и стена.");
        }
    }

    private static void ValidateName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)
            || name != name.Trim()
            || name is "." or ".."
            || name.Contains('/')
            || name.Contains('\\')
            || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || ReservedWindowsNames.Contains(name.Split('.')[0]))
        {
            throw new LevelValidationException(
                "Название уровня должно быть непустым допустимым именем файла без расширения.");
        }
    }

    private string GetLevelPath(string name) =>
        Path.Combine(LevelsDirectory, name + ".txt");
}
