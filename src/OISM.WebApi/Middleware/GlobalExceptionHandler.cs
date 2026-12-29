using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace OISM.WebApi.Middleware;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, type, code, detail) = MapException(exception);

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(
                exception,
                "Unhandled exception for {Method} {Path}",
                httpContext.Request.Method,
                httpContext.Request.Path);
        }
        else
        {
            logger.LogWarning(
                "Handled exception ({StatusCode}, {Code}): {Message}",
                statusCode,
                code,
                exception.Message);
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Type = type,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        problemDetails.Extensions["code"] = code;
        problemDetails.Extensions["traceId"] = httpContext.TraceIdentifier;

        if (exception is ValidationException validationException)
        {
            problemDetails.Extensions["errors"] = validationException.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
        }

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(
            problemDetails,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: cancellationToken);

        return true;
    }

    private static (int StatusCode, string Title, string Type, string Code, string Detail) MapException(Exception exception)
    {
        return exception switch
        {
            ValidationException => (
                StatusCodes.Status400BadRequest,
                "Validation Failed",
                "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                "VALIDATION_ERROR",
                "Một hoặc nhiều dữ liệu đầu vào không hợp lệ."),

            ArgumentException ex => (
                StatusCodes.Status400BadRequest,
                "Bad Request",
                "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                "INVALID_ARGUMENT",
                ex.Message),

            UnauthorizedAccessException ex => MapUnauthorized(ex.Message),

            KeyNotFoundException ex => MapNotFound(ex.Message),

            InvalidOperationException ex when ex.Message.StartsWith("DUPLICATE_RESOURCE", StringComparison.OrdinalIgnoreCase) => (
                StatusCodes.Status409Conflict,
                "Conflict",
                "https://tools.ietf.org/html/rfc9110#section-15.5.10",
                "DUPLICATE_RESOURCE",
                ExtractDetail(ex.Message, "DUPLICATE_RESOURCE", "Tài nguyên đã tồn tại.")),

            InvalidOperationException ex when ex.Message.StartsWith("BUSINESS_RULE_VIOLATION", StringComparison.OrdinalIgnoreCase) => (
                StatusCodes.Status422UnprocessableEntity,
                "Unprocessable Entity",
                "https://tools.ietf.org/html/rfc9110#section-15.5.21",
                "BUSINESS_RULE_VIOLATION",
                ExtractDetail(ex.Message, "BUSINESS_RULE_VIOLATION", "Yêu cầu vi phạm quy tắc nghiệp vụ.")),

            _ => (
                StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                "https://tools.ietf.org/html/rfc9110#section-15.6.1",
                "INTERNAL_SERVER_ERROR",
                "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.")
        };
    }

    private static (int, string, string, string, string) MapUnauthorized(string message)
    {
        const int status = StatusCodes.Status401Unauthorized;
        const string title = "Unauthorized";
        const string type = "https://tools.ietf.org/html/rfc9110#section-15.5.2";

        if (message.StartsWith("AUTH_ACCOUNT_LOCKED", StringComparison.OrdinalIgnoreCase))
            return (status, title, type, "AUTH_ACCOUNT_LOCKED", ExtractDetail(message, "AUTH_ACCOUNT_LOCKED", "Tài khoản đang bị tạm khóa."));

        if (string.Equals(message, "AUTH_INVALID_CREDENTIALS", StringComparison.OrdinalIgnoreCase))
            return (status, title, type, "AUTH_INVALID_CREDENTIALS", "Thông tin đăng nhập không hợp lệ.");

        if (string.Equals(message, "AUTH_TOKEN_EXPIRED", StringComparison.OrdinalIgnoreCase))
            return (status, title, type, "AUTH_TOKEN_EXPIRED", "Phiên đăng nhập đã hết hạn hoặc không hợp lệ.");

        if (string.Equals(message, "AUTH_TENANT_REQUIRED", StringComparison.OrdinalIgnoreCase))
            return (status, title, type, "AUTH_TENANT_REQUIRED", "Thiếu thông tin ngữ cảnh cửa hàng (TenantId).");

        return (status, title, type, "UNAUTHORIZED", message);
    }

    private static (int, string, string, string, string) MapNotFound(string message)
    {
        const int status = StatusCodes.Status404NotFound;
        const string title = "Not Found";
        const string type = "https://tools.ietf.org/html/rfc9110#section-15.5.5";

        if (message.StartsWith("RESOURCE_NOT_FOUND", StringComparison.OrdinalIgnoreCase))
            return (status, title, type, "RESOURCE_NOT_FOUND", ExtractDetail(message, "RESOURCE_NOT_FOUND", "Không tìm thấy tài nguyên yêu cầu."));

        return (status, title, type, "RESOURCE_NOT_FOUND", message);
    }

    private static string ExtractDetail(string message, string prefix, string fallback)
    {
        if (message.Length <= prefix.Length)
            return fallback;

        var remainder = message[prefix.Length..].TrimStart(':', ' ', '-').Trim();
        return string.IsNullOrWhiteSpace(remainder) ? fallback : remainder;
    }
}