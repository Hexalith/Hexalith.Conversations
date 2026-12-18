namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>
/// Append-only record of a Story 2.6 (FR-8) structural disposition: the verified-gap finding that FR-8's named
/// shared target (Commons generic value/identifier converters + a source-gen JSON-context base) does not exist in
/// the Epic-2 consumable surface, so the build + the <c>NameTypeMapper</c> publicize are re-scoped to FR-14 /
/// Story 3.6 (an inventory <c>changeLog</c> entry accompanies this re-scope); the within-area reclassification of
/// the prefixed-identifier converters as a genuine domain rule (Keep-aligned) versus the two ruleless value-base
/// skeletons; and the AC-2 negative finding (the only public helper needs a public-contract reshape) with the
/// generic-converter wire-shape oracle confirmed pinned — recorded so no later test-count change is unaccounted for
/// (agreements A2/A3; Story 5.2 reconciliation).
/// </summary>
/// <param name="Subject">The recorded subject.</param>
/// <param name="Change">The recorded change.</param>
/// <param name="Ac">The recorded ac.</param>
/// <param name="Rationale">The recorded rationale.</param>
/// <param name="OwningStory">The recorded owning story.</param>
/// <param name="GreenAfterChange">The recorded green after change.</param>
internal sealed record Story26StructuralDisposition(
    string Subject,
    string Change,
    string Ac,
    string Rationale,
    string OwningStory,
    bool GreenAfterChange);
