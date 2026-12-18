namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Captured Classification Legend in the release evidence.</summary>
/// <param name="ReExpressNeverDelete">The recorded re express never delete.</param>
/// <param name="ReExpress">The recorded re express.</param>
/// <param name="PlumbingOnlyRetire">The recorded plumbing only retire.</param>
/// <param name="CoupledRetarget">The recorded coupled retarget.</param>
internal sealed record ClassificationLegend(
    string ReExpressNeverDelete,
    string ReExpress,
    string PlumbingOnlyRetire,
    string CoupledRetarget);
