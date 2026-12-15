namespace DotTeach.Application.Common.Models;

public enum ResultStatus { Ok, Created, NoContent, BadRequest, Forbidden, NotFound, Conflict }

public class ServiceResult<T>
{
    public ResultStatus Status { get; private init; }
    public string? Message { get; private init; }
    public T? Data { get; private init; }

    public static ServiceResult<T> Ok(T data) => new() { Status = ResultStatus.Ok, Data = data };
    public static ServiceResult<T> Created(T data) => new() { Status = ResultStatus.Created, Data = data };
    public static ServiceResult<T> NoContent() => new() { Status = ResultStatus.NoContent };
    public static ServiceResult<T> Fail(ResultStatus status, string message) => new() { Status = status, Message = message };
}