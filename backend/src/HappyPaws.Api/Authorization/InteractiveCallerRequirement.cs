using HappyPaws.Application.Common.Abstractions;
using Microsoft.AspNetCore.Authorization;

namespace HappyPaws.Api.Authorization;

/// <summary>
/// The caller is a person, not a waiting-room screen. Part of the default and fallback policies, so
/// it guards every route that has no <see cref="RequireScopeAttribute"/>: <c>/me/*</c>, sessions and
/// logout, and the routes both staff and customers use, whose rules are decided per record.
/// </summary>
public sealed class InteractiveCallerRequirement : IAuthorizationRequirement;

public sealed class InteractiveCallerAuthorizationHandler(ICurrentUser currentUser)
    : AuthorizationHandler<InteractiveCallerRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        InteractiveCallerRequirement requirement)
    {
        // A waiting-room screen is not a person. Its token is refused by authentication on every
        // route that does not accept it; this is the second lock on the same door, for the two
        // routes that do (docs/contract-extensions.md § 30).
        var display = currentUser.DisplayId is not null;
        var displayRoute = context.Resource is HttpContext http && DisplayTokenAuthenticationHandler.RouteAccepts(http);

        if (!display || displayRoute)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
