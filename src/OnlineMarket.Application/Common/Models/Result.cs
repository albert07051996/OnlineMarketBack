namespace OnlineMarket.Application.Common.Models;

public class Result<T>
{
    public bool Success { get; init; }
    public T? Data { get; init; }
    public string? Error { get; init; }
    public int StatusCode { get; init; } = 200;

    public static Result<T> Ok(T data) => new() { Success = true, Data = data, StatusCode = 200 };
    public static Result<T> Created(T data) => new() { Success = true, Data = data, StatusCode = 201 };
    public static Result<T> Fail(string error, int status = 400) => new() { Success = false, Error = error, StatusCode = status };
    public static Result<T> NotFound(string error = "Not found") => new() { Success = false, Error = error, StatusCode = 404 };
    public static Result<T> Unauthorized(string error = "Unauthorized") => new() { Success = false, Error = error, StatusCode = 401 };
    public static Result<T> Forbidden(string error = "Forbidden") => new() { Success = false, Error = error, StatusCode = 403 };
}

public class Result
{
    public bool Success { get; init; }
    public string? Error { get; init; }
    public int StatusCode { get; init; } = 200;

    public static Result Ok() => new() { Success = true, StatusCode = 200 };
    public static Result Fail(string error, int status = 400) => new() { Success = false, Error = error, StatusCode = status };
    public static Result NotFound(string error = "Not found") => new() { Success = false, Error = error, StatusCode = 404 };
}
