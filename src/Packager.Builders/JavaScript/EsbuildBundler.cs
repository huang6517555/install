using Packager.Builders.Common;
using Packager.Core.Builders;

namespace Packager.Builders.JavaScript;

public sealed class EsbuildBundler
{
    public BuildCommand Create(string projectRoot, string entry, string outputFile, IReadOnlyDictionary<string, object?> parameters)
    {
        var args = new List<string> { "--yes", "esbuild", entry, "--bundle", "--platform=node", "--target=" + Get(parameters, "esbuildTarget", "node20"), "--outfile=" + outputFile };
        if (GetBool(parameters, "esbuildMinify", false)) args.Add("--minify");
        foreach (var external in Get(parameters, "esbuildExternal", string.Empty).Split(new[] { '\r', '\n', ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            args.Add("--external:" + external);
        }
        return new BuildCommand(Get(parameters, "npxExecutable", "npx.cmd"), args, projectRoot);
    }

    private static string Get(IReadOnlyDictionary<string, object?> values, string key, string fallback) => values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value?.ToString()) ? value.ToString()! : fallback;
    private static bool GetBool(IReadOnlyDictionary<string, object?> values, string key, bool fallback) => values.TryGetValue(key, out var value) && bool.TryParse(value?.ToString(), out var parsed) ? parsed : fallback;
}
