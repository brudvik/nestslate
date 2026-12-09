namespace NestSlate.Application.Abstractions;

/// <summary>
/// A command: an intent to change state, for example <c>RevokeDevice</c>. Commands are sealed records named in the
/// imperative, return nothing, and have exactly one <see cref="ICommandHandler{TCommand}"/>.
/// </summary>
public interface ICommand;

/// <summary>
/// A query: a request to read state without changing it. Queries are sealed records and have exactly one
/// <see cref="IQueryHandler{TQuery, TResult}"/>.
/// </summary>
/// <typeparam name="TResult">What the query returns.</typeparam>
public interface IQuery<TResult>;

/// <summary>Executes one command type. Handlers are <c>internal sealed</c> and registered automatically.</summary>
/// <typeparam name="TCommand">The command handled.</typeparam>
public interface ICommandHandler<in TCommand> where TCommand : ICommand
{
    /// <summary>Validates, checks permissions, applies the change and saves it as one unit of work.</summary>
    /// <param name="command">The command to execute.</param>
    /// <param name="ct">Cancels the operation.</param>
    Task Handle(TCommand command, CancellationToken ct);
}

/// <summary>Answers one query type. Handlers are <c>internal sealed</c> and registered automatically.</summary>
/// <typeparam name="TQuery">The query answered.</typeparam>
/// <typeparam name="TResult">What the query returns.</typeparam>
public interface IQueryHandler<in TQuery, TResult> where TQuery : IQuery<TResult>
{
    /// <summary>Reads and returns the answer. Must not change state.</summary>
    /// <param name="query">The query to answer.</param>
    /// <param name="ct">Cancels the operation.</param>
    /// <returns>The answer.</returns>
    Task<TResult> Handle(TQuery query, CancellationToken ct);
}

/// <summary>
/// Sends commands and queries to their handlers. A thin in-house dispatcher instead of MediatR, which is
/// commercially licensed from version 13. Endpoints and workers use this; they never call handlers directly.
/// </summary>
public interface IDispatcher
{
    /// <summary>Executes a command through its single handler.</summary>
    /// <typeparam name="TCommand">The command type.</typeparam>
    /// <param name="command">The command to execute.</param>
    /// <param name="ct">Cancels the operation.</param>
    Task Send<TCommand>(TCommand command, CancellationToken ct = default) where TCommand : ICommand;

    /// <summary>Answers a query through its single handler.</summary>
    /// <typeparam name="TQuery">The query type.</typeparam>
    /// <typeparam name="TResult">What the query returns.</typeparam>
    /// <param name="query">The query to answer.</param>
    /// <param name="ct">Cancels the operation.</param>
    /// <returns>The answer.</returns>
    Task<TResult> Query<TQuery, TResult>(TQuery query, CancellationToken ct = default) where TQuery : IQuery<TResult>;
}
