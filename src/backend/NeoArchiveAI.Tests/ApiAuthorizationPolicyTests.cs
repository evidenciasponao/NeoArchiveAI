using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using NeoArchiveAI.Api.Controllers;

namespace NeoArchiveAI.Tests;

public sealed class ApiAuthorizationPolicyTests
{
    [Fact]
    public async Task Users_api_policy_rejects_user_and_allows_admin()
    {
        var authorization = CreateAuthorizationService();
        var usersAttribute = Assert.Single(
            typeof(UsersController).GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
                .Cast<AuthorizeAttribute>());

        Assert.Equal("AdminOnly", usersAttribute.Policy);
        var policyName = usersAttribute.Policy!;
        Assert.False((await authorization.AuthorizeAsync(
            Principal("USER"), null, policyName)).Succeeded);
        Assert.True((await authorization.AuthorizeAsync(
            Principal("ADMIN"), null, policyName)).Succeeded);
    }

    [Fact]
    public async Task Categories_remain_global_for_user_and_admin()
    {
        var authorization = CreateAuthorizationService();
        var categoriesAttribute = Assert.Single(
            typeof(CategoriesController).GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
                .Cast<AuthorizeAttribute>());
        var defaultPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build();

        Assert.Null(categoriesAttribute.Policy);
        Assert.Null(categoriesAttribute.Roles);
        Assert.True((await authorization.AuthorizeAsync(
            Principal("USER"), null, defaultPolicy)).Succeeded);
        Assert.True((await authorization.AuthorizeAsync(
            Principal("ADMIN"), null, defaultPolicy)).Succeeded);
    }

    private static IAuthorizationService CreateAuthorizationService()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization(options =>
            options.AddPolicy("AdminOnly", policy => policy
                .RequireAuthenticatedUser()
                .RequireRole("ADMIN")));
        return services.BuildServiceProvider().GetRequiredService<IAuthorizationService>();
    }

    private static ClaimsPrincipal Principal(string role) => new(
        new ClaimsIdentity(
            [new Claim(ClaimTypes.Role, role)],
            "Bearer",
            ClaimTypes.Name,
            ClaimTypes.Role));
}
