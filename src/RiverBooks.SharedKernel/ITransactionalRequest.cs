using Mediator;

namespace RiverBooks.SharedKernel;

/// <summary>
/// Marker for Mediator commands that should run inside a <see cref="TransactionContext"/>
/// so they can register OnCommit / OnRollback compensation hooks.
/// Queries should not implement this — they pay no behavior overhead.
/// </summary>
public interface ITransactionalRequest : IMessage { }
