using Microsoft.Extensions.DependencyInjection;

namespace NestSlate.Application.Abstractions;

/// <summary>Resolves the single handler for a command or query from the current DI scope and invokes it.</summary>
/// <param name="services">The scoped service provider of the current request or job.</param>
internal sealed class Dispatcher(IServiceProvider services) : IDispatcher
{
    /// <inheritdoc />
    public Task Send<TCommand>(TCommand command, CancellationToken ct = default) where TCommand : ICommand
        => services.GetRequiredService<ICommandHandler<TCommand>>().Handle(command, ct);

    /// <inheritdoc />
    public Task<TResult> Query<TQuery, TResult>(TQuery query, CancellationToken ct = default) where TQuery : IQuery<TResult>
        => services.GetRequiredService<IQueryHandler<TQuery, TResult>>().Handle(query, ct);
}
