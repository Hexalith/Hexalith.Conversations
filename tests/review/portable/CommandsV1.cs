// <copyright file="CommandsV1.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Describes how to reproduce the conformance and fault experiments.</summary>
/// <param name="ConformanceOracle">Command that runs the release suite.</param>
/// <param name="Coverage">Command that collects coverage.</param>
/// <param name="FaultInjection">Steps to introduce a fault and rerun the suite.</param>
internal sealed record CommandsV1(string ConformanceOracle, string Coverage, string FaultInjection);
