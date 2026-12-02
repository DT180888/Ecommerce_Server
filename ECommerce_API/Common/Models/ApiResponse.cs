using System.Text.Json.Serialization;

namespace ECommerce_API.Common.Models;

public class ApiResponse<T>
{
    [JsonPropertyName("success")]
    public bool Succeeded { get; set; }

    public string? Message { get; set; }
    public T? Data { get; set; }
    public object? Errors { get; set; }

    public static ApiResponse<T> Success(T data, string? message = null)
        => new() { Succeeded = true, Data = data, Message = message };

    public static ApiResponse<T> Fail(string message, object? errors = null)
        => new() { Succeeded = false, Message = message, Errors = errors };
}

public class ApiResponse : ApiResponse<object>
{
    public static ApiResponse Success(string? message = null)
        => new() { Succeeded = true, Message = message };
        
    public static ApiResponse<T> Success<T>(T data, string? message = null)
        => new ApiResponse<T> { Succeeded = true, Data = data, Message = message };
    
    public static new ApiResponse Fail(string message, object? errors = null)
        => new() { Succeeded = false, Message = message, Errors = errors };
}
