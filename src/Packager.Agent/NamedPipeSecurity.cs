using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;

namespace Packager.Agent;

public static class NamedPipeSecurity
{
    public static PipeSecurity CreateCurrentUserSecurity()
    {
        var identity = WindowsIdentity.GetCurrent();
        var user = identity.User ?? throw new InvalidOperationException("无法读取当前用户 SID。");
        var security = new PipeSecurity();
        security.SetOwner(user);
        security.SetAccessRule(new PipeAccessRule(user, PipeAccessRights.FullControl, AccessControlType.Allow));
        return security;
    }
}
