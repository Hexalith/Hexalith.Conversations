namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>
/// Append-only record of a Story 2.7 (FR-9) structural disposition: the verified-gap finding that FR-9's three
/// named shared duplicate targets (the shared <c>DomainResultAssertions</c>, the shared gateway-client fake, and
/// <c>InMemoryStateManager</c>) have no in-module re-implementation to remove; the correction that the inventory
/// <c>duplicate-test-fakes</c> Consume area's single file is a source-tree-root path locator with no shared
/// equivalent (genuinely Keep, recorded via an append-only inventory <c>changeLog</c> challenge/upheld note); and
/// the confirmation that the genuine shared-fake consume already landed in Story 2.4 (preserved) together with the
/// AC-2 assertion-swap negative finding (net zero swaps — the direct assertions are a strict superset of the shared
/// helpers) — recorded so no later test-count change is unaccounted for (agreements A2/A3; Story 5.2 reconciliation).
/// </summary>
/// <param name="Subject">The recorded subject.</param>
/// <param name="Change">The recorded change.</param>
/// <param name="Ac">The recorded ac.</param>
/// <param name="Rationale">The recorded rationale.</param>
/// <param name="OwningStory">The recorded owning story.</param>
/// <param name="GreenAfterChange">The recorded green after change.</param>
internal sealed record Story27StructuralDisposition(
    string Subject,
    string Change,
    string Ac,
    string Rationale,
    string OwningStory,
    bool GreenAfterChange);
