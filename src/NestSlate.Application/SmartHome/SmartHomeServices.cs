using NestSlate.Application.Abstractions;

namespace NestSlate.Application.SmartHome;

/// <summary>What reading smart-home widgets needs, handed on as one to keep widget readers' signatures short.</summary>
/// <param name="Gateway">Talks to the systems.</param>
/// <param name="Protector">Decrypts the keys.</param>
internal sealed record SmartHomeServices(ISmartHomeGateway Gateway, ISecretProtector Protector);
