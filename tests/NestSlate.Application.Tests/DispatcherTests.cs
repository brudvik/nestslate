using Microsoft.Extensions.DependencyInjection;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Devices;

namespace NestSlate.Application.Tests;

public class DispatcherTests
{
    [Fact]
    public void AddApplication_registers_handlers_found_in_the_assembly()
    {
        var services = new ServiceCollection().AddApplication();

        Assert.Contains(services, d => d.ServiceType == typeof(ICommandHandler<RevokeDevice>));
        Assert.Contains(services, d => d.ServiceType == typeof(IDispatcher));
    }
}
