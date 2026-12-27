namespace PSP.APPLICATION.Abstractions;

public interface IOperation<TRequest,TResponse> where TResponse : class
{
    Task<TResponse?> ExecuteAsync(TRequest request,CancellationToken cancellationToken);
}