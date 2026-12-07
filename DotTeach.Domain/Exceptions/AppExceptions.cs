namespace DotTeach.Domain.Exceptions;

public abstract class BaseAppException : Exception
{
    public int StatusCode { get; }
    public List<string>? Errors { get; }

    protected BaseAppException(string message, int statusCode, List<string>? errors = null)
        : base(message)
    {
        StatusCode = statusCode;
        Errors = errors;
    }
}

public class BadRequestException : BaseAppException
{
    public BadRequestException(string message, List<string>? errors = null)
        : base(message, 400, errors) { }
}

public class UnauthorizedException : BaseAppException
{
    public UnauthorizedException(string message = "Unauthorized access.")
        : base(message, 401) { }
}

public class ForbiddenException : BaseAppException
{
    public ForbiddenException(string message = "You do not have permission to perform this action.")
        : base(message, 403) { }
}

public class NotFoundException : BaseAppException
{
    public NotFoundException(string entityName, object key)
        : base($"{entityName} with identifier ({key}) was not found.", 404) { }

    public NotFoundException(string message)
        : base(message, 404) { }
}

public class ConflictException : BaseAppException
{
    public ConflictException(string message)
        : base(message, 409) { }
}