// <copyright file="DetectedVarianceV1.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Records an unexpected observation for follow-up.</summary>
/// <param name="Observation">Unexpected behavior seen during measurement.</param>
/// <param name="Handoff">Follow-up action and responsible owner.</param>
internal sealed record DetectedVarianceV1(string Observation, string Handoff);
