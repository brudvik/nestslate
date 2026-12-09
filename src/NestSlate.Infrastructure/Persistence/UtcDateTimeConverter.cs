using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace NestSlate.Infrastructure.Persistence;

/// <summary>
/// Marks every DateTime read from MySQL as UTC. DATETIME(6) has no time zone, so the provider returns
/// <see cref="DateTimeKind.Unspecified"/>, which JSON writes without <c>Z</c> and browsers then read as local time
/// (an hour wrong in Norway in winter). Everything NestSlate stores is UTC, so the kind is simply set on the way in.
/// </summary>
internal sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v,
    v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
