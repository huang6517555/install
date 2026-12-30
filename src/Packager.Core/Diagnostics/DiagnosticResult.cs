namespace Packager.Core.Diagnostics;

public sealed record DiagnosticResult(DiagnosticCode Code, string Title, string Suggestion, string Raw, int? LineNumber = null);
