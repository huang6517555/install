using Packager.Core.Models;

namespace Packager.Core.Validation;

public sealed record ValidationIssue(string Code, string Message);

public sealed record ValidationResult(bool IsValid, IReadOnlyList<ValidationIssue> Issues)
{
    public static ValidationResult Success() => new(true, Array.Empty<ValidationIssue>());
}

public static class BuildPlanValidator
{
    public static ValidationResult Validate(BuildPlan plan)
    {
        var issues = new List<ValidationIssue>();

        if (!CapabilityMatrix.IsSupported(plan.Project.Language, plan.OutputKind))
        {
            issues.Add(new ValidationIssue(
                "UNSUPPORTED_COMBINATION",
                CapabilityMatrix.GetUnsupportedReason(plan.Project.Language, plan.OutputKind)!));
        }

        if (plan.OutputKind == OutputKind.InnoSetup &&
            plan.Parameters.TryGetValue("innoSourceKind", out var source) &&
            source is string sourceText &&
            !CapabilityMatrix.IsValidInnoSource(sourceText))
        {
            issues.Add(new ValidationIssue("INVALID_INNO_SOURCE", "Inno Setup 不能以 APK 作为输入；APK 无需 PC 安装器。"));
        }

        return issues.Count == 0
            ? ValidationResult.Success()
            : new ValidationResult(false, issues);
    }
}
