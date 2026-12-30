using Packager.Builders.Common;
using Packager.Core.Builders;

namespace Packager.Builders.JavaScript;

public sealed class SeaBuilder
{
    public BuildCommand CreateBuildSea(string nodeExecutable, string seaConfig, string workingDirectory) =>
        new(nodeExecutable, new[] { "--build-sea", seaConfig }, workingDirectory);

    public BuildCommand CreateLegacyBlob(string nodeExecutable, string seaConfig, string workingDirectory) =>
        new(nodeExecutable, new[] { "--experimental-sea-config", seaConfig }, workingDirectory);

    public BuildCommand CreatePostject(string postjectExecutable, string executable, string blob, string workingDirectory)
    {
        return new BuildCommand(postjectExecutable, new[]
        {
            executable, "NODE_SEA_BLOB", blob,
            "--sentinel-fuse", "NODE_SEA_FUSE_fce6804c-2f80-4f0b-9f10-8e7c8e0d4f2a",
            "--overwrite"
        }, workingDirectory);
    }
}
