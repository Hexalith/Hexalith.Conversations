// <copyright file="BehaviorFindingV1.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Relates a release behavior to its production code, coverage and fault experiment.</summary>
/// <param name="Id">Stable identifier for the finding.</param>
/// <param name="Name">Release behavior under test.</param>
/// <param name="Risk">Regression the oracle must detect.</param>
/// <param name="ProductionPaths">Files implementing this behavior.</param>
/// <param name="CoveringTestsBefore">Tests exercising the behavior before the experiment.</param>
/// <param name="MeasuredGap">Coverage missing at the baseline.</param>
/// <param name="FaultInjection">Experiment used to test sensitivity to regressions.</param>
/// <param name="BackfillTests">Tests added to close the gap.</param>
/// <param name="Disposition">Action taken or assigned for follow-up.</param>
/// <param name="AddressesAcceptanceCriteria">Acceptance criteria covered by the finding.</param>
internal sealed record BehaviorFindingV1(
    int Id,
    string Name,
    string Risk,
    IReadOnlyList<string> ProductionPaths,
    IReadOnlyList<string> CoveringTestsBefore,
    string MeasuredGap,
    FaultInjectionV1 FaultInjection,
    IReadOnlyList<string> BackfillTests,
    string Disposition,
    IReadOnlyList<string> AddressesAcceptanceCriteria);
