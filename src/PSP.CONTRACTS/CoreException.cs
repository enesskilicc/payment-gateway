namespace PSP.CONTRACTS;

public sealed class CoreException(int statusCode, string? code, string? title, string? detail)
    : Exception($"Core isteği reddetti: {statusCode} {code}")
{
    public int StatusCode { get; } = statusCode;
    public string? Code { get; } = code;
    public string? Title { get; } = title;
    public string? Detail { get; } = detail;
}
