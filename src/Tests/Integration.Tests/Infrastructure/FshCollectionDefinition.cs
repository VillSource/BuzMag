namespace Integration.Tests.Infrastructure;

[CollectionDefinition(Name)]
public sealed class FshCollectionDefinition : ICollectionFixture<FshWebApplicationFactory>
{
    public const string Name = "FshIntegration";
}

// These tests persist unreachable tenant databases. Keep them out of the catalog
// used by other test hosts and serialize access to process-wide Hangfire state.
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class FailedProvisioningCollectionDefinition : ICollectionFixture<FshWebApplicationFactory>
{
    public const string Name = "FailedProvisioning";
}
