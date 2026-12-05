using Microsoft.AspNetCore.Diagnostics;
using Serilog;

namespace Airport.Api.ErrorHandling;

public partial class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly IDiagnosticContext _diagnosticContext;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService,
        IDiagnosticContext diagnosticContext,
        IHostEnvironment environment,
        ILogger<GlobalExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _diagnosticContext = diagnosticContext;
        _environment = environment;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        (int statusCode, string title, string code) = exception switch
        {
            OperationCanceledException when httpContext.RequestAborted.IsCancellationRequested
                => (StatusCodes.Status499ClientClosedRequest, "Request cancelled", "request_cancelled"),
            BadHttpRequestException badRequest
                => (badRequest.StatusCode, "Bad request", "bad_request"),
            _ => (StatusCodes.Status500InternalServerError, "Server error", "server_error")
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            LogUnhandledException(exception, httpContext.Request.Method, httpContext.Request.Path);
        }

        string detail = statusCode == StatusCodes.Status500InternalServerError
            ? "An unexpected error occurred."
            : exception.Message;

        _diagnosticContext.Set("ProblemTitle", title);
        _diagnosticContext.Set("ProblemDetail", detail);

        httpContext.Response.StatusCode = statusCode;

        ProblemDetailsContext context = new()
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Extensions = { ["code"] = code }
            }
        };

        if (_environment.IsDevelopment() && statusCode == StatusCodes.Status500InternalServerError)
        {
            context.ProblemDetails.Extensions["exception"] = $"{exception.GetType().Name}: {exception.Message}";
        }

        return await _problemDetailsService.TryWriteAsync(context);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception while processing {Method} {Path}")]
    private partial void LogUnhandledException(Exception exception, string method, PathString path);
}