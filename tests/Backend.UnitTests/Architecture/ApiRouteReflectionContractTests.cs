using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.RateLimiting;

namespace RepairShop.UnitTests.Architecture;

/// <summary>
/// Kiểm tra nhanh (0 Docker, &lt;50ms) toàn bộ route template, HTTP verb, [Authorize] policy,
/// [AllowAnonymous] và [EnableRateLimiting] của mọi Controller trong Backend.API (STR-09, DEC-10).
/// </summary>
public sealed class ApiRouteReflectionContractTests
{
    private static string SnapshotPath =>
        Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "Architecture", "api-routes-reflection.baseline.txt"));

    [Fact]
    public void AllControllerRoutes_ShouldMatchApprovedBaseline()
    {
        var apiAssembly = LoadApiAssembly();
        var controllers = apiAssembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract &&
                        typeof(ControllerBase).IsAssignableFrom(t) &&
                        t.Namespace is not null &&
                        t.Namespace.StartsWith("RepairShop.API.Controllers", StringComparison.Ordinal))
            .ToList();

        var entries = new List<string>();
        foreach (var controller in controllers)
        {
            var classRoute = controller.GetCustomAttribute<RouteAttribute>()?.Template?.Trim('/') ?? string.Empty;
            var classAuth = FormatAuth(controller.GetCustomAttributes<AuthorizeAttribute>(), controller.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
            var classRl = controller.GetCustomAttribute<EnableRateLimitingAttribute>()?.PolicyName;

            var actions = controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => !m.IsSpecialName);

            foreach (var action in actions)
            {
                var httpAttrs = action.GetCustomAttributes<HttpMethodAttribute>().ToList();
                if (httpAttrs.Count == 0)
                    continue;

                var actionAuthAttrs = action.GetCustomAttributes<AuthorizeAttribute>().ToList();
                var allowAnon = action.GetCustomAttribute<AllowAnonymousAttribute>() is not null;
                var auth = allowAnon
                    ? "AllowAnonymous"
                    : actionAuthAttrs.Count > 0
                        ? FormatAuth(actionAuthAttrs, false)
                        : classAuth;

                var rl = action.GetCustomAttribute<EnableRateLimitingAttribute>()?.PolicyName ?? classRl;
                var rlPart = rl is null ? string.Empty : $" | RL:{rl}";

                foreach (var attr in httpAttrs)
                {
                    var template = CombineRoute(classRoute, attr.Template);
                    foreach (var verb in attr.HttpMethods)
                    {
                        entries.Add($"{verb.ToUpperInvariant()} {template} | Auth:{auth}{rlPart}");
                    }
                }
            }
        }

        var actual = entries
            .Distinct(StringComparer.Ordinal)
            .OrderBy(e => e, StringComparer.Ordinal)
            .ToList();

        Assert.NotEmpty(actual);

        if (!File.Exists(SnapshotPath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SnapshotPath)!);
            File.WriteAllText(SnapshotPath, string.Join(Environment.NewLine, actual) + Environment.NewLine);
            return;
        }

        var expected = File.ReadAllText(SnapshotPath)
            .Replace("\r\n", "\n")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .OrderBy(e => e, StringComparer.Ordinal)
            .ToList();

        var missing = expected.Except(actual, StringComparer.Ordinal).ToList();
        var added = actual.Except(expected, StringComparer.Ordinal).ToList();

        Assert.True(missing.Count == 0 && added.Count == 0,
            $"Route contract mismatch!\nMissing:\n{string.Join("\n", missing)}\nAdded:\n{string.Join("\n", added)}");
    }

    private static string CombineRoute(string classRoute, string? actionTemplate)
    {
        if (string.IsNullOrWhiteSpace(actionTemplate))
            return "/" + classRoute;

        var trimmed = actionTemplate.Trim();
        if (trimmed.StartsWith("~/", StringComparison.Ordinal))
            return "/" + trimmed[2..].TrimStart('/');
        if (trimmed.StartsWith('/'))
            return trimmed;

        return string.IsNullOrEmpty(classRoute)
            ? "/" + trimmed
            : $"/{classRoute}/{trimmed.TrimStart('/')}";
    }

    private static string FormatAuth(IEnumerable<AuthorizeAttribute> attrs, bool allowAnon)
    {
        if (allowAnon)
            return "AllowAnonymous";

        var list = attrs
            .Select(a => a.Policy ?? (string.IsNullOrEmpty(a.Roles) ? "Authenticated" : $"Roles:{a.Roles}"))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToList();

        return list.Count == 0 ? "None" : string.Join(",", list);
    }

    private static Assembly LoadApiAssembly()
    {
        var loaded = AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(a => string.Equals(a.GetName().Name, "Backend.API", StringComparison.OrdinalIgnoreCase));
        if (loaded is not null)
            return loaded;

        var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        var debugDll = Path.Combine(repoRoot, "backend", "Backend.API", "bin", "Debug", "net10.0", "Backend.API.dll");
        if (File.Exists(debugDll))
            return Assembly.LoadFrom(debugDll);

        return Assembly.Load("Backend.API");
    }
}
