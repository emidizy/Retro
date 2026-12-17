using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Retro.Application.Common;
using Retro.Domain.Common;

namespace Retro.UnitTests.Architecture;

public class ModuleBoundaryTests
{
    private static readonly string[] Modules =
    [
        "ActionItems",
        "Engagement",
        "Feedback",
        "Identity",
        "Retrospectives",
        "Summaries",
        "Teams",
        "Workspaces"
    ];

    [Test]
    public void Services_DoNotDependOnOtherModuleServices()
    {
        // Arrange
        var assembly = typeof(ServiceRegistry).Assembly;
        var violations = new List<string>();
        var serviceTypes = assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && IsModuleNamespace(t.Namespace, "Services"));

        // Act
        foreach (var type in serviceTypes)
        {
            var module = GetModule(type.Namespace);
            var dependencies = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance)
                .SelectMany(c => c.GetParameters())
                .Select(p => p.ParameterType)
                .Concat(type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Select(f => f.FieldType))
                .Distinct();

            foreach (var dependency in dependencies)
            {
                if (IsModuleNamespace(dependency.Namespace, "Services") && GetModule(dependency.Namespace) != module)
                {
                    violations.Add($"{type.FullName} -> {dependency.FullName}");
                }
            }
        }

        // Assert
        Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
    }

    [Test]
    public void ModuleInterfaces_AreImplementedInsideTheirModule()
    {
        // Arrange
        var assembly = typeof(ServiceRegistry).Assembly;
        var violations = new List<string>();
        var interfaces = assembly.GetTypes()
            .Where(t => t.IsInterface && IsModuleNamespace(t.Namespace, "Interfaces"));
        var types = assembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract).ToList();

        // Act
        foreach (var @interface in interfaces)
        {
            var module = GetModule(@interface.Namespace);
            foreach (var implementation in types.Where(t => @interface.IsAssignableFrom(t)))
            {
                if (GetModule(implementation.Namespace) != module)
                {
                    violations.Add($"{@interface.FullName} -> {implementation.FullName}");
                }
            }
        }

        // Assert
        Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
    }

    [Test]
    public void AddApplication_RegistersAllModuleServiceInterfaces()
    {
        // Arrange
        var assembly = typeof(ServiceRegistry).Assembly;
        var services = new ServiceCollection();
        var types = assembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract).ToList();
        var expected = assembly.GetTypes()
            .Where(t => t.IsInterface && IsModuleNamespace(t.Namespace, "Interfaces"))
            .Where(@interface => types.Any(t => @interface.IsAssignableFrom(t) && GetModule(t.Namespace) == GetModule(@interface.Namespace)))
            .ToList();

        // Act
        services.AddApplication();
        var registered = services.Select(d => d.ServiceType).ToHashSet();
        var missing = expected.Where(@interface => !registered.Contains(@interface)).Select(i => i.FullName).ToList();

        // Assert
        Assert.That(expected, Is.Not.Empty);
        Assert.That(missing, Is.Empty, string.Join(Environment.NewLine, missing));
    }

    [Test]
    public void Domain_DoesNotReferenceHigherLayers()
    {
        // Arrange
        var references = typeof(BaseEntity).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToList();

        // Act
        var referencesHigherLayers = references.Any(name =>
            name is "Retro.Application" or "Retro.Infrastructure" or "Retro.WebApi");

        // Assert
        Assert.That(referencesHigherLayers, Is.False);
    }

    [Test]
    public void Application_DoesNotReferenceInfrastructureOrWebApi()
    {
        // Arrange
        var references = typeof(ServiceRegistry).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToList();

        // Act
        var referencesHigherLayers = references.Any(name =>
            name is "Retro.Infrastructure" or "Retro.WebApi");

        // Assert
        Assert.That(referencesHigherLayers, Is.False);
    }

    private static bool IsModuleNamespace(string? ns, string layer)
        => ns is not null &&
           ns.StartsWith("Retro.Application.", StringComparison.Ordinal) &&
           ns.EndsWith($".{layer}", StringComparison.Ordinal) &&
           Modules.Contains(GetModule(ns));

    private static string? GetModule(string? ns)
    {
        if (ns is null || !ns.StartsWith("Retro.Application.", StringComparison.Ordinal))
        {
            return null;
        }

        var parts = ns["Retro.Application.".Length..].Split('.');
        return parts.Length >= 2 && Modules.Contains(parts[0]) ? parts[0] : null;
    }
}
