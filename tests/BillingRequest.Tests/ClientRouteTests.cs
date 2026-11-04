extern alias ClientApp;

using Microsoft.AspNetCore.Components;
using System.Text.RegularExpressions;
using InvoiceEditor = ClientApp::BillingRequest.Client.Components.Pages.InvoiceEditor;

namespace BillingRequest.Tests;

public sealed class ClientRouteTests
{
    [Fact]
    public void RoutableComponentsDoNotDeclareAmbiguousTemplates()
    {
        var routes = typeof(InvoiceEditor).Assembly.GetTypes()
            .SelectMany(type => type.GetCustomAttributes(typeof(RouteAttribute), inherit: false)
                .Cast<RouteAttribute>()
                .Select(route => new { Component = type.FullName, route.Template }))
            .ToArray();

        var duplicates = routes
            .GroupBy(route => Regex.Replace(route.Template, "\\{[^}:]+(?<constraint>:[^}]+)?\\}", "{parameter${constraint}}"), StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => $"{group.Key}: {string.Join(", ", group.Select(route => route.Component))}")
            .ToArray();

        Assert.True(duplicates.Length == 0, $"Ambiguous client routes: {string.Join("; ", duplicates)}");
    }
}
