using Packager.Core.Parameters;

namespace Packager.UI.ViewModels;

public sealed class ParameterFieldViewModel
{
    public ParameterFieldViewModel(ParameterMetadata metadata)
    {
        Metadata = metadata;
        Value = metadata.NormalizedDefaultText;
    }

    public ParameterMetadata Metadata { get; }
    public string Value { get; set; }
}
