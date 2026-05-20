using Microsoft.Extensions.Logging;

namespace RiverBooks.SharedKernel;

internal sealed class TransactionContext : ITransactionContext
{
  private readonly List<Func<CancellationToken, Task>> _onCommit = new();
  private readonly List<Func<CancellationToken, Task>> _onRollback = new();

  public void OnCommit(Func<CancellationToken, Task> action) => _onCommit.Add(action);

  public void OnRollback(Func<CancellationToken, Task> action) => _onRollback.Add(action);

  internal async Task RunCommitAsync(ILogger logger, CancellationToken cancellationToken)
  {
    foreach (var action in _onCommit)
    {
      try
      {
        await action(cancellationToken);
      }
      catch (Exception ex)
      {
        // DB commit already happened — log and continue so remaining hooks still run.
        logger.LogError(ex, "OnCommit hook failed");
      }
    }
  }

  internal async Task RunRollbackAsync(ILogger logger, CancellationToken cancellationToken)
  {
    for (int i = _onRollback.Count - 1; i >= 0; i--)
    {
      try
      {
        await _onRollback[i](cancellationToken);
      }
      catch (Exception ex)
      {
        logger.LogError(ex, "OnRollback hook failed");
      }
    }
  }
}
