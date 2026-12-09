using Microsoft.EntityFrameworkCore;
using NestSlate.Domain.Devices;
using NestSlate.Domain.Families;

namespace NestSlate.Application.Abstractions;

/// <summary>The write model as the application layer sees it. Implemented by the EF Core context in Infrastructure.</summary>
public interface INestSlateDb
{
    DbSet<Family> Families { get; }
    DbSet<Device> Devices { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
