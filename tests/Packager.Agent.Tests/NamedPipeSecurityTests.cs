using System.Security.AccessControl;
using System.Security.Principal;

namespace Packager.Agent.Tests;

public sealed class NamedPipeSecurityTests
{
    [Fact]
    public void PipeSecurity_AllowsOnlyCurrentUserSid()
    {
        var currentSid = WindowsIdentity.GetCurrent().User?.Value;
        Assert.False(string.IsNullOrWhiteSpace(currentSid));

        var security = NamedPipeSecurity.CreateCurrentUserSecurity();
        var rules = security.GetAccessRules(true, true, typeof(SecurityIdentifier))
            .Cast<AuthorizationRule>()
            .ToArray();

        Assert.NotEmpty(rules);
        Assert.All(rules, rule => Assert.Equal(currentSid, rule.IdentityReference.Value));
        Assert.DoesNotContain(rules, rule => rule.IdentityReference.Value is "S-1-1-0" or "WD");
    }
}
