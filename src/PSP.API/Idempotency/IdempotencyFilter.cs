using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using PSP.API.Authentication;
using PSP.API.ExceptionHandling;
using PSP.CONTRACTS;
using PSP.CONTRACTS.Idempotency;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace PSP.API.Idempotency
{
    public class IdempotencyFilter : IAsyncActionFilter
    {
        private readonly CoreClient _coreClient;
        private readonly IOptions<JsonOptions> _options;
        private readonly IOptions<IdempotencyOptions> _idempotencyOptions;

        public IdempotencyFilter(CoreClient coreClient, IOptions<JsonOptions> options,
            IOptions<IdempotencyOptions> idempotencyOptions)
        {
            _coreClient = coreClient;
            _options = options;
            _idempotencyOptions = idempotencyOptions;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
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
            var idempotency = await _coreClient.BeginIdempotentRequestAsync(merchantId,
                new BeginIdempotentRequestRequest(key, requestHash), cancellationToken);

            switch (idempotency.Outcome)
            {
                case IdempotencyOutcome.Acquired:
                    await ExecuteAsync(merchantId, idempotency.RecordId!.Value, next);
                    break;

                case IdempotencyOutcome.InProgress:
                    context.Result = CreateProblem(context.HttpContext, "İstek işleniyor!",
                        "Aynı Idempotency-Key ile gönderilen istek hâlâ işleniyor. Biraz sonra tekrar deneyin.",
                        StatusCodes.Status409Conflict, ApiErrorCodes.IdempotencyRequestInProgress);
                    break;

                case IdempotencyOutcome.KeyReused:
                    context.Result = CreateProblem(context.HttpContext, "Key daha önce gelmiş!",
                        "Bu Idempotency-Key farklı içerikli bir istek için zaten kullanılmış.",
                        StatusCodes.Status422UnprocessableEntity, ApiErrorCodes.IdempotencyKeyReused);
                    break;

                case IdempotencyOutcome.Completed:
                    context.HttpContext.Response.Headers["Idempotent-Replayed"] = "true";
                    context.Result = new ContentResult
                    {
                        StatusCode = idempotency.ResponseStatusCode,
                        Content = idempotency.ResponseBody,
                        ContentType = "application/json"
                    };
                    break;

                default:
                    throw new InvalidOperationException($"Bilinmeyen idempotency sonucu: {idempotency.Outcome}");
            }
        }

        private async Task ExecuteAsync(Guid merchantId, Guid recordId, ActionExecutionDelegate next)
        {
            var executedContext = await next();

            if (executedContext.Exception is null && executedContext.Result is ObjectResult objectResult)
            {
                var statusCode = objectResult.StatusCode ?? StatusCodes.Status200OK;
                var body = JsonSerializer.Serialize(objectResult.Value, _options.Value.JsonSerializerOptions);

                await _coreClient.CompleteIdempotentRequestAsync(merchantId,
                    new CompleteIdempotentRequestRequest(recordId, statusCode, body), CancellationToken.None);
            }
            else
            {
                await _coreClient.ReleaseIdempotentRequestAsync(merchantId, recordId, CancellationToken.None);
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