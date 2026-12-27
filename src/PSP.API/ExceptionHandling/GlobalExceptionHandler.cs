using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PSP.CONTRACTS;
using PSP.DOMAIN.Exceptions;

namespace PSP.API.ExceptionHandling
{
    public sealed class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;
        private readonly IProblemDetailsService _problemDetailsService;
        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IProblemDetailsService problemDetailsService)
        {
            _logger = logger;
            _problemDetailsService = problemDetailsService;
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            var (statusCode, title) = exception switch
            {
                CoreException { StatusCode: 400 or 409 or 422 } core => (core.StatusCode, core.Title ?? "Geçersiz istek!"),
                DomainValidationException => (StatusCodes.Status400BadRequest, "Geçersiz istek!"),
                DomainConflictException => (StatusCodes.Status409Conflict, "İşlem mevcut durumla çakışıyor!"),
                DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Kayıt az önce değişti!"),
                _ => (StatusCodes.Status500InternalServerError, "Sunucu hatası!")

            };

            if (statusCode == StatusCodes.Status500InternalServerError)
                _logger.LogError(exception, "Sunucu hatası!");
            else
                _logger.LogWarning("İstemci hatası ({StatusCode}): {Message}", statusCode, exception.Message);

            var problemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = exception switch
                {
                    DbUpdateConcurrencyException => "Kayıt bu sırada başka bir istek tarafından değiştirildi. Aynı Idempotency-Key ile tekrar deneyin.",
                    DomainException => exception.Message,
                    CoreException { StatusCode: 400 or 409 or 422, Detail: not null } core => core.Detail,
                    _ => "İşleminiz gerçekleştirilirken beklenmeyen bir hata oluştu!"
                }

            };

            if (exception is DomainException domainException)
                problemDetails.Extensions["code"] = domainException.Code;
            
            else if (exception is CoreException { StatusCode: 400 or 409 or 422, Code: not null } coreException)
                problemDetails.Extensions["code"] = coreException.Code;

            else if (exception is DbUpdateConcurrencyException)
                problemDetails.Extensions["code"] = ApiErrorCodes.ConcurrentModification;


            httpContext.Response.StatusCode = statusCode;

            return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = problemDetails,
                Exception = exception
            });
        }
    }
}
