namespace Lab5Dubrovin.Levels;

public class LevelException : Exception
{
    public LevelException(string message) : base(message)
    {
    }

    public LevelException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

public sealed class LevelValidationException : LevelException
{
    public LevelValidationException(string message) : base(message)
    {
    }
}

public sealed class LevelNotFoundException : LevelException
{
    public LevelNotFoundException(string message) : base(message)
    {
    }
}

public sealed class LevelAlreadyExistsException : LevelException
{
    public LevelAlreadyExistsException(string message) : base(message)
    {
    }

    public LevelAlreadyExistsException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
