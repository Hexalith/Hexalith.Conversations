// <copyright file="ConformanceTierAssemblyInventory.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

using Hexalith.Conversations.TestSupport;

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Reads both declared tier metadata tables without loading module-internal runtime types.</summary>
internal static class ConformanceTierAssemblyInventory
{
    /// <summary>Returns the suite class names from both current tier binaries.</summary>
    /// <returns>The complete suite name inventory, retaining duplicate entries.</returns>
    internal static string[] SuiteClassNames()
    {
        DirectoryInfo directory = new(AppContext.BaseDirectory);
        string framework = directory.Name;
        string configuration = directory.Parent!.Name;
        string root = RepositoryLocator.FindRepositoryRoot();

        List<string> names = [];
        foreach (string name in new[] { "Hexalith.Conversations.Conformance.Portable.Tests", "Hexalith.Conversations.Conformance.Tests" })
        {
            string assemblyPath = RepositoryLocator.ContainedFile(
                Path.Combine(root, "tests", name, "bin", configuration, framework, name + ".dll"),
                root);
            using FileStream stream = File.OpenRead(assemblyPath);
            using PEReader reader = new(stream);
            MetadataReader metadata = reader.GetMetadataReader();
            foreach (TypeDefinitionHandle handle in metadata.TypeDefinitions)
            {
                TypeDefinition type = metadata.GetTypeDefinition(handle);
                string typeName = metadata.GetString(type.Name);
                if (metadata.GetString(type.Namespace) == "Hexalith.Conversations.Conformance.Tests"
                    && typeName.EndsWith("ConformanceSuiteTest", StringComparison.Ordinal))
                {
                    names.Add(typeName);
                }
            }
        }

        names.Count.ShouldBe(names.Distinct(StringComparer.Ordinal).Count(), "ASSERTION_INVENTORY_DRIFT: a suite compiles in both tiers.");
        return names.ToArray();
    }
}
