using System.Net;
using System.Text.Json;
using FluentValidation;
using StudentSystem.Api.Contracts.Common;
using StudentSystem.Domain.Common.Exceptions;

namespace StudentSystem.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var traceId = context.TraceIdentifier;

        var (statusCode, code, message, errors) = exception switch
        {
            ValidationException valEx => (
                (int)HttpStatusCode.BadRequest,
                "validation_failed",
                "Dữ liệu đầu vào không hợp lệ. Vui lòng kiểm tra lại.",
                valEx.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())),

            BusinessRuleException brEx => (
                (int)HttpStatusCode.BadRequest,
                brEx.Code,
                brEx.Message,
                (Dictionary<string, string[]>?)null),

            UnauthorizedException unEx => (
                (int)HttpStatusCode.Unauthorized,
                unEx.Code,
                unEx.Message,
                null),

            ForbiddenException fbEx => (
                (int)HttpStatusCode.Forbidden,
                fbEx.Code,
                fbEx.Message,
                null),

            NotFoundException nfEx => (
                (int)HttpStatusCode.NotFound,
                nfEx.Code,
                nfEx.Message,
                null),

            InvalidStateTransitionException stEx => (
                (int)HttpStatusCode.Conflict,
                stEx.Code,
                stEx.Message,
                null),

            ConflictException cfEx => (
                (int)HttpStatusCode.Conflict,
                cfEx.Code,
                cfEx.Message,
                null),

            _ => (
                (int)HttpStatusCode.InternalServerError,
                "internal_server_error",
                "Đã xảy ra lỗi không dự kiến. Vui lòng thử lại sau.",
                null)
        };

        if (statusCode >= 500)
        {
            _logger.LogError(exception, "Unhandled exception occurred. TraceId={TraceId}", traceId);
        }
        else
        {
            _logger.LogWarning("Handled business/client error {Code} ({StatusCode}). TraceId={TraceId}", code, statusCode, traceId);
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var response = new ApiErrorResponse(code, message, traceId, errors);
        await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
    }
}
