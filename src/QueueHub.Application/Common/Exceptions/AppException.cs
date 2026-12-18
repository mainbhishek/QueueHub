namespace QueueHub.Application.Common.Exceptions;

public abstract class AppException : Exception
{
    public int StatusCode { get; }
    protected AppException(string message, int statusCode) : base(message) => StatusCode = statusCode;
}

public sealed class NotFoundException : AppException { public NotFoundException(string m) : base(m, 404) { } }
public sealed class ValidationAppException : AppException { public ValidationAppException(string m) : base(m, 400) { } }
public sealed class ConflictException : AppException { public ConflictException(string m) : base(m, 409) { } }
public sealed class ForbiddenAppException : AppException { public ForbiddenAppException(string m) : base(m, 403) { } }
public sealed class UnauthorizedAppException : AppException { public UnauthorizedAppException(string m) : base(m, 401) { } }
