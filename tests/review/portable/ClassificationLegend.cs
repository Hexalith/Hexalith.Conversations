// <copyright file="ClassificationLegend.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Defines the permitted treatment of each kind of test coupling.</summary>
/// <param name="ReExpressNeverDelete">Rule for mandatory behavior coverage that must survive a rewrite.</param>
/// <param name="ReExpress">Rule for replacing an implementation check with a behavior check.</param>
/// <param name="PlumbingOnlyRetire">Conditions for retiring a test of removed infrastructure.</param>
/// <param name="CoupledRetarget">Rule for moving a deliberately coupled check with its implementation.</param>
internal sealed record ClassificationLegend(
    string ReExpressNeverDelete,
    string ReExpress,
    string PlumbingOnlyRetire,
    string CoupledRetarget);
