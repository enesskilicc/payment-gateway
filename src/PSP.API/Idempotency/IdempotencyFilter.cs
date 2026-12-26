using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using PSP.API.Authentication;
using PSP.API.ExceptionHandling;
using PSP.APPLICATION.Abstractions;
using PSP.APPLICATION.Idempotency;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using PSP.INFRASTRUCTURE.Persistence;

namespace PSP.API.Idempotency
{
    public class IdempotencyFilter : IAsyncActionFilter
    {
        private readonly IIdempotencyRepository _idempotencyRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IOptions<JsonOptions> _options;
        private readonly IOptions<IdempotencyOptions> _idempotencyOptions;
        private readonly TimeProvider _timeProvider;

        public IdempotencyFilter(IIdempotencyRepository idempotencyRepository, IUnitOfWork unitOfWork,
            IOptions<JsonOptions> options, IOptions<IdempotencyOptions> idempotencyOptions,
            TimeProvider timeProvider)
        {
            _idempotencyRepository = idempotencyRepository;
            _unitOfWork = unitOfWork;
            _options = options;
            _idempotencyOptions = idempotencyOptions;
            _timeProvider = timeProvider;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            bool acquired = false;
            const string HeaderName = "Idempotency-Key";

            if (!context.HttpContext.Request.Headers.TryGetValue(HeaderName, out var values))
            {
                context.Result = CreateProblem(context.HttpContext, "Geçersiz istek!",
                    "Bu istek için Idempotency-Key başlığı zorunludur.", StatusCodes.Status400BadRequest,
                    ApiErrorCodes.IdempotencyKeyRequired);
                return;
            }

            var key = values.ToString();

            if (string.IsNullOrWhiteSpace(key) || key.Length > 255)
            {
                context.Result = CreateProblem(context.HttpContext, "Geçersiz istek!",
                    "Idempotency-Key boş olamaz ve en fazla 255 karakter olabilir.", StatusCodes.Status400BadRequest,
                    ApiErrorCodes.InvalidIdempotencyKey);
                return;
            }

            var requestHash = ComputeRequestHash(context);
            var merchantId = context.HttpContext.User.GetMerchantId();
            var cancellationToken = context.HttpContext.RequestAborted;
            var existingIdempotency = await _idempotencyRepository.GetAsync(merchantId, key, cancellationToken);

            if (existingIdempotency is not null && existingIdempotency.ExpiresAt <= _timeProvider.GetUtcNow())
            {
                await _idempotencyRepository.DeleteAsync(existingIdempotency.Id, cancellationToken);
                existingIdempotency = null;
            }

            if (existingIdempotency is null)
            {
                var record = new IdempotencyRecord(merchantId, key, requestHash, _timeProvider.GetUtcNow());
                try
                {
                    await _idempotencyRepository.AddAsync(record, cancellationToken);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                    acquired = true;
                }
                catch (DbUpdateException ex) when (ex.IsUniqueViolation())
                {
                    _idempotencyRepository.Remove(record);
                    existingIdempotency = await _idempotencyRepository.GetAsync(merchantId, key, cancellationToken);
                }

                if (acquired)
                {
                    var actionExecutedContext = await next();
                    cancellationToken = CancellationToken.None;

                    if (actionExecutedContext.Exception is not null)
                    {
                        await _idempotencyRepository.DeleteAsync(record.Id, cancellationToken);
                    }
                    else if (actionExecutedContext.Result is ObjectResult objectResult)
                    {
                        var statusCode = objectResult.StatusCode ?? StatusCodes.Status200OK;
                        var body = JsonSerializer.Serialize(objectResult.Value, _options.Value.JsonSerializerOptions);

                        record.Complete(statusCode, body);
                        await _unitOfWork.SaveChangesAsync(cancellationToken);
                    }
                    else
                    {
                        await _idempotencyRepository.DeleteAsync(record.Id, cancellationToken);
                    }

                    return;
                }
            }

            if (existingIdempotency is null)
            {
                context.Result = CreateProblem(context.HttpContext, "İstek işleniyor!",
                    "Aynı Idempotency-Key ile gönderilen istek hâlâ işleniyor. Biraz sonra tekrar deneyin.",
                    StatusCodes.Status409Conflict, ApiErrorCodes.IdempotencyRequestInProgress);
            }
            else if (existingIdempotency.RequestHash != requestHash)
            {
                context.Result = CreateProblem(context.HttpContext, "Key daha önce gelmiş!",
                    "Bu Idempotency-Key farklı içerikli bir istek için zaten kullanılmış.",
                    StatusCodes.Status422UnprocessableEntity, ApiErrorCodes.IdempotencyKeyReused);
            }
            else if (existingIdempotency.Status == IdempotencyStatus.InProgress)
            {
                context.Result = CreateProblem(context.HttpContext, "İstek işleniyor!",
                    "Aynı Idempotency-Key ile gönderilen istek hâlâ işleniyor. Biraz sonra tekrar deneyin.",
                    StatusCodes.Status409Conflict, ApiErrorCodes.IdempotencyRequestInProgress);
            }
            else
            {
                context.HttpContext.Response.Headers["Idempotent-Replayed"] = "true";
                context.Result = new ContentResult
                {
                    StatusCode = existingIdempotency.ResponseStatusCode,
                    Content = existingIdempotency.ResponseBody,
                    ContentType = "application/json"
                };
            }
        }

        private string ComputeRequestHash(ActionExecutingContext context)
        {
            var hashKey = Convert.FromBase64String(_idempotencyOptions.Value.HashKey);
            var arguments = context.ActionArguments.Where(x => x.Value is not CancellationToken).ToDictionary();

            var hashVal =
                $"{context.HttpContext.Request.Method}|{context.HttpContext.Request.Path}|{JsonSerializer.Serialize(arguments)}";
            
            byte[] bytes = Encoding.UTF8.GetBytes(hashVal);

            var hash = HMACSHA256.HashData(hashKey, bytes);

            return Convert.ToHexString(hash);
        }

        private static ObjectResult CreateProblem(HttpContext context, string title, string detail, int statusCode,
            string code)
        {
            var factory = context.RequestServices.GetRequiredService<ProblemDetailsFactory>();

            var problemDetails = factory.CreateProblemDetails(
                context,
                statusCode: statusCode,
                title: title,
                detail: detail);

            problemDetails.Extensions["code"] = code;

            return new ObjectResult(problemDetails)
            {
                StatusCode = statusCode,
                ContentTypes = { "application/problem+json" }
            };
        }
    }
}