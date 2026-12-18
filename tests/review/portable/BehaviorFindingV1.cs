namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Captured Behavior Finding V1 in the release evidence.</summary>
/// <param name="Id">The recorded id.</param>
/// <param name="Name">The recorded name.</param>
/// <param name="Risk">The recorded risk.</param>
/// <param name="ProductionPaths">The recorded production paths.</param>
/// <param name="CoveringTestsBefore">The recorded covering tests before.</param>
/// <param name="MeasuredGap">The recorded measured gap.</param>
/// <param name="FaultInjection">The recorded fault injection.</param>
/// <param name="BackfillTests">The recorded backfill tests.</param>
/// <param name="Disposition">The recorded disposition.</param>
/// <param name="AddressesAcceptanceCriteria">The recorded addresses acceptance criteria.</param>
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
