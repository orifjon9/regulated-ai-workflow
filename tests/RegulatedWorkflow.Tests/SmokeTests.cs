using Microsoft.AspNetCore.Mvc.Testing;

namespace RegulatedWorkflow.Tests;

public class SmokeTests
{
    [Fact]
    public void Solution_Builds()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        Assert.NotNull(client);
    }
}
