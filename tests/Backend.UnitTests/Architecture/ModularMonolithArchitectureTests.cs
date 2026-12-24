using System.Reflection;
using RepairShop.Application.Common.Events;
using RepairShop.Domain.Common;
using RepairShop.Infrastructure.Persistence;

namespace RepairShop.UnitTests.Architecture;

/// <summary>
/// Bộ kiểm thử kiến trúc thuần System.Reflection + Metadata (DEC-14, không thêm gói NuGet mới).
/// Kiểm soát ranh giới tầng và bảng 18-Module DAG Allowlist theo từng bước di chuyển tăng dần.
/// </summary>
public sealed class ModularMonolithArchitectureTests
{
    private static readonly Assembly SharedAssembly = typeof(RepairShop.Shared.Authorization.Roles).Assembly;
    private static readonly Assembly DomainAssembly = typeof(BaseEntity).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(IIntegrationEvent).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(AppDbContext).Assembly;
    private static readonly Assembly ApiAssembly = LoadApiAssembly();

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

        var releaseDll = Path.Combine(repoRoot, "backend", "Backend.API", "bin", "Release", "net10.0", "Backend.API.dll");
        if (File.Exists(releaseDll))
            return Assembly.LoadFrom(releaseDll);

        return Assembly.Load("Backend.API");
    }

    /// <summary>
    /// Danh sách các module đã chuyển sang cấu trúc Modular Monolith chuẩn.
    /// Mở rộng danh sách này sau mỗi bước MIG-0x.
    /// </summary>
    private static readonly HashSet<string> MigratedModules = new(StringComparer.Ordinal)
    {
        "Content",
        "Catalog",
        "Diagnostics",
        "Identity",
        "Notifications",
        "Inventory",
        "Customers",
        "Devices",
        "SLA",
        "Inspections",
        "Billing",
        "Reviews",
        "Quotes",
        "Appointments",
        "Warranty",
        "Tickets",
        "Reports",
        "AIAdvisory"
    };

    /// <summary>
    /// Các lớp/file được miễn trừ tạm thời (ghi rõ lý do & bước gỡ bỏ).
    /// </summary>
    private static readonly HashSet<string> TemporaryExemptions = new(StringComparer.Ordinal);

    /// <summary>
    /// Whitelist duy nhất 3 bộ truy vấn đa bảng được phép inject IReadOnlyDbContext (DEC-13).
    /// </summary>
    private static readonly HashSet<string> ReadOnlyDbContextWhitelist = new(StringComparer.Ordinal)
    {
        "RepairShop.Infrastructure.Modules.Reports.Persistence.ReportsQueryService",
        "RepairShop.Infrastructure.Modules.SLA.Persistence.SlaQueryService",
        "RepairShop.Infrastructure.Modules.Reviews.Persistence.ReviewQueryService"
    };

    /// <summary>
    /// Bảng DAG Allowlist chuẩn cho cả 18 Business Modules (MODULE_DEPENDENCY_RULES.md Mục 3).
    /// Module nguồn chỉ được tham chiếu *.Contracts của các module nằm trong tập cho phép.
    /// </summary>
    private static readonly Dictionary<string, HashSet<string>> AllowedContractsByModule = new(StringComparer.Ordinal)
    {
        ["Identity"] = [],
        ["Content"] = [],
        ["Catalog"] = [],
        ["Diagnostics"] = [],
        ["Inventory"] = ["Identity"],
        ["Notifications"] = ["Identity"],
        ["Customers"] = ["Identity"],
        ["Devices"] = ["Customers"],
        ["Tickets"] = ["Identity", "Catalog", "Diagnostics", "Inventory", "Customers", "Devices"],
        ["Inspections"] = ["Tickets"],
        ["Quotes"] = ["Catalog", "Inventory", "Customers", "Tickets"],
        ["Billing"] = ["Tickets", "Quotes"],
        ["Appointments"] = ["Customers", "Tickets"],
        ["Warranty"] = ["Customers", "Tickets", "Appointments"],
        ["Reviews"] = ["Catalog", "Customers", "Tickets", "Quotes"],
        ["SLA"] = ["Identity", "Customers", "Devices", "Tickets"],
        ["Reports"] = ["Identity", "Catalog", "Customers", "Inventory", "Tickets", "Quotes", "Billing"],
        ["AIAdvisory"] = ["Catalog", "Inventory", "Customers", "Tickets", "Appointments", "Warranty"]
    };

    [Fact]
    public void Domain_ShouldNotReferenceOtherLayersOrExternalFrameworks()
    {
        var forbiddenPrefixes = new[]
        {
            "Backend.Application",
            "Backend.Infrastructure",
            "Backend.API",
            "Backend.Shared",
            "Microsoft.EntityFrameworkCore",
            "Microsoft.AspNetCore",
            "MediatR",
            "FluentValidation",
            "Npgsql",
            "Cloudinary"
        };

        var referenced = DomainAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToList();

        var violations = referenced
            .Where(name => forbiddenPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        Assert.True(violations.Count == 0,
            $"Backend.Domain không được tham chiếu các assembly sau: {string.Join(", ", violations)}");
    }

    [Fact]
    public void Shared_ShouldNotReferenceAnyBusinessModuleLayer()
    {
        var referenced = SharedAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .Where(n => n.StartsWith("Backend.", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.True(referenced.Count == 0,
            $"Backend.Shared không được tham chiếu các Backend.* assemblies: {string.Join(", ", referenced)}");
    }

    [Fact]
    public void Controllers_ShouldNotReferenceInfrastructure()
    {
        var controllers = ApiAssembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && t.Name.EndsWith("Controller", StringComparison.Ordinal) &&
                        t.Namespace is not null && t.Namespace.StartsWith("RepairShop.API.Controllers", StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(controllers);

        var violations = new List<string>();
        foreach (var controller in controllers)
        {
            foreach (var dep in CollectReferencedTypes(controller))
            {
                var ns = dep.Namespace ?? string.Empty;
                if (ns.StartsWith("RepairShop.Infrastructure", StringComparison.Ordinal))
                {
                    violations.Add($"{controller.FullName} -> {dep.FullName}");
                }
            }
        }

        Assert.True(violations.Count == 0,
            $"Controllers không được tham chiếu RepairShop.Infrastructure.*:\n{string.Join("\n", violations.Distinct())}");
    }

    [Fact]
    public void IReadOnlyDbContext_ShouldHaveNoWriteMethods_AndOnlyWhitelistedCallers()
    {
        var readOnlyType = InfrastructureAssembly.GetType("RepairShop.Infrastructure.Persistence.IReadOnlyDbContext");
        Assert.NotNull(readOnlyType);

        var forbiddenMethodPrefixes = new[] { "Save", "Add", "Update", "Remove", "Execute", "Delete" };
        var badMethods = readOnlyType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(m => forbiddenMethodPrefixes.Any(p => m.Name.StartsWith(p, StringComparison.Ordinal)))
            .Select(m => m.Name)
            .ToList();

        Assert.True(badMethods.Count == 0,
            $"IReadOnlyDbContext không được chứa phương thức ghi: {string.Join(", ", badMethods)}");

        var callers = InfrastructureAssembly.GetTypes()
            .Where(t => !t.IsInterface && t.FullName != "RepairShop.Infrastructure.Persistence.ReadOnlyDbContext")
            .Where(t => CollectConstructorAndFieldTypes(t).Contains(readOnlyType))
            .Select(t => t.FullName ?? t.Name)
            .ToList();

        var unauthorizedCallers = callers
            .Where(c => !ReadOnlyDbContextWhitelist.Contains(c))
            .ToList();

        Assert.True(unauthorizedCallers.Count == 0,
            $"Các class không nằm trong whitelist IReadOnlyDbContext:\n{string.Join("\n", unauthorizedCallers)}");
    }

    [Fact]
    public void MigratedModules_ShouldObeyLayerAndDagAllowlistRules()
    {
        if (MigratedModules.Count == 0)
            return;

        var violations = new List<string>();
        var allTypes = DomainAssembly.GetTypes()
            .Concat(ApplicationAssembly.GetTypes())
            .Concat(InfrastructureAssembly.GetTypes())
            .Where(t => !t.Name.StartsWith("<", StringComparison.Ordinal));

        foreach (var type in allTypes)
        {
            var fullName = type.FullName ?? string.Empty;
            if (TemporaryExemptions.Contains(fullName))
                continue;

            var sourceModule = ExtractModuleName(type.Namespace, out var sourceLayer);
            if (sourceModule is null || !MigratedModules.Contains(sourceModule))
                continue;

            var allowedTargets = AllowedContractsByModule.GetValueOrDefault(sourceModule, []);

            foreach (var dep in CollectReferencedTypes(type))
            {
                var targetModule = ExtractModuleName(dep.Namespace, out var targetLayer);
                if (targetModule is null || targetModule == sourceModule)
                    continue;

                if (sourceLayer == "Domain")
                {
                    violations.Add($"[Domain Isolation] {fullName} -> {dep.FullName}");
                    continue;
                }

                // Application & Infrastructure chỉ được phép tham chiếu *.Contracts của module nằm trong DAG Allowlist
                var isContractNamespace = dep.Namespace is not null &&
                    (dep.Namespace.Contains($".Modules.{targetModule}.Contracts", StringComparison.Ordinal));

                if (targetLayer == "Application" && isContractNamespace && allowedTargets.Contains(targetModule))
                    continue;

                // DEC-11 (MIG-10): Notifications được phép lắng nghe IIntegrationEvent tại *.Contracts.Events
                // của các module nghiệp vụ (Tickets, Quotes, Appointments, SLA) mà không cần gọi service contract.
                if (sourceModule == "Notifications" &&
                    sourceLayer == "Application" &&
                    targetLayer == "Application" &&
                    targetModule is "Tickets" or "Quotes" or "Appointments" or "SLA" &&
                    dep.Namespace is not null &&
                    dep.Namespace.Contains($".Modules.{targetModule}.Contracts.Events", StringComparison.Ordinal) &&
                    typeof(IIntegrationEvent).IsAssignableFrom(dep))
                    continue;

                // DEC-13: 3 bộ truy vấn đa bảng chỉ đọc trong ReadOnlyDbContextWhitelist được phép
                // JOIN trực tiếp Domain entities của các module nằm trong DAG Allowlist của nó.
                var ownerTypeName = type.DeclaringType?.FullName ?? fullName;
                if (ReadOnlyDbContextWhitelist.Contains(ownerTypeName) &&
                    targetLayer == "Domain" &&
                    allowedTargets.Contains(targetModule))
                    continue;

                violations.Add($"[DAG/Boundary] {fullName} ({sourceLayer}) -> {dep.FullName} ({targetLayer})");
            }
        }

        Assert.True(violations.Count == 0,
            $"Vi phạm quy tắc phụ thuộc module:\n{string.Join("\n", violations.Distinct().Take(50))}");
    }

    [Fact]
    public void MigratedModules_HandlersValidatorsRepositories_ShouldBeInternalSealed()
    {
        if (MigratedModules.Count == 0)
            return;

        var violations = new List<string>();
        var types = ApplicationAssembly.GetTypes()
            .Concat(InfrastructureAssembly.GetTypes())
            .Where(t => t.IsClass && !t.IsAbstract && !t.Name.StartsWith("<", StringComparison.Ordinal));

        foreach (var type in types)
        {
            var module = ExtractModuleName(type.Namespace, out var layer);
            if (module is null || !MigratedModules.Contains(module))
                continue;

            if (TemporaryExemptions.Contains(type.FullName ?? string.Empty))
                continue;

            var isHandler = type.Name.EndsWith("Handler", StringComparison.Ordinal);
            var isValidator = type.Name.EndsWith("Validator", StringComparison.Ordinal);
            var isRepository = layer == "Infrastructure" && type.Name.EndsWith("Repository", StringComparison.Ordinal);

            if (!isHandler && !isValidator && !isRepository)
                continue;

            if (type.IsPublic || !type.IsSealed)
            {
                violations.Add($"{type.FullName} (IsPublic={type.IsPublic}, IsSealed={type.IsSealed})");
            }
        }

        Assert.True(violations.Count == 0,
            $"Handlers/Validators/Repositories trong module đã chuyển phải là 'internal sealed':\n{string.Join("\n", violations)}");
    }

    [Fact]
    public void MigratedModules_Contracts_ShouldNotExposeEntitiesOrIQueryable()
    {
        if (MigratedModules.Count == 0)
            return;

        var violations = new List<string>();
        var contractTypes = ApplicationAssembly.GetTypes()
            .Where(t => !t.Name.StartsWith("<", StringComparison.Ordinal))
            .Where(t =>
            {
                var module = ExtractModuleName(t.Namespace, out var layer);
                return module is not null &&
                       MigratedModules.Contains(module) &&
                       layer == "Application" &&
                       t.Namespace!.Contains($".Modules.{module}.Contracts", StringComparison.Ordinal);
            });

        foreach (var type in contractTypes)
        {
            foreach (var dep in CollectSignatureTypes(type))
            {
                if (typeof(BaseEntity).IsAssignableFrom(dep) ||
                    (dep.Namespace is not null && dep.Namespace.StartsWith("RepairShop.Domain.Modules.", StringComparison.Ordinal)))
                {
                    violations.Add($"[Entity Leak] {type.FullName} exposes {dep.FullName}");
                }

                if (dep.FullName is not null &&
                    (dep.FullName.StartsWith("System.Linq.IQueryable", StringComparison.Ordinal) ||
                     dep.FullName.StartsWith("Microsoft.EntityFrameworkCore.DbSet", StringComparison.Ordinal)))
                {
                    violations.Add($"[IQueryable/DbSet Leak] {type.FullName} exposes {dep.FullName}");
                }
            }
        }

        Assert.True(violations.Count == 0,
            $"Contracts không được làm lộ Domain Entity/IQueryable/DbSet:\n{string.Join("\n", violations.Distinct())}");
    }

    [Fact]
    public void MigratedModules_Infrastructure_ShouldNotInjectAppDbContextDirectly()
    {
        if (MigratedModules.Count == 0)
            return;

        var appDbContextType = typeof(AppDbContext);
        var violations = new List<string>();

        foreach (var type in InfrastructureAssembly.GetTypes().Where(t => !t.IsInterface && !t.Name.StartsWith("<", StringComparison.Ordinal)))
        {
            var module = ExtractModuleName(type.Namespace, out _);
            if (module is null || !MigratedModules.Contains(module))
                continue;

            if (TemporaryExemptions.Contains(type.FullName ?? string.Empty))
                continue;

            if (CollectConstructorAndFieldTypes(type).Contains(appDbContextType))
            {
                violations.Add($"{type.FullName} injects AppDbContext directly (use I{module}DbContext instead)");
            }
        }

        Assert.True(violations.Count == 0,
            $"Module Infrastructure không được inject trực tiếp AppDbContext:\n{string.Join("\n", violations)}");
    }

    [Fact]
    public void CommonNamespaces_ShouldNotReferenceMigratedModules()
    {
        if (MigratedModules.Count == 0)
            return;

        var violations = new List<string>();
        var commonTypes = DomainAssembly.GetTypes()
            .Concat(ApplicationAssembly.GetTypes())
            .Concat(InfrastructureAssembly.GetTypes())
            .Where(t => t.Namespace is not null &&
                        (t.Namespace.StartsWith("RepairShop.Domain.Common", StringComparison.Ordinal) ||
                         t.Namespace.StartsWith("RepairShop.Application.Common", StringComparison.Ordinal) ||
                         t.Namespace.StartsWith("RepairShop.Infrastructure.Common", StringComparison.Ordinal)))
            .Where(t => !t.Name.StartsWith("<", StringComparison.Ordinal));

        foreach (var type in commonTypes)
        {
            foreach (var dep in CollectReferencedTypes(type))
            {
                var targetModule = ExtractModuleName(dep.Namespace, out _);
                if (targetModule is not null && MigratedModules.Contains(targetModule))
                {
                    violations.Add($"{type.FullName} -> {dep.FullName}");
                }
            }
        }

        Assert.True(violations.Count == 0,
            $"Common namespaces không được tham chiếu các module đã chuyển đổi:\n{string.Join("\n", violations.Distinct())}");
    }

    [Fact]
    public void AppDbContext_ShouldNotContainSlaLifecycleHook()
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var forbiddenMethods = typeof(AppDbContext).GetMethods(flags)
            .Select(m => m.Name)
            .Where(name => name.Contains("SlaLifecycle", StringComparison.OrdinalIgnoreCase) ||
                           name.Contains("SynchronizeTicketSla", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.True(forbiddenMethods.Count == 0,
            $"AppDbContext không được chứa SLA lifecycle hook (đã tách sang SLA module ở MIG-06): {string.Join(", ", forbiddenMethods)}");
    }

    [Fact]
    public void AllBusinessModules_ShouldBeRegisteredInMigratedModules_WithZeroExemptions()
    {
        Assert.Equal(18, MigratedModules.Count);
        Assert.Empty(TemporaryExemptions);

        var discoveredModules = DomainAssembly.GetTypes()
            .Concat(ApplicationAssembly.GetTypes())
            .Concat(InfrastructureAssembly.GetTypes())
            .Where(t => !t.Name.StartsWith("<", StringComparison.Ordinal))
            .Select(t => ExtractModuleName(t.Namespace, out _))
            .Where(m => m is not null)
            .Select(m => m!)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(m => m, StringComparer.Ordinal)
            .ToList();

        var unmigrated = discoveredModules.Where(m => !MigratedModules.Contains(m)).ToList();
        Assert.True(unmigrated.Count == 0,
            $"Phát hiện module chưa được khóa trong MigratedModules: {string.Join(", ", unmigrated)}");

        var missing = MigratedModules.Where(m => !discoveredModules.Contains(m)).ToList();
        Assert.True(missing.Count == 0,
            $"Module trong MigratedModules không tồn tại trong code: {string.Join(", ", missing)}");
    }

    [Fact]
    public void ReadOnlyDbContextWhitelist_ShouldContainExactThreeQueryServices()
    {
        var expected = new[]
        {
            "RepairShop.Infrastructure.Modules.Reports.Persistence.ReportsQueryService",
            "RepairShop.Infrastructure.Modules.Reviews.Persistence.ReviewQueryService",
            "RepairShop.Infrastructure.Modules.SLA.Persistence.SlaQueryService"
        };

        Assert.Equal(3, ReadOnlyDbContextWhitelist.Count);
        Assert.Equal(expected, ReadOnlyDbContextWhitelist.OrderBy(x => x, StringComparer.Ordinal));
    }

    [Fact]
    public void AppDbContext_ShouldBeInternalSealed()
    {
        var dbContextType = typeof(AppDbContext);
        Assert.False(dbContextType.IsPublic, "AppDbContext phải là internal để ngăn rò rỉ ra ngoài Backend.Infrastructure.");
        Assert.True(dbContextType.IsSealed, "AppDbContext phải là sealed.");
    }

    private static string? ExtractModuleName(string? ns, out string layer)
    {
        layer = string.Empty;
        if (string.IsNullOrEmpty(ns))
            return null;

        foreach (var candidate in new[] { "Domain", "Application", "Infrastructure" })
        {
            var marker = $"RepairShop.{candidate}.Modules.";
            if (ns.StartsWith(marker, StringComparison.Ordinal))
            {
                layer = candidate;
                var rest = ns[marker.Length..];
                var dot = rest.IndexOf('.');
                return dot < 0 ? rest : rest[..dot];
            }
        }

        return null;
    }

    private static IEnumerable<Type> CollectConstructorAndFieldTypes(Type type)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var seen = new HashSet<Type>();

        foreach (var ctor in type.GetConstructors(flags))
        {
            foreach (var param in ctor.GetParameters())
                ExpandType(param.ParameterType, seen);
        }

        foreach (var field in type.GetFields(flags))
            ExpandType(field.FieldType, seen);

        return seen;
    }

    private static IEnumerable<Type> CollectSignatureTypes(Type type)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var seen = new HashSet<Type>();

        foreach (var prop in type.GetProperties(flags))
            ExpandType(prop.PropertyType, seen);

        foreach (var ctor in type.GetConstructors(flags))
        {
            foreach (var param in ctor.GetParameters())
                ExpandType(param.ParameterType, seen);
        }

        foreach (var method in type.GetMethods(flags))
        {
            ExpandType(method.ReturnType, seen);
            foreach (var param in method.GetParameters())
                ExpandType(param.ParameterType, seen);
        }

        return seen;
    }

    private static IEnumerable<Type> CollectReferencedTypes(Type type)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var seen = new HashSet<Type>();

        if (type.BaseType is not null)
            ExpandType(type.BaseType, seen);

        foreach (var iface in type.GetInterfaces())
            ExpandType(iface, seen);

        foreach (var field in type.GetFields(flags))
            ExpandType(field.FieldType, seen);

        foreach (var prop in type.GetProperties(flags))
            ExpandType(prop.PropertyType, seen);

        foreach (var ctor in type.GetConstructors(flags))
        {
            foreach (var param in ctor.GetParameters())
                ExpandType(param.ParameterType, seen);
            ReadIlReferencedTypes(ctor, seen);
        }

        foreach (var method in type.GetMethods(flags))
        {
            ExpandType(method.ReturnType, seen);
            foreach (var param in method.GetParameters())
                ExpandType(param.ParameterType, seen);
            ReadIlReferencedTypes(method, seen);
        }

        return seen;
    }

    private static void ReadIlReferencedTypes(MethodBase method, HashSet<Type> seen)
    {
        MethodBody? body;
        try
        {
            body = method.GetMethodBody();
        }
        catch
        {
            return;
        }

        if (body is null)
            return;

        foreach (var local in body.LocalVariables)
            ExpandType(local.LocalType, seen);

        var il = body.GetILAsByteArray();
        if (il is null || il.Length == 0)
            return;

        var module = method.Module;
        var typeGenericArgs = method.DeclaringType?.IsGenericType == true ? method.DeclaringType.GetGenericArguments() : [];
        var methodGenericArgs = method.IsGenericMethod ? method.GetGenericArguments() : [];

        for (var i = 0; i < il.Length; i++)
        {
            var op = il[i];
            // Single-byte opcodes that take a 4-byte metadata token: call(0x28), callvirt(0x6F), newobj(0x73), castclass(0x74), isinst(0x75), ldtoken(0xD0), ldfld(0x7B), stfld(0x7D), ldsfld(0x7E), stsfld(0x80)
            if (op is 0x28 or 0x6F or 0x73 or 0x74 or 0x75 or 0xD0 or 0x7B or 0x7D or 0x7E or 0x80 && i + 4 < il.Length)
            {
                var token = BitConverter.ToInt32(il, i + 1);
                try
                {
                    if (op is 0x74 or 0x75)
                    {
                        ExpandType(module.ResolveType(token, typeGenericArgs, methodGenericArgs), seen);
                    }
                    else if (op is 0x7B or 0x7D or 0x7E or 0x80)
                    {
                        var field = module.ResolveField(token, typeGenericArgs, methodGenericArgs);
                        if (field?.DeclaringType is not null) ExpandType(field.DeclaringType, seen);
                        if (field is not null) ExpandType(field.FieldType, seen);
                    }
                    else if (op is 0x28 or 0x6F or 0x73)
                    {
                        var member = module.ResolveMethod(token, typeGenericArgs, methodGenericArgs);
                        if (member?.DeclaringType is not null) ExpandType(member.DeclaringType, seen);
                    }
                }
                catch
                {
                    // Ignore unresolvable inline tokens caused by matching opcode byte inside literal operands.
                }
            }
        }
    }

    private static void ExpandType(Type? type, HashSet<Type> seen)
    {
        if (type is null || type.IsGenericParameter)
            return;

        if (type.IsByRef || type.IsArray || type.IsPointer)
        {
            ExpandType(type.GetElementType(), seen);
            return;
        }

        if (!seen.Add(type))
            return;

        if (type.IsGenericType)
        {
            foreach (var arg in type.GetGenericArguments())
                ExpandType(arg, seen);
        }
    }
}
