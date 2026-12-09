namespace QTKD.Api.Application.Services;

public enum BusinessError
{
    Invalid,
    NotFound,
    Conflict
}

public sealed class BusinessException(BusinessError error, string code, string message) : Exception(message)
{
    public BusinessError Error { get; } = error;
    public string Code { get; } = code;
}
