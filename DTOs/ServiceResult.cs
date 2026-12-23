namespace TChuc.DTOs;

public class ServiceResult<T>
{
    public int StatusCode { get; init; }
    public string? Message { get; init; }
    public string? ChiTiet { get; init; }
    public T? Data { get; init; }

    public bool IsSuccess => StatusCode is >= 200 and < 300;

    public static ServiceResult<T> Ok(T data, string? message = null) => new()
    {
        StatusCode = StatusCodes.Status200OK,
        Message = message,
        Data = data
    };

    public static ServiceResult<T> Created(T data, string? message = null) => new()
    {
        StatusCode = StatusCodes.Status201Created,
        Message = message,
        Data = data
    };

    public static ServiceResult<T> Fail(int statusCode, string message, string? chiTiet = null) => new()
    {
        StatusCode = statusCode,
        Message = message,
        ChiTiet = chiTiet
    };
}
