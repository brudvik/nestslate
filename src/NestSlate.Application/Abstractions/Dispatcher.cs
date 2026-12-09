using Microsoft.Extensions.DependencyInjection;

namespace NestSlate.Application.Abstractions;

internal sealed class Dispatcher(IServiceProvider services) : IDispatcher
{
    public Task Send<TCommand>(TCommand command, CancellationToken ct = default) where TCommand : ICommand
        => services.GetRequiredService<ICommandHandler<TCommand>>().Handle(command, ct);

    public Task<TResult> Query<TQuery, TResult>(TQuery query, CancellationToken ct = default) where TQuery : IQuery<TResult>
        => services.GetRequiredService<IQueryHandler<TQuery, TResult>>().Handle(query, ct);
}
