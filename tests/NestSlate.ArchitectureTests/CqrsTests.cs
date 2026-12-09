using System.Reflection;
using NestSlate.Application;
using NestSlate.Application.Abstractions;

namespace NestSlate.ArchitectureTests;

/// <summary>
/// Rules for CQRS and layering: commands and queries are sealed records with exactly one internal sealed handler;
/// the domain depends on nothing; the application layer does not know the database provider, Identity or the web.
/// </summary>
public sealed class CqrsTests
{
    private static readonly Assembly ApplicationAssembly = typeof(DependencyInjection).Assembly;
    private static readonly Type[] Types = ApplicationAssembly.GetTypes();

    private static IEnumerable<Type> Messages => Types.Where(t => t.IsClass && !t.IsAbstract && t.GetInterfaces().Any(IsMessage));

    private static bool IsMessage(Type i) => i == typeof(ICommand) || (i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IQuery<>));

    private static bool IsHandler(Type i) => i.IsGenericType &&
        (i.GetGenericTypeDefinition() == typeof(ICommandHandler<>) || i.GetGenericTypeDefinition() == typeof(IQueryHandler<,>));

    /// <summary>Every command and query is a public sealed record (records have a compiler-generated EqualityContract).</summary>
    [Fact]
    public void Commands_and_queries_are_sealed_records()
    {
        var wrong = Messages.Where(t => !t.IsSealed || !t.IsPublic || t.GetProperty("EqualityContract", BindingFlags.NonPublic | BindingFlags.Instance) is null);
        Assert.Empty(wrong.Select(t => t.FullName));
    }

    /// <summary>Every command and query has exactly one handler.</summary>
    [Fact]
    public void Every_command_and_query_has_exactly_one_handler()
    {
        var handled = Types.SelectMany(t => t.GetInterfaces().Where(IsHandler)).Select(i => i.GetGenericArguments()[0]).ToList();
        var wrong = Messages.Where(m => handled.Count(h => h == m) != 1).Select(m => $"{m.Name}: {handled.Count(h => h == m)} handler(s)");
        Assert.Empty(wrong);
    }

    /// <summary>Handlers are internal and sealed: only the dispatcher calls them.</summary>
    [Fact]
    public void Handlers_are_internal_and_sealed()
    {
        var wrong = Types.Where(t => t.GetInterfaces().Any(IsHandler) && (t.IsPublic || !t.IsSealed)).Select(t => t.FullName);
        Assert.Empty(wrong);
    }

    /// <summary>The domain references no other NestSlate project and no framework beyond the base library.</summary>
    [Fact]
    public void Domain_has_no_dependencies()
    {
        var references = typeof(NestSlate.Domain.Common.AggregateRoot).Assembly.GetReferencedAssemblies().Select(a => a.Name!);
        Assert.DoesNotContain(references, n => n.StartsWith("NestSlate", StringComparison.Ordinal) || n.StartsWith("Microsoft.", StringComparison.Ordinal));
    }

    /// <summary>The application layer knows neither the infrastructure, the database provider, Identity nor ASP.NET Core.</summary>
    [Fact]
    public void Application_does_not_depend_on_infrastructure_or_web()
    {
        var forbidden = new[] { "NestSlate.Infrastructure", "NestSlate.Api", "MySql.", "Microsoft.AspNetCore." };
        var references = ApplicationAssembly.GetReferencedAssemblies().Select(a => a.Name!);
        Assert.DoesNotContain(references, n => forbidden.Any(f => n.StartsWith(f, StringComparison.Ordinal)));
    }
}
