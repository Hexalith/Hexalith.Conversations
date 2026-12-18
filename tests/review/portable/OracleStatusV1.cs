namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Captured Oracle Status V1 in the release evidence.</summary>
/// <param name="BaselineBeforeBackfill">The recorded baseline before backfill.</param>
/// <param name="BackfillTestCount">The recorded backfill test count.</param>
/// <param name="TotalAfterBackfill">The recorded total after backfill.</param>
/// <param name="Result">The recorded result.</param>
/// <param name="Note">The recorded note.</param>
internal sealed record OracleStatusV1(
    int BaselineBeforeBackfill,
    int BackfillTestCount,
    int TotalAfterBackfill,
    string Result,
    string Note);
