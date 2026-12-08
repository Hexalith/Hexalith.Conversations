// <copyright file="ConversationTelemetryHostHarness.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using Hexalith.Conversations.Contracts.Identifiers;
using Hexalith.Conversations.Contracts.Queries;
using Hexalith.Conversations.Server.Diagnostics;
using Hexalith.Conversations.Server.Projections;
using Hexalith.Conversations.Server.Queries;
using Hexalith.Conversations.Server.TenantAccess;
using Hexalith.Conversations.Server.Tests.Agents;
using Hexalith.Conversations.Server.Tests.ResolutionMetadata;
using Hexalith.EventStore.Client.Projections;
using Hexalith.EventStore.Contracts.Projections;
using Hexalith.EventStore.Contracts.Queries;
using Hexalith.EventStore.DomainService;
using Hexalith.EventStore.ServiceDefaults.Authentication;
using Hexalith.EventStore.ServiceDefaults.Routing;
using Hexalith.EventStore.Testing.Fakes;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;

using Shouldly;

namespace Hexalith.Conversations.Server.Tests.Diagnostics;

/// <summary>
/// Boots <see cref="Program"/> via <see cref="WebApplicationFactory{TEntryPoint}"/> with host-attached
/// OpenTelemetry metric and log collectors for end-to-end projection telemetry tests.
/// </summary>
internal sealed class ConversationTelemetryHostHarness : IDisposable
{
    private const string ChannelToken = "conversations-telemetry-test-channel";
    private const string Issuer = "conversations-telemetry-test-issuer";
    private const string AppId = ResolutionRouteCatalog.AppId;

    private readonly BaseExportingMetricReader _metricReader;
    private readonly string _signingKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    /// <summary>
    /// Initializes a new instance of the <see cref="ConversationTelemetryHostHarness"/> class.
    /// </summary>
    /// <param name="tenantId">The tenant identifier registered in the test route catalog.</param>
    /// <param name="enableReadFaults">Whether to install an adapter for injecting projection read faults.</param>
    /// <param name="configureServices">Optional service substitutions for a test scenario.</param>
    public ConversationTelemetryHostHarness(
        string tenantId,
        bool enableReadFaults = false,
        Action<IServiceCollection>? configureServices = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tenantId);

        TenantAccess = new ConversationTelemetryTestTenantAccessService();
        ProjectionStore = new ConversationTelemetryTestProjectionStore();
        ReadModelStore = new InMemoryReadModelStore();
        ReadModelStoreWrapper = new ConversationTelemetryTestReadModelStore(ReadModelStore);
        MetricExporter = new ConversationTelemetryMetricExporter(ConversationTelemetryDefinitions.MeterName);
        _metricReader = new BaseExportingMetricReader(MetricExporter);
        LogExporter = new ConversationTelemetryLogExporter();

        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            Dictionary<string, string?> settings = DeletionRuntimeTestSettings.Configuration(enabled: false);
            settings[DaprAppChannelToken.ConfigurationKey] = ChannelToken;
            settings["EventStore:DomainService:AppId"] = AppId;
            settings["EventStore:DomainService:ServiceVersion"] = "v1";
            settings["Authentication:JwtBearer:Issuer"] = Issuer;
            settings["Authentication:JwtBearer:Audience"] = "hexalith-eventstore";
            settings["Authentication:JwtBearer:SigningKey"] = _signingKey;
            settings["Authentication:JwtBearer:AllowedAlgorithms:0"] = SecurityAlgorithms.HmacSha256;
            settings["Authentication:JwtBearer:RequireHttpsMetadata"] = "false";
            settings["OTEL_EXPORTER_OTLP_ENDPOINT"] = string.Empty;
            foreach ((string key, string? value) in settings)
            {
                builder.UseSetting(key, value);
            }

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IConversationTenantAccessService>();
                services.AddSingleton<IConversationTenantAccessService>(TenantAccess);

                services.RemoveAll<IConversationProjectionReadStore>();
                services.AddSingleton<IConversationProjectionReadStore>(ProjectionStore);

