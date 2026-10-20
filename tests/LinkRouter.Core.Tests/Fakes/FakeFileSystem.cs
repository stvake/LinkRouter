using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Core.Tests.Fakes;

/// <summary>Only the files the test lists "exist"; by default none do.</summary>
public sealed class FakeFileSystem : IFileSystem
{
    public HashSet<string> ExistingFiles { get; } = new();

    public bool FileExists(string path) => ExistingFiles.Contains(path);
}
