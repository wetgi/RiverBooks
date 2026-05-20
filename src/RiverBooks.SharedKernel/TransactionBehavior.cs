using Mediator;
using Microsoft.Extensions.Logging;

namespace RiverBooks.SharedKernel;

public class TransactionBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
  where TRequest : IMessage
{
  private readonly TransactionContext _context;
  private readonly ILogger<TransactionBehavior<TRequest, TResponse>> _logger;

  public TransactionBehavior(
    TransactionContext context,
    ILogger<TransactionBehavior<TRequest, TResponse>> logger)
  {
    _context = context;
    _logger = logger;
  }

  public async ValueTask<TResponse> Handle(
    TRequest request,
    MessageHandlerDelegate<TRequest, TResponse> next,
    CancellationToken cancellationToken)
  {
    if (request is not ITransactionalRequest)
    {
      return await next(request, cancellationToken);
    }

    try
    {
      var response = await next(request, cancellationToken);
      await _context.RunCommitAsync(_logger, cancellationToken);
      return response;
    }
    catch
    {
      // Use CancellationToken.None: if the original request was cancelled we still want cleanup to run.
      await _context.RunRollbackAsync(_logger, CancellationToken.None);
      throw;
    }
  }
}
