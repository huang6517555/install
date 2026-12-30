using Packager.Core.Models;

namespace Packager.UI.ViewModels;

public sealed record LanguageOption(LanguageId Id, string DisplayName)
{
    public override string ToString() => DisplayName;
}
