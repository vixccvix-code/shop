using Microsoft.Extensions.DependencyInjection;
using Shop.Application;

namespace Shop.Application.Tests;

public class DependencyInjectionTests
{
    [Fact]
    public void AddApplication_registers_on_the_same_collection()
    {
        var services = new ServiceCollection();

        var returned = services.AddApplication();

        Assert.Same(services, returned);
    }
}
