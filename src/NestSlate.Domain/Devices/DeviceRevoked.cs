using NestSlate.Domain.Common;

namespace NestSlate.Domain.Devices;

/// <summary>
/// A display lost its access. The publisher tells the display over SignalR, which locks it and shows a new QR code.
/// </summary>
/// <param name="DeviceId">The revoked device.</param>
/// <param name="FamilyId">The family the device belonged to.</param>
/// <param name="OccurredAtUtc">When access was revoked, in UTC.</param>
public sealed record DeviceRevoked(Guid DeviceId, Guid FamilyId, DateTime OccurredAtUtc) : IDomainEvent;
