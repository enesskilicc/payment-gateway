using PSP.APPLICATION.Abstractions;
using PSP.CONTRACTS;
using PSP.CORE.Authentication;
using PSP.INFRASTRUCTURE.Persistence;

namespace PSP.CORE;

public static class OperationEndPoints
{
    public static RouteHandlerBuilder MapOperation<TOperation, TRequest, TResponse>(this IEndpointRouteBuilder app,
        string operationName, params string[] allowedServices)
        where TOperation : class, IOperation<TRequest, TResponse>
        where TRequest : class
        where TResponse : class
    {
        return app.MapPost("/core/" + operationName,
            async (TRequest request, TOperation operation, PspDbContext dbContext, HttpContext httpContext,
                ServiceKeyAuthenticator serviceKeyAuthenticator, CurrentMerchant currentMerchant, CancellationToken cancellationToken) =>
            {
                var sKey = httpContext.Request.Headers[CoreHeaders.ServiceKey];

                var caller = serviceKeyAuthenticator.Authenticate(sKey);

                if (caller is null)
                    return Results.Unauthorized();
                
                
                if(!allowedServices.Contains(caller))
                    return Results.StatusCode(StatusCodes.Status403Forbidden);
                
                if (httpContext.Request.Headers.TryGetValue(CoreHeaders.MerchantId, out var merchantHeader))
                {
                    if (!Guid.TryParse(merchantHeader, out var merchantId))
                        throw new BadHttpRequestException($"{CoreHeaders.MerchantId} başlığı geçersiz!");

                    currentMerchant.Id = merchantId;
                }

                await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
                var response = await operation.ExecuteAsync(request, cancellationToken);
                if (response is null)
                    return Results.NotFound();

                await transaction.CommitAsync(cancellationToken);

                return Results.Ok(response);
            });
    }
}