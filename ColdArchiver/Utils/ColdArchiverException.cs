namespace ColdArchiver.Utils;

public class ColdArchiverException : Exception
{
    public ColdArchiverException(string message, Exception innerException) : base(message, innerException)
    {
    }

    public ColdArchiverException(string message) : base(message)
    {
    }
    
}