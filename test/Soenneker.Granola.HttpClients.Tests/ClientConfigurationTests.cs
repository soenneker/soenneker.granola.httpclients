using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Utils.HttpClientCache;

namespace Soenneker.Granola.HttpClients.Tests;

public sealed class ClientConfigurationTests
{
    [Test]
    public async Task CachedClientAndNewProviderUseIndependentSettings(CancellationToken cancellationToken)
    {
        using var cache = new HttpClientCache();
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        config["Granola:ApiKey"] = "sample";

        await using var first = new GranolaOpenApiHttpClient(cache, config);
        var original = await first.Get(cancellationToken);
        if (original.BaseAddress != new Uri("https://public-api.granola.ai"))
            throw new InvalidOperationException("Unexpected initial endpoint.");
        if (original.DefaultRequestHeaders.GetValues("Authorization").Single() != "Bearer sample")
            throw new InvalidOperationException("Unexpected default header.");

        config["Granola:ClientBaseUrl"] = "https://override.invalid/api/";
        config["Granola:AuthHeaderName"] = "X-Example";
        config["Granola:AuthHeaderValueTemplate"] = "key-{token}-{token}";
        if (!ReferenceEquals(original, await first.Get(cancellationToken)))
            throw new InvalidOperationException("The cached client changed.");

        await using var second = new GranolaOpenApiHttpClient(cache, config);
        var client = await second.Get(cancellationToken);
        if (ReferenceEquals(original, client) || client.BaseAddress != new Uri("https://override.invalid/api/"))
            throw new InvalidOperationException("New provider did not use the configured endpoint.");
        if (client.DefaultRequestHeaders.GetValues("X-Example").Single() != "key-sample-sample")
            throw new InvalidOperationException("Custom token substitution failed.");
    }
}
