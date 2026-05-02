namespace FileVault.Core.Exceptions;

/// <summary>
/// Raised when an error occurs during file scanning operations.
/// </summary>
public class ScannerException : Exception
{
    /// <summary>
    /// Initializes a new instance of the ScannerException class.
    /// </summary>
    public ScannerException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the ScannerException class with a message.
    /// </summary>
    public ScannerException(string message) : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the ScannerException class with a message and inner exception.
    /// </summary>
    public ScannerException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

/// <summary>
/// Raised when an error occurs during file analysis operations.
/// </summary>
public class AnalysisException : Exception
{
    /// <summary>
    /// Initializes a new instance of the AnalysisException class.
    /// </summary>
    public AnalysisException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the AnalysisException class with a message.
    /// </summary>
    public AnalysisException(string message) : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the AnalysisException class with a message and inner exception.
    /// </summary>
    public AnalysisException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

/// <summary>
/// Raised when an error occurs during data access operations.
/// </summary>
public class DataAccessException : Exception
{
    /// <summary>
    /// Initializes a new instance of the DataAccessException class.
    /// </summary>
    public DataAccessException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the DataAccessException class with a message.
    /// </summary>
    public DataAccessException(string message) : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the DataAccessException class with a message and inner exception.
    /// </summary>
    public DataAccessException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
