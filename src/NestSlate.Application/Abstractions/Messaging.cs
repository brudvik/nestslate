namespace NestSlate.Application.Abstractions;

/// <summary>A command changes state and returns nothing.</summary>
public interface ICommand;

/// <summary>A query reads state and returns <typeparamref name="TResult"/>.</summary>
public interface IQuery<TResult>;

public interface ICommandHandler<in TCommand> where TCommand : ICommand
{
    Task Handle(TCommand command, CancellationToken ct);
}

public interface IQueryHandler<in TQuery, TResult> where TQuery : IQuery<TResult>
{
    Task<TResult> Handle(TQuery query, CancellationToken ct);
}

/// <summary>Thin in-house dispatcher (instead of MediatR, which is commercially licensed from v13).</summary>
public interface IDispatcher
{
    Task Send<TCommand>(TCommand command, CancellationToken ct = default) where TCommand : ICommand;
    Task<TResult> Query<TQuery, TResult>(TQuery query, CancellationToken ct = default) where TQuery : IQuery<TResult>;
}
