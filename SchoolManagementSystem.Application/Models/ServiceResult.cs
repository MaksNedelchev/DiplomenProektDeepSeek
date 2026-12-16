namespace SchoolManagementSystem.Application.Models;

public class ServiceResult
{
    public bool Success { get; protected init; }
    public string? Error { get; protected init; }
    public IReadOnlyList<string> Errors { get; protected init; } = [];

    public static ServiceResult Ok() => new() { Success = true };

    public static ServiceResult Fail(params string[] errors)
    {
        var list = errors.Where(e => !string.IsNullOrWhiteSpace(e)).ToArray();
        return new ServiceResult
        {
            Success = false,
            Errors = list,
            Error = list.FirstOrDefault() ?? "Възникна грешка."
        };
    }

    public static ServiceResult Fail(IEnumerable<string> errors) => Fail(errors.ToArray());
}

public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; private init; }

    public static ServiceResult<T> Ok(T data) => new() { Success = true, Data = data };

    public new static ServiceResult<T> Fail(params string[] errors)
    {
        var list = errors.Where(e => !string.IsNullOrWhiteSpace(e)).ToArray();
        return new ServiceResult<T>
        {
            Success = false,
            Errors = list,
            Error = list.FirstOrDefault() ?? "Възникна грешка."
        };
    }

    public new static ServiceResult<T> Fail(IEnumerable<string> errors) => Fail(errors.ToArray());
}
