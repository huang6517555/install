using System.Windows;
using Packager.Core.Parameters;
using WpfControls = System.Windows.Controls;

namespace Packager.UI.Controls;

public partial class DynamicParameterPanel : WpfControls.UserControl
{
    private readonly Dictionary<string, FrameworkElement> _controls = new(StringComparer.Ordinal);

    public DynamicParameterPanel()
    {
        InitializeComponent();
    }

    public void LoadFields(IReadOnlyList<ParameterMetadata> fields)
    {
        FieldsPanel.Children.Clear();
        _controls.Clear();
        string? group = null;
        foreach (var field in fields)
        {
            if (!string.Equals(group, field.ToolOrModule, StringComparison.Ordinal))
            {
                group = field.ToolOrModule;
                FieldsPanel.Children.Add(new WpfControls.TextBlock
                {
                    Text = group,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(0, 10, 0, 4)
                });
            }

            FieldsPanel.Children.Add(new WpfControls.TextBlock
            {
                Text = $"{field.ParameterName} · {field.Description}",
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 2)
            });
            var control = CreateControl(field);
            _controls[field.ParameterName] = control;
            FieldsPanel.Children.Add(control);
        }
    }

    public IReadOnlyDictionary<string, object?> ReadValues()
    {
        var values = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var pair in _controls)
        {
            values[pair.Key] = pair.Value switch
            {
                WpfControls.TextBox textBox => textBox.Text,
                WpfControls.PasswordBox passwordBox => passwordBox.Password,
                WpfControls.CheckBox checkBox => checkBox.IsChecked == true,
                WpfControls.ComboBox comboBox => comboBox.SelectedItem?.ToString(),
                _ => null
            };
        }
        return values;
    }

    private static FrameworkElement CreateControl(ParameterMetadata field)
    {
        FrameworkElement control = field.ControlType switch
        {
            "textarea" => new WpfControls.TextBox { Text = field.NormalizedDefaultText, AcceptsReturn = true, Height = 64, TextWrapping = TextWrapping.Wrap },
            "checkbox" => new WpfControls.CheckBox { IsChecked = bool.TryParse(field.NormalizedDefaultText, out var value) && value, Content = "启用" },
            "select" => CreateSelect(field),
            "password" => new WpfControls.PasswordBox(),
            "readonlyPath" => new WpfControls.TextBox { Text = field.NormalizedDefaultText, IsReadOnly = true },
            _ => new WpfControls.TextBox { Text = field.NormalizedDefaultText }
        };
        control.Margin = new Thickness(0, 0, 0, 4);
        return control;
    }

    private static WpfControls.ComboBox CreateSelect(ParameterMetadata field)
    {
        var combo = new WpfControls.ComboBox();
        var enumText = field.ValidationRule[(field.ValidationRule.IndexOf("枚举:", StringComparison.Ordinal) + 3)..].Trim();
        foreach (var item in enumText.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            combo.Items.Add(item);
        var index = combo.Items.Cast<string>().ToList().FindIndex(item => item.StartsWith(field.NormalizedDefaultText, StringComparison.Ordinal));
        combo.SelectedIndex = index >= 0 ? index : 0;
        return combo;
    }
}