                services.RemoveAll<IReadModelStore>();
                services.AddSingleton<IReadModelStore>(enableReadFaults ? ReadModelStoreWrapper : ReadModelStore);
                services.RemoveAll<IReadModelBatchStore>();
                services.AddSingleton<IReadModelBatchStore>(ReadModelStore);

                services.RemoveAll<IRouteCatalogAuthority>();
                services.AddSingleton(provider => new ResolutionRouteCatalog(
                    provider,
                    tenantId,
                    () => provider.GetRequiredService<EventStoreDomainServiceEndpointSource>().Endpoints!.DataSources
                        .SelectMany(source => source.Endpoints),
                    includeDetailQuery: true,
                    includeListQuery: true));
                services.AddSingleton<IRouteCatalogAuthority>(provider => provider.GetRequiredService<ResolutionRouteCatalog>());

                string fingerprint = Convert.ToHexStringLower(SHA256.HashData("conversations-telemetry-host-test"u8));
                services.Configure<DomainProjectionIdentityOptions>(options =>
                {
                    options.AppId = AppId;
                    options.ServiceVersion = "v1";
                });
                services.Configure<RouteCatalogHostOptions>(options =>
                    options.Identity = new(AppId, AppId, fingerprint, fingerprint, fingerprint));

                services.ConfigureOpenTelemetryMeterProvider(metrics => metrics.AddReader(_metricReader));
                services.ConfigureOpenTelemetryLoggerProvider(logging =>
                    logging.AddProcessor(new SimpleLogRecordExportProcessor(LogExporter)));

