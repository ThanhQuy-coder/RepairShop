using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace RepairShop.IntegrationTests.Api;

[Collection(nameof(IntegrationTestCollection))]
public sealed class ApiRouteContractSnapshotTests(CustomWebApplicationFactory factory)
{
    private static string SnapshotPath =>
        Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "Api", "api-routes.snapshot.txt"));

    [Fact]
    public void ApiRoutes_ShouldMatchApprovedBaselineSnapshot()
    {
        var endpointDataSource = factory.Services.GetRequiredService<EndpointDataSource>();

        var routes = endpointDataSource.Endpoints
            .OfType<RouteEndpoint>()
            .Select(endpoint =>
            {
                var methods = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods
                    ?? ["ANY"];
                var pattern = NormalizePattern(endpoint.RoutePattern.RawText ?? string.Empty);
                var policies = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>()
                    .Select(a => a.Policy ?? (string.IsNullOrEmpty(a.Roles) ? "Authenticated" : $"Roles:{a.Roles}"))
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(p => p, StringComparer.Ordinal)
                    .ToList();
                var allowAnonymous = endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null;
                var rateLimit = endpoint.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;

                var authPart = allowAnonymous
                    ? "AllowAnonymous"
                    : policies.Count > 0 ? string.Join(",", policies) : "None";
                var rlPart = rateLimit is null ? string.Empty : $" | RL:{rateLimit}";

                return methods.Select(m => $"{m.ToUpperInvariant()} {pattern} | Auth:{authPart}{rlPart}");
            })
            .SelectMany(x => x)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToList();

        routes.Should().NotBeEmpty("API must expose controller endpoints");

        var snapshotContent = string.Join(Environment.NewLine, routes) + Environment.NewLine;

        if (!File.Exists(SnapshotPath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SnapshotPath)!);
            File.WriteAllText(SnapshotPath, snapshotContent);
            return;
        }

        var expected = File.ReadAllText(SnapshotPath)
            .Replace("\r\n", "\n")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToList();

        routes.Should().BeEquivalentTo(expected, options => options.WithStrictOrdering(),
            "Mọi bước tái cấu trúc phải bảo toàn 100% URL routes, HTTP verbs, [Authorize] policies và [EnableRateLimiting] (STR-09, DEC-10).");
    }

    private static string NormalizePattern(string raw)
    {
        var trimmed = raw.Trim();
        if (!trimmed.StartsWith('/'))
            trimmed = "/" + trimmed;
        return trimmed;
    }
}
