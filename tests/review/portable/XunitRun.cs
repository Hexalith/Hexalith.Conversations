// <copyright file="XunitRun.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Summarizes an xUnit receipt used to verify projection scenarios.</summary>
/// <param name="Passed">Number of successful executions.</param>
/// <param name="Failed">Number of unsuccessful executions.</param>
/// <param name="Skipped">Number of skipped executions.</param>
/// <param name="PassedTests">Test identities with a passing result in this receipt.</param>
internal sealed record XunitRun(int Passed, int Failed, int Skipped, IReadOnlyCollection<string> PassedTests);
