// <copyright file="ProjectReferenceDisposition.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Explains the remaining project dependency and how to retire it.</summary>
/// <param name="Reference">Project dependency under review.</param>
/// <param name="Classification">Disposition assigned under the register legend.</param>
/// <param name="Rationale">Reason for the chosen disposition.</param>
/// <param name="TargetEndState">Intended dependency boundary.</param>
/// <param name="PathToGetThere">Steps needed to reach the intended boundary.</param>
/// <param name="RemovedInThisStory">Whether Story 1.3 removed this dependency.</param>
/// <param name="OwningStory">Story responsible for the change, where applicable.</param>
internal sealed record ProjectReferenceDisposition(
    string Reference,
    string Classification,
    string Rationale,
    string TargetEndState,
    string PathToGetThere,
    bool RemovedInThisStory,
    string OwningStory);
