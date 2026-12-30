namespace Packager.Core.Diagnostics;

public sealed record DiagnosticRule(DiagnosticCode Code, string Pattern, string Title, string Suggestion);
