namespace Airport.Domain.Common;

/// <summary>
/// Base class for every expected failure in the application. The API turns it into a ProblemDetails response
/// whose status and title come from GlobalExceptionHandler, with this exception's message and code.
/// </summary>
public abstract class AirportException : Exception
{
    protected AirportException(string code, string message)
        : base(message)
    {
        Code = code;
    }

    protected AirportException(string code, string message, Exception innerException)
        : base(message, innerException)
    {
        Code = code;
    }

    /// <summary>
    /// Stable, machine-readable error code sent to the client (for example "flight.not_found").
    /// Clients may depend on it, so it never changes once in use.
    /// </summary>
    public string Code { get; }
}