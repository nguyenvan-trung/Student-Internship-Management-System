namespace StudentSystem.Domain.Common.Exceptions;

public abstract class DomainException : Exception
{
    public string Code { get; }

    protected DomainException(string code, string message) : base(message)
    {
        Code = code;
    }
}

public sealed class BusinessRuleException : DomainException
{
    public BusinessRuleException(string message, string code = "business_rule_violation")
        : base(code, message) { }
}

public sealed class InvalidStateTransitionException : DomainException
{
    public InvalidStateTransitionException(string message, string code = "invalid_state_transition")
        : base(code, message) { }
}

public sealed class NotFoundException : DomainException
{
    public NotFoundException(string message, string code = "resource_not_found")
        : base(code, message) { }
}

public sealed class ForbiddenException : DomainException
{
    public ForbiddenException(string message, string code = "forbidden")
        : base(code, message) { }
}

public sealed class ConflictException : DomainException
{
    public ConflictException(string message, string code = "conflict")
        : base(code, message) { }
}

public sealed class UnauthorizedException : DomainException
{
    public UnauthorizedException(string message, string code = "unauthorized")
        : base(code, message) { }
}