                configureServices?.Invoke(services);
            });
        });

        Client = Factory.CreateClient();
    }

    /// <summary>Gets the web application factory hosting <see cref="Program"/>.</summary>
    public WebApplicationFactory<Program> Factory { get; }

    /// <summary>Gets the HTTP client connected to the test host.</summary>
    public HttpClient Client { get; }

    /// <summary>Gets the configurable tenant-access test double.</summary>
    public ConversationTelemetryTestTenantAccessService TenantAccess { get; }

    /// <summary>Gets the configurable projection read-store double.</summary>
    public ConversationTelemetryTestProjectionStore ProjectionStore { get; }

    /// <summary>Gets the in-memory read-model store used by async projection dispatches.</summary>
    public InMemoryReadModelStore ReadModelStore { get; }

    /// <summary>Gets the optional fault-injecting adapter for the in-memory read-model store.</summary>
    public ConversationTelemetryTestReadModelStore ReadModelStoreWrapper { get; }

    /// <summary>Gets the OpenTelemetry metric exporter attached to the host <see cref="MeterProvider"/>.</summary>
    public ConversationTelemetryMetricExporter MetricExporter { get; }

    /// <summary>Gets the OpenTelemetry log exporter attached to the host <see cref="LoggerProvider"/>.</summary>
    public ConversationTelemetryLogExporter LogExporter { get; }

    /// <summary>
    /// Executes an authenticated <c>conversation-detail</c> query via <c>POST /query</c>.
    /// </summary>
    /// <param name="tenant">The tenant identifier.</param>
    /// <param name="conversation">The conversation identifier.</param>
    /// <param name="actor">The caller principal identifier.</param>
    /// <param name="correlationId">The caller correlation identifier.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <param name="payload">Optional UTF-8 JSON query payload bytes.</param>
    /// <returns>The deserialized detail result.</returns>
    public async Task<ConversationDetailResult> PostDetailQueryAsync(
        TenantId tenant,
        ConversationId conversation,
        string actor,
        string correlationId,
        CancellationToken cancellationToken,
        byte[]? payload = null)
    {
        QueryEnvelope envelope = new(
            tenantId: tenant.Value,
            domain: ConversationDomainQueryHandlerBase.ConversationsDomain,
            aggregateId: conversation.Value,
            queryType: GetConversationDomainQueryHandler.ConversationDetailQueryType,
            payload: payload ?? "{}"u8.ToArray(),
            correlationId: correlationId,
            userId: actor)
        {
            OriginalActorId = actor,
            EntityId = conversation.Value,
            CallerAuthority = new("authenticated-caller", [], []),
        };

        QueryResult result = await PostQueryAsync(envelope, cancellationToken).ConfigureAwait(false);
        result.Success.ShouldBeTrue();
        return result.GetPayload().Deserialize<ConversationDetailResult>(JsonSerializerOptions.Web).ShouldNotBeNull();
    }

    /// <summary>
    /// Executes an authenticated <c>conversation-list</c> query via <c>POST /query</c>.
    /// </summary>
    /// <param name="tenant">The tenant identifier.</param>
    /// <param name="actor">The caller principal identifier.</param>
    /// <param name="correlationId">The caller correlation identifier.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The deserialized list result.</returns>
    public async Task<ConversationListResult> PostListQueryAsync(
        TenantId tenant,
        string actor,
        string correlationId,
        CancellationToken cancellationToken)
    {
        QueryEnvelope envelope = new(
            tenantId: tenant.Value,
            domain: ConversationDomainQueryHandlerBase.ConversationsDomain,
            aggregateId: tenant.Value,
            queryType: ListConversationsDomainQueryHandler.ConversationListQueryType,
            payload: "{}"u8.ToArray(),
            correlationId: correlationId,
            userId: actor)
        {
            OriginalActorId = actor,
            CallerAuthority = new("authenticated-caller", [], []),
        };

        QueryResult result = await PostQueryAsync(envelope, cancellationToken).ConfigureAwait(false);
        result.Success.ShouldBeTrue();
        return result.GetPayload().Deserialize<ConversationListResult>(JsonSerializerOptions.Web).ShouldNotBeNull();
    }

    /// <summary>
    /// Queries <c>POST /admin/operational-index-metadata</c> to obtain the live projection catalog fingerprint.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The catalog fingerprint for <c>POST /project/v2</c>.</returns>
    public async Task<string> GetProjectionCatalogFingerprintAsync(CancellationToken cancellationToken)
    {
        AdminOperationalIndexMetadata.Request requestPayload = new([ConversationProjectionHandler.ConversationDomain])
        {
            AppId = AppId,
            ServiceVersion = "v1",
        };

        using HttpRequestMessage request = CreateSignedRequest(
            "/admin/operational-index-metadata",
            requestPayload,
            EventStoreWorkloadOperations.DomainServiceMetadata);
        using HttpResponseMessage response = await Client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        AdminOperationalIndexMetadata.Response metadata = (await response.Content
            .ReadFromJsonAsync<AdminOperationalIndexMetadata.Response>(JsonSerializerOptions.Web, cancellationToken)
            .ConfigureAwait(false)).ShouldNotBeNull();
        return metadata.CatalogFingerprint.ShouldNotBeNull();
    }

    /// <summary>
    /// Dispatches a named async projection request via <c>POST /project/v2</c>.
    /// </summary>
    /// <param name="dispatchRequest">The projection dispatch request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The projection dispatch response.</returns>
    public async Task<ProjectionDispatchResponse> PostAsyncProjectionAsync(
        ProjectionDispatchRequest dispatchRequest,
        CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = CreateSignedRequest(
            "/project/v2",
            dispatchRequest,
            EventStoreWorkloadOperations.DomainServiceProject);
        using HttpResponseMessage response = await Client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content
            .ReadFromJsonAsync<ProjectionDispatchResponse>(JsonSerializerOptions.Web, cancellationToken)
            .ConfigureAwait(false)).ShouldNotBeNull();
    }

    /// <summary>
    /// Dispatches a named async projection reconciliation request via <c>POST /project/v2/reconcile</c>.
    /// </summary>
    /// <param name="dispatchRequest">The projection dispatch request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The projection dispatch response.</returns>
    public async Task<ProjectionDispatchResponse> PostAsyncProjectionReconcileAsync(
        ProjectionDispatchRequest dispatchRequest,
        CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = CreateSignedRequest(
            "/project/v2/reconcile",
            dispatchRequest,
            EventStoreWorkloadOperations.DomainServiceProject);
        using HttpResponseMessage response = await Client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content
            .ReadFromJsonAsync<ProjectionDispatchResponse>(JsonSerializerOptions.Web, cancellationToken)
            .ConfigureAwait(false)).ShouldNotBeNull();
    }

    /// <summary>Dispatches a named projection rebuild through the production HTTP endpoint.</summary>
    /// <param name="dispatchRequest">The projection rebuild request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The projection dispatch response.</returns>
    public async Task<ProjectionDispatchResponse> PostAsyncProjectionRebuildAsync(
        ProjectionDispatchRequest dispatchRequest, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = CreateSignedRequest(
            "/project/rebuild/v1", dispatchRequest, EventStoreWorkloadOperations.DomainServiceProject);
        using HttpResponseMessage response = await Client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
        return (await response.Content
            .ReadFromJsonAsync<ProjectionDispatchResponse>(JsonSerializerOptions.Web, cancellationToken)
            .ConfigureAwait(false)).ShouldNotBeNull();
    }

    /// <summary>
    /// Takes a fresh metric snapshot from the host provider and flushes its logger provider.
    /// </summary>
    public void FlushTelemetry()
    {
        _ = Factory.Services.GetRequiredService<MeterProvider>();
        // Collect on the test thread, with no background reader to coalesce sequential snapshots.
        MetricExporter.Points.Clear();
        _metricReader.Collect(5000).ShouldBeTrue();
        _ = Factory.Services.GetService<LoggerProvider>()?.ForceFlush(5000);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Client.Dispose();
        Factory.Dispose();
        MetricExporter.Dispose();
        LogExporter.Dispose();
    }

    private async Task<QueryResult> PostQueryAsync(QueryEnvelope envelope, CancellationToken cancellationToken)
    {
        Dictionary<string, object> extraClaims = QueryCallerAuthorityBinding.Bind(envelope)
            .ToDictionary(static pair => pair.Key, static pair => (object)pair.Value, StringComparer.Ordinal);
        using HttpRequestMessage request = CreateSignedRequest(
            "/query",
            envelope,
            EventStoreWorkloadOperations.DomainServiceQuery,
            extraClaims);
        using HttpResponseMessage response = await Client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content
            .ReadFromJsonAsync<QueryResult>(cancellationToken)
            .ConfigureAwait(false)).ShouldNotBeNull();
    }

    private HttpRequestMessage CreateSignedRequest(
        string path,
        object body,
        string operation,
        IDictionary<string, object>? extraClaims = null)
    {
        DateTime now = DateTime.UtcNow;
        Dictionary<string, object> claims = new(StringComparer.Ordinal)
        {
            [EventStoreWorkloadAuthenticationDefaults.CallerClaimType] = "eventstore",
            [EventStoreWorkloadAuthenticationDefaults.OperationClaimType] = new[] { operation },
            [RouteCatalogSurfacePolicy.ClaimType] = "service",
        };
        if (extraClaims is not null)
        {
            foreach ((string key, object value) in extraClaims)
            {
                claims[key] = value;
            }
        }

        string assertion = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = AppId,
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddMinutes(2),
            Claims = claims,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_signingKey)),
                SecurityAlgorithms.HmacSha256),
        });

        CommittedRouteCatalogSnapshot catalog = Factory.Services.GetRequiredService<ResolutionRouteCatalog>().Snapshot;
        HttpRequestMessage request = new(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add(DaprAppChannelToken.HeaderName, ChannelToken);
        request.Headers.Add(EventStoreWorkloadAuthenticationDefaults.AssertionHeaderName, assertion);
        request.Headers.Add(RouteCatalogInvocationHandler.RootHeader, catalog.RootDigest);
        request.Headers.Add(RouteCatalogInvocationHandler.EpochHeader, catalog.Epoch.ToString(CultureInfo.InvariantCulture));
        return request;
    }
}
