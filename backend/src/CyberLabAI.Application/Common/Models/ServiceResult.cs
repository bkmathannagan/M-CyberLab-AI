namespace CyberLabAI.Application.Common.Models;

/// <summary>
/// Standardized result wrapper for application and authentication operations.
/// </summary>
public sealed class ServiceResult<T>
{
    public bool Succeeded { get; private init; }
    public int StatusCode { get; private init; }
    public string? ErrorCode { get; private init; }
    public string? ErrorMessage { get; private init; }
    public IReadOnlyDictionary<string, string[]>? ValidationErrors { get; private init; }
    public T? Data { get; private init; }

    public static ServiceResult<T> Success(T data, int statusCode = 200) => new()
    {
        Succeeded = true,
        StatusCode = statusCode,
        Data = data
    };

    public static ServiceResult<T> Failure(
        int statusCode,
        string errorCode,
        string errorMessage,
        IReadOnlyDictionary<string, string[]>? validationErrors = null) => new()
    {
        Succeeded = false,
        StatusCode = statusCode,
        ErrorCode = errorCode,
        ErrorMessage = errorMessage,
        ValidationErrors = validationErrors
    };
}
