using System.Text;

using Hexalith.Conversations.TestSupport;

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Reads regular historical inputs and replays generators without modifying protected artifacts.</summary>
internal static class ReviewEvidence
{
    /// <summary>The approved Story 9.2 execution revision.</summary>
    internal const string Accepted = "af51d8f3c34dfe5680aef18e1735764980372f0e";

    /// <summary>The committed revision holding real regular, symlink and gitlink mode probes.</summary>
    internal const string ModeProbeRevision = "47607579840c580ee8bd5b09b1b5370748a45af7";

    /// <summary>A committed mode-120000 symlink entry at <see cref="ModeProbeRevision"/>.</summary>
    internal const string ModeProbeSymlinkPath = "_bmad-output/initiative-conversations/architecture-Conversations-2026-08-02/architecture-Conversations-2026-08-02.md";

    /// <summary>A committed mode-160000 submodule gitlink entry at <see cref="ModeProbeRevision"/>.</summary>
    internal const string ModeProbeGitlinkPath = "references/Hexalith.EventStore";

    /// <summary>A committed mode-100644 regular file entry at <see cref="ModeProbeRevision"/>.</summary>
    internal const string ModeProbeRegularPath = "docs/release-evidence/success-metric-report-and-attestation-v1.json";

    /// <summary>Resolves an exact module worktree, excluding the enclosing repository.</summary>
    internal static string ResolveModule(string root, string path)
    {
        string candidate = RepositoryLocator.ContainedFile(Path.Combine(root, path), root);
        var result = new GitFacts().ResolveRepositoryAsync(candidate).GetAwaiter().GetResult();
        if (!result.IsSuccess)
        {
            throw new IOException($"{result.Code}: {result.Message}");
        }

        return result.Value!;
    }

    /// <summary>Loads a frozen file only when regular mode and exact revision are proven.</summary>
    internal static byte[] Blob(string path, string revision = Accepted)
    {
        var ledger = new AssertionLedger();
        string root = RepositoryLocator.FindRepositoryRoot();
        GitFacts git = new();
        if (revision == "HEAD")
        {
            var head = git.ResolveRevisionAsync(root, revision).GetAwaiter().GetResult();
            head.IsSuccess.ShouldBeTrue(head.Message);
            revision = head.Value!;
        }

        var fact = git.ReadRegularBlobAsync(root, revision, path).GetAwaiter().GetResult();
        BoundaryAssertions.HistoryAvailable(ledger, path, fact).ShouldBeTrue(fact.Message);
        BoundaryAssertions.Equal(ledger, "revision", revision, fact.Value!.Revision).ShouldBeTrue();
        ledger.Evaluate().Passed.ShouldBeTrue();
        return fact.Value.Content;
    }

    /// <summary>Proves actual nonregular tree entries cannot substitute for signed files and regular blobs succeed.</summary>
    internal static void ValidateModes()
    {
        string root = RepositoryLocator.FindRepositoryRoot();
        foreach ((string mode, string path) in new[]
        {
            ("120000", ModeProbeSymlinkPath),
            ("160000", ModeProbeGitlinkPath),
        })
        {
            var tree = GitFacts.CaptureText(root, ["ls-tree", ModeProbeRevision, "--", path]);
            tree.ExitCode.ShouldBe(0);
            tree.Output.ShouldStartWith(mode);
            var rejected = new GitFacts().ReadRegularBlobAsync(root, ModeProbeRevision, path).GetAwaiter().GetResult();
            rejected.Code.ShouldBe("BLOB_INVALID");
            Should.Throw<ShouldAssertException>(() => Blob(path, ModeProbeRevision));
        }

        var regularTree = GitFacts.CaptureText(root, ["ls-tree", ModeProbeRevision, "--", ModeProbeRegularPath]);
        regularTree.ExitCode.ShouldBe(0);
        regularTree.Output.ShouldStartWith("100644");
        var accepted = new GitFacts().ReadRegularBlobAsync(root, ModeProbeRevision, ModeProbeRegularPath).GetAwaiter().GetResult();
        accepted.IsSuccess.ShouldBeTrue(accepted.Message);
        accepted.Value!.Content.ShouldNotBeEmpty();
        Blob(ModeProbeRegularPath, ModeProbeRevision).ShouldBe(accepted.Value.Content);
    }

    /// <summary>Asserts a vacated repository-relative path does not exist as a file, directory or symlink.</summary>
    internal static void AssertPathAbsent(string root, string relativePath, string? customMessage = null)
    {
        GitFact<string> contained = RepositoryLocator.ResolveContainedPath(root, relativePath);
        contained.IsSuccess.ShouldBeTrue(customMessage ?? $"{relativePath}: {contained.Code}: {contained.Message}");
        Path.Exists(contained.Value!).ShouldBeFalse(customMessage ?? relativePath);
    }

    /// <summary>Returns true when the value is a 64-character lowercase hexadecimal SHA-256 digest.</summary>
    internal static bool IsLowercaseSha256(string? value)
        => value is { Length: 64 }
            && value.All(static character => character is >= '0' and <= '9' or >= 'a' and <= 'f');

    /// <summary>Writes generated bytes privately and compares the disk result to the original delivery.</summary>
    internal static string RoundTrip(string name, string json)
    {
        DirectoryInfo temp = ReleaseEvidenceArtifactCollection.CreateScratchDirectory();
        try
        {
            string path = RepositoryLocator.ContainedFile(Path.Combine(temp.FullName, name), temp.FullName);
            File.WriteAllText(path, json);
            byte[] bytes = RepositoryLocator.ReadAllBytes(path, temp.FullName);
            bytes.ShouldBe(Encoding.UTF8.GetBytes(json));
            bytes.ShouldBe(RepositoryLocator.ReadAllBytes(Path.Combine(RepositoryLocator.FindRepositoryRoot(), "docs", "release-evidence", name)));
            return Encoding.UTF8.GetString(bytes);
        }
        finally
        {
            temp.Delete(true);
        }
    }
}
