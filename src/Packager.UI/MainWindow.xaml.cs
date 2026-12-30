using System.Text;
using System.IO;
using System.Windows;
using Packager.Core.Models;
using Packager.Core.Parameters;
using Packager.Core.Validation;
using Packager.Detector;
using Packager.UI.ViewModels;

namespace Packager.UI;

public partial class MainWindow : Window
{
    private readonly Packager.Detector.Detector _detector = new();
    private DetectionReport? _report;
    private readonly ParameterDocument _parameterDocument;

    public MainWindow()
    {
        InitializeComponent();
        _parameterDocument = LoadParameterDocument();
        LanguageComboBox.ItemsSource = Enum.GetValues<LanguageId>()
            .Select(language => new LanguageOption(language, ToDisplayName(language)))
            .ToArray();
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "选择要探测的项目文件夹",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false
        };
        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            ProjectPathTextBox.Text = dialog.SelectedPath;
            ClearDetection();
        }
    }

    private void Detect_Click(object sender, RoutedEventArgs e)
    {
        if (!Directory.Exists(ProjectPathTextBox.Text))
        {
            StatusTextBlock.Text = "请选择存在的项目文件夹。";
            return;
        }

        _report = _detector.Detect(ProjectPathTextBox.Text);
        _ = DetectionReportWriter.WriteAsync(_report, Path.Combine(ProjectPathTextBox.Text, "detection-report.json"));
        var options = _report.Candidates
            .Select(item => new LanguageOption(item.Language, ToDisplayName(item.Language)))
            .DistinctBy(item => item.Id)
            .ToArray();
        LanguageComboBox.ItemsSource = options;
        LanguageComboBox.SelectedItem = _report.Selected is null
            ? options.FirstOrDefault()
            : options.FirstOrDefault(item => item.Id == _report.Selected.Language);
        RefreshOutputKinds();
        RenderReport();
    }

    private void Language_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (LanguageComboBox.SelectedItem is LanguageOption option && _report is not null)
        {
            RefreshEntryCandidates(option.Id);
            RefreshOutputKinds();
            RenderReport();
        }
    }

    private void OutputKind_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        ParameterPanel.LoadFields(Array.Empty<ParameterMetadata>());
    }

    private void SelectParameters_Click(object sender, RoutedEventArgs e)
    {
        if (LanguageComboBox.SelectedItem is not LanguageOption language || OutputKindComboBox.SelectedItem is not OutputKindOption outputKind)
        {
            StatusTextBlock.Text = "请先确认语言并选择结果形态。";
            return;
        }

        var fields = ParameterFilter.Filter(_parameterDocument, language.Id, outputKind.Kind);
        ParameterPanel.LoadFields(fields);
        StatusTextBlock.Text = $"已加载 {fields.Count} 个参数；表单来源：parameters.json。";
    }

    private void RefreshEntryCandidates(LanguageId language)
    {
        var candidates = EntryCandidateResolver.GetCandidates(ProjectPathTextBox.Text, language);
        EntryComboBox.ItemsSource = candidates;
        EntryComboBox.SelectedIndex = candidates.Count == 1 ? 0 : -1;
    }

    private void RenderReport()
    {
        if (_report is null) return;

        var language = (LanguageComboBox.SelectedItem as LanguageOption)?.Id;
        var selected = language is null
            ? _report.Selected
            : _report.Candidates.FirstOrDefault(item => item.Language == language);
        if (selected is not null)
        {
            RefreshEntryCandidates(selected.Language);
            var builder = new StringBuilder();
            builder.AppendLine($"总体置信度：{_report.OverallScore:0.00}");
            builder.AppendLine($"当前语言：{ToDisplayName(selected.Language)}");
            builder.AppendLine($"建议端口：{selected.SuggestedPort?.ToString() ?? "无"}");
            builder.AppendLine("证据：");
            foreach (var evidence in selected.Evidence)
            {
                builder.AppendLine($"- {evidence.Signal}：{evidence.Weight:0.00}（{evidence.SourcePath}）");
            }
            DetectionReportTextBox.Text = builder.ToString();
        }

        StatusTextBlock.Text = _report.RequiresManualConfirmation
            ? $"需要人工确认：{_report.ConfirmationReason}"
            : "探测完成，可确认语言与入口。";
        CandidateListBox.ItemsSource = _report.Candidates.Select(item => new
        {
            DisplayText = $"{ToDisplayName(item.Language)} · {item.Score:0.00} · {item.EntryCandidates.Count} 个入口候选"
        }).ToArray();
    }

    private void ClearDetection()
    {
        _report = null;
        LanguageComboBox.ItemsSource = Enum.GetValues<LanguageId>()
            .Select(language => new LanguageOption(language, ToDisplayName(language)))
            .ToArray();
        LanguageComboBox.SelectedIndex = -1;
        OutputKindComboBox.ItemsSource = null;
        ParameterPanel.LoadFields(Array.Empty<ParameterMetadata>());
        EntryComboBox.ItemsSource = null;
        DetectionReportTextBox.Clear();
        CandidateListBox.ItemsSource = null;
        StatusTextBlock.Text = string.Empty;
    }

    private static string ToDisplayName(LanguageId language) => language switch
    {
        LanguageId.Python => "Python",
        LanguageId.CSharp => "C#",
        LanguageId.C => "C",
        LanguageId.JavaScriptTypeScript => "JavaScript/TypeScript",
        LanguageId.Html => "HTML",
        _ => language.ToString()
    };

    private void RefreshOutputKinds()
    {
        if (LanguageComboBox.SelectedItem is not LanguageOption language) return;
        var options = Enum.GetValues<OutputKind>()
            .Where(kind => CapabilityMatrix.IsSupported(language.Id, kind))
            .Select(kind => new OutputKindOption(kind, ToDisplayName(kind)))
            .ToArray();
        OutputKindComboBox.ItemsSource = options;
        OutputKindComboBox.SelectedItem = options.FirstOrDefault(item => item.Kind == OutputKind.HttpService) ?? options.FirstOrDefault();
    }

    private static string ToDisplayName(OutputKind kind) => kind switch
    {
        OutputKind.PortableExe => "便携式 EXE",
        OutputKind.MultiFileZip => "ZIP（多文件 EXE）",
        OutputKind.HttpService => "HTTP 服务",
        OutputKind.InnoSetup => "Inno Setup",
        OutputKind.AndroidApk => "Android APK",
        _ => kind.ToString()
    };

    private static ParameterDocument LoadParameterDocument()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "data", "parameters.json");
        return new ParameterMetadataLoader().Load(path);
    }
}
