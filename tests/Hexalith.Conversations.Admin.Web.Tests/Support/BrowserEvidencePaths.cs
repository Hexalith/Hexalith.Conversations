// <copyright file="BrowserEvidencePaths.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Security.Cryptography;
using System.Text.Json;

namespace Hexalith.Conversations.Admin.Web.Tests.Support;

/// <summary>
/// Allocates one browser evidence directory per test process.
/// </summary>
internal static class BrowserEvidencePaths
{
    private static readonly Lazy<string> RunDirectory = new(CreateRunDirectory);

    /// <summary>
    /// Creates a lane directory within the current run and reports the run path.
    /// </summary>
    /// <param name="lane">The browser evidence lane.</param>
    /// <returns>The absolute lane directory path.</returns>
    public static string CreateLaneDirectory(string lane)
    {
        string runDirectory = RunDirectory.Value;
        TestContext.Current.TestOutputHelper?.WriteLine($"Browser evidence: {runDirectory}");
        return Directory.CreateDirectory(Path.Combine(runDirectory, lane)).FullName;
    }

    /// <summary>
    /// Records the generated files and their digests after a lane passes.
    /// </summary>
    /// <param name="laneDirectory">The lane evidence directory.</param>
    public static void MarkPassed(string laneDirectory)
    {
        Dictionary<string, string> files = new(StringComparer.Ordinal);
        foreach (string path in Directory.EnumerateFiles(laneDirectory, "*", SearchOption.AllDirectories))
        {
            string relativePath = Path.GetRelativePath(laneDirectory, path).Replace(Path.DirectorySeparatorChar, '/');
            using FileStream file = File.OpenRead(path);
            files.Add(relativePath, Convert.ToHexStringLower(SHA256.HashData(file)));
        }

        var manifest = new { RunId = Path.GetFileName(RunDirectory.Value), Files = files };
        File.WriteAllText(Path.Combine(laneDirectory, "passed.json"), JsonSerializer.Serialize(manifest));
    }

    private static string CreateRunDirectory()
    {
        string? configuredParent = Environment.GetEnvironmentVariable("HEXALITH_BROWSER_EVIDENCE_PARENT");
        string parent = string.IsNullOrWhiteSpace(configuredParent)
            ? Path.Combine(FindRepositoryRoot(), "TestResults", "shared-ci", "browser-evidence")
            : configuredParent;
        return Directory.CreateDirectory(Path.Combine(parent, $"run-{Guid.NewGuid():N}")).FullName;
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "Hexalith.Conversations.slnx")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new InvalidOperationException("Could not locate Hexalith.Conversations.slnx from the test output folder.");
    }
}
