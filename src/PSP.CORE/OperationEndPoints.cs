using PSP.APPLICATION.Abstractions;
using PSP.INFRASTRUCTURE.Persistence;

namespace PSP.CORE;

public static class OperationEndPoints
{
    public static RouteHandlerBuilder MapOperation<TOperation, TRequest, TResponse>(this IEndpointRouteBuilder app, string operationName)
        where TOperation : class, IOperation<TRequest, TResponse>
        where TRequest : class
        where TResponse : class
    {
        return app.MapPost("/core/" + operationName, async (TRequest request, TOperation operation,PspDbContext dbContext ,CancellationToken cancellationToken) =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            var response = await operation.ExecuteAsync(request, cancellationToken);
            if (response is null)
                return Results.NotFound();
            
            await transaction.CommitAsync(cancellationToken);
            
            return Results.Ok(response);
        });
    }
}