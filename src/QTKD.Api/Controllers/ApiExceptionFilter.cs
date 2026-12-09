using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using QTKD.Api.Application.Services;

namespace QTKD.Api.Controllers;

public sealed class ApiExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var problem = context.Exception switch
        {
            BusinessException ex => CreateProblem(ex.Error switch
            {
                BusinessError.Invalid => StatusCodes.Status400BadRequest,
                BusinessError.NotFound => StatusCodes.Status404NotFound,
                _ => StatusCodes.Status409Conflict
            }, ex.Code, ex.Message),
            DbUpdateConcurrencyException => CreateProblem(StatusCodes.Status409Conflict,
                "CONCURRENT_UPDATE", "Dữ liệu đã thay đổi. Hãy đọc lại trạng thái trước khi thử lại."),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } }
                => CreateProblem(StatusCodes.Status409Conflict, "DUPLICATE_CODE", "Mã đã tồn tại."),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } }
                => CreateProblem(StatusCodes.Status409Conflict, "REFERENCE_CHANGED", "Dữ liệu liên kết đã thay đổi."),
            _ => null
        };

        if (problem is null)
        {
            return;
        }

        context.Result = new ObjectResult(problem) { StatusCode = problem.Status };
        context.ExceptionHandled = true;
    }

    private static ProblemDetails CreateProblem(int status, string code, string detail) => new()
    {
        Status = status,
        Title = "Không thể thực hiện yêu cầu.",
        Detail = detail,
        Extensions = { ["code"] = code }
    };
}
