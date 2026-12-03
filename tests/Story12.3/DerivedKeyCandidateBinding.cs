// <copyright file="DerivedKeyCandidateBinding.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Reflection;
using System.Security.Cryptography;

namespace Hexalith.Conversations.Tests;

/// <summary>Identifies the actual Server and test assemblies executing a Story 12.3 assertion.</summary>
internal static class DerivedKeyCandidateBinding
{
    /// <summary>Writes both independently embedded revisions and both binary digests to the current test receipt.</summary>
    /// <param name="serverAssembly">The production assembly loaded by the test.</param>
    /// <param name="testAssembly">The assembly containing the test being executed.</param>
    internal static void Emit(Assembly serverAssembly, Assembly testAssembly)
    {
        string serverCommit = ReadCommit(serverAssembly);
        string testCommit = ReadCommit(testAssembly);
        string serverSha = HashAssembly(serverAssembly);
        string testSha = HashAssembly(testAssembly);
        TestContext.Current.TestOutputHelper?.WriteLine(
            $"CANDIDATE_BINDING|commit={serverCommit}|testCommit={testCommit}|serverSha256={serverSha}|testAssemblySha256={testSha}");
    }

    private static string ReadCommit(Assembly assembly)
    {
        string info = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? string.Empty;
        int plus = info.LastIndexOf('+');
        return plus < 0 ? "unknown" : info[(plus + 1)..];
    }

    private static string HashAssembly(Assembly assembly)
        => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location)));
}
