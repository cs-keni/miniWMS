namespace MiniWMS.Application;

public static class ApiErrors
{
    public static object Conflict(string code, string message) => new
    {
        error = message,
        code,
        details = Array.Empty<string>()
    };

    public static object NotFound(string code, string message) => new
    {
        error = message,
        code,
        details = Array.Empty<string>()
    };

    public static object Validation(string code, string message, IEnumerable<string> details) => new
    {
        error = message,
        code,
        details
    };
}
