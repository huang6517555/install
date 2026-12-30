using Packager.Core.Models;

namespace Packager.UI.ViewModels;

public sealed record OutputKindOption(OutputKind Kind, string DisplayName)
{
    public override string ToString() => DisplayName;
}
