using System.Text.Json;

using Hexalith.Conversations.Commands;
using Hexalith.Conversations.Contracts.Queries;
using Hexalith.Conversations.Contracts.Routing;
using Hexalith.Conversations.Server.Projections;
using Hexalith.Conversations.Server.Queries;
using Hexalith.EventStore.Contracts.Authorization;
using Hexalith.EventStore.Contracts.Projections;
using Hexalith.EventStore.Contracts.Routing;
using Hexalith.EventStore.DomainService;
using Hexalith.EventStore.ServiceDefaults.Routing;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Hexalith.Conversations.Server.Tests.ResolutionMetadata;

// An immutable, validated source-fixture generation. Receiver filters and capability checks remain
// the SDK implementation; this authority supplies no activation or installation qualification.
/// <summary>Supplies an immutable validated generation for the actual projection receiver registrations.</summary>
/// <param name="services">The isolated owner services.</param>
/// <param name="tenant">The exact committed tenant scope.</param>
/// <param name="endpoints">The actual mapped SDK receiver endpoints.</param>
/// <param name="includeDetailQuery">Whether to enroll the conversation detail receiver.</param>
/// <param name="includePilotCreate">Whether to enroll the pilot create receiver and its admission policy.</param>
/// <param name="includeListQuery">Whether to enroll the conversation list receiver.</param>
internal sealed class ResolutionRouteCatalog(
    IServiceProvider services, string tenant, Func<IEnumerable<Endpoint>> endpoints, bool includeDetailQuery = false,
    bool includePilotCreate = false, bool includeListQuery = false) : IRouteCatalogAuthority
{
    /// <summary>Gets the exact application identity of the isolated owner.</summary>
    public const string AppId = "conversations-enrollment-fixture";
    private CommittedRouteCatalogSnapshot? _snapshot;

    /// <summary>Gets the validated generation and observed projection capabilities.</summary>
    public CommittedRouteCatalogSnapshot Snapshot => _snapshot ??= CreateSnapshot();

    /// <inheritdoc/>
    public Task<RouteCatalogDispatchLease> AcquireAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new RouteCatalogDispatchLease(Snapshot, static () => Task.CompletedTask));
    }

    /// <inheritdoc/>
    public Task<RouteCatalogGenerationReadback> ReadbackAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var envelope = Snapshot.Envelope;
        return Task.FromResult(new RouteCatalogGenerationReadback(Snapshot.Epoch, envelope.Generation,
            Snapshot.RootDigest, envelope.RouteFacetDigest, envelope.IdempotencyFacetDigest, envelope.Profile, [], true));
    }

    /// <inheritdoc/>
    public Task PrepareAsync(RouteCatalogActivation candidate, CancellationToken cancellationToken = default)
        => Task.FromException(Immutable());

    /// <inheritdoc/>
    public Task<RouteCatalogHostAttestation> ReadyAsync(string attemptId, CancellationToken cancellationToken = default)
        => Task.FromException<RouteCatalogHostAttestation>(Immutable());

    /// <inheritdoc/>
    public Task CommitAsync(string attemptId, CancellationToken cancellationToken = default)
        => Task.FromException(Immutable());

    /// <inheritdoc/>
    public Task RollbackAsync(RouteCatalogRollbackRequest request, CancellationToken cancellationToken = default)
        => Task.FromException(Immutable());

    /// <inheritdoc/>
    public Task ReconcileAsync(RouteCatalogQuiescenceRequest request, CancellationToken cancellationToken = default)
        => Task.FromException(Immutable());

    private CommittedRouteCatalogSnapshot CreateSnapshot()
    {
        using IServiceScope scope = services.CreateScope();
        IServiceProvider local = scope.ServiceProvider;
        List<RouteContractDeclaration> declarations = [];
        List<RouteCatalogEntry> targets = [];
        List<RouteOperationContract> operations = [];
        List<IdempotencyCatalogEntry> admissions = [];
        foreach (IAsyncDomainProjectionHandler handler in local.GetServices<IAsyncDomainProjectionHandler>())
        {
            Add(handler.Domain + "-" + handler.ProjectionType, handler.Domain, handler.ProjectionType,
                handler.GetType(), "project/v2");
        }
        foreach (IDomainProjectionHandler handler in local.GetServices<IDomainProjectionHandler>())
        {
            Add(handler.Domain + "-legacy", handler.Domain, ConversationProjectionHandler.ConversationProjectionType,
                handler.GetType(), "project");
        }

        if (includeDetailQuery)
        {
            var declaration = ConversationsCatalogDeclarations.Routes.Single(route => route.MessageType == GetConversationQuery.QueryType);
            var operation = ConversationsCatalogDeclarations.CreateOperations(typeof(ConversationsAssemblyMarker).Assembly)
                .Single(item => item.RouteId == declaration.RouteId);
            declarations.Add(declaration);
            operations.Add(operation);
            targets.Add(new(declaration.RouteId, 1, RouteCatalogCodec.ComputeDeclarationDigest(declaration), AppId, "query",
                declaration.ContractVersion, declaration.CredentialKind, declaration.Operation, false, tenant, operation.Digest));
        }

        if (includeListQuery)
        {
            var declaration = ConversationsCatalogDeclarations.Routes.Single(route => route.MessageType == ListConversationsDomainQueryHandler.ConversationListQueryType);
            var operation = ConversationsCatalogDeclarations.CreateOperations(typeof(ConversationsAssemblyMarker).Assembly)
                .Single(item => item.RouteId == declaration.RouteId);
            declarations.Add(declaration);
            operations.Add(operation);
            targets.Add(new(declaration.RouteId, 1, RouteCatalogCodec.ComputeDeclarationDigest(declaration), AppId, "query",
                declaration.ContractVersion, declaration.CredentialKind, declaration.Operation, false, tenant, operation.Digest));
        }

        if (includePilotCreate)
        {
            var policy = ConversationsCatalogDeclarations.Commands.Single(command => command.Route.MessageType == nameof(CreateHumanConversation));
            var declaration = policy.Route;
            var operation = ConversationsCatalogDeclarations.CreateOperations(typeof(ConversationsAssemblyMarker).Assembly)
                .Single(item => item.RouteId == declaration.RouteId);
            declarations.Add(declaration);
            operations.Add(operation);
            targets.Add(new(declaration.RouteId, 1, RouteCatalogCodec.ComputeDeclarationDigest(declaration), AppId, "process",
                declaration.ContractVersion, declaration.CredentialKind, declaration.Operation, false, tenant, operation.Digest));
            var admission = new IdempotencyCatalogEntry(declaration.RouteId, 1, declaration.Domain, declaration.MessageType!,
                policy.AdapterId, policy.OperationId, policy.PolicyVersion, policy.DescriptorSchema,
                RouteCatalogCodec.ComputeDescriptorDigest(policy.DescriptorSchema), "mutation", "v1", ["v1"],
                "fixture-secretstore", "fixture-keys", "v1", [new("v1", "v1")], AppId, string.Empty);
            admissions.Add(admission with { ContentDigest = RouteCatalogCodec.ComputeIdempotencyEntryDigest(admission) });
        }

        RouteCatalogEnvelope envelope = RouteCatalogCodec.Seal(new(3, 1, "Production", false,
            declarations, targets, admissions, string.Empty, string.Empty, operations, []));
        return new(RouteCatalogCodec.Encode(envelope), RouteCatalogCodec.ComputeRootDigest(envelope), 1,
            RouteCatalogDomainObservation.Auxiliary(local, endpoints()),
            RouteCatalogDomainObservation.Capabilities(local), AppId);

        void Add(string id, string domain, string projection, Type handler, string method)
        {
            RouteContractDeclaration declaration = new(id, "projection", domain, null, projection, "v1", null,
                "workload", EventStoreOperationIdentifiers.DomainServiceProject, null, [],
                new(handler.FullName!, "exact", [projection], "domain-service", null, [projection]));
            RouteOperationContract operation = RouteOperationSchema.Create(declaration,
                method == "project" ? typeof(ProjectionRequest) : typeof(ProjectionDispatchRequest),
                method == "project" ? typeof(ProjectionResponse) : typeof(ProjectionDispatchResponse),
                "internal", "agent-eligible", JsonSerializerOptions.Web);
            declarations.Add(declaration);
            operations.Add(operation);
            targets.Add(new(id, 1, RouteCatalogCodec.ComputeDeclarationDigest(declaration), AppId, method,
                "v1", declaration.CredentialKind, declaration.Operation, false, tenant, operation.Digest));
        }
    }

    private static RouteCatalogUnavailableException Immutable()
        => new("The isolated projection fixture generation is immutable.");
}
