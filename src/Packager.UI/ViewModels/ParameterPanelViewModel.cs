using System.Collections.ObjectModel;
using Packager.Core.Models;
using Packager.Core.Parameters;

namespace Packager.UI.ViewModels;

public sealed class ParameterPanelViewModel
{
    public ObservableCollection<ParameterFieldViewModel> Fields { get; } = new();

    public void Load(ParameterDocument document, LanguageId language, OutputKind outputKind)
    {
        Fields.Clear();
        foreach (var metadata in ParameterFilter.Filter(document, language, outputKind))
            Fields.Add(new ParameterFieldViewModel(metadata));
    }
}
