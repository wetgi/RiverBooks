namespace RiverBooks.SharedKernel;

/// <summary>
/// Registry of side-effect hooks tied to the lifetime of a single <see cref="ITransactionalRequest"/>.
/// OnCommit hooks run after the handler returns successfully.
/// OnRollback hooks run in reverse registration order when the handler throws.
/// </summary>
public interface ITransactionContext
{
  void OnCommit(Func<CancellationToken, Task> action);
  void OnRollback(Func<CancellationToken, Task> action);
}
