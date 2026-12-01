// <copyright file="ConversationReadApiTest.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Security.Claims;
using System.Text;
using System.Text.Json;

using Hexalith.Conversations.Contracts.Governance;
using Hexalith.Conversations.Contracts.Identifiers;
using Hexalith.Conversations.Contracts.Participants;
using Hexalith.Conversations.Contracts.Projections;
using Hexalith.Conversations.Contracts.Queries;
using Hexalith.Conversations.Contracts.TrustStates;
using Hexalith.Conversations.Contracts.Versioning;
using Hexalith.Conversations.Server.Api;
using Hexalith.Conversations.Server.Projections;
using Hexalith.Conversations.Server.Queries;
using Hexalith.Conversations.Server.TenantAccess;
using Hexalith.EventStore.Client.Queries;
using Hexalith.Conversations.Server.Tests.Projections;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;

namespace Hexalith.Conversations.Server.Tests.Api;

public sealed class ConversationReadApiTest
{
    private static readonly TenantId Tenant = new("tenant-001");
    private static readonly TenantId OtherTenant = new("tenant-002");
    private static readonly ConversationId Conversation = new("conversation-001");
    private static readonly PartyId Actor = new("party-actor");
    private static readonly PartyId Participant = new("party-participant");
    private static readonly ProjectId Project = new("project-001");
    private static readonly FolderId Folder = new("folder-001");
    private static readonly BusinessReference Business = new("crm", "case-123");
    private static readonly DateTimeOffset Now = new(2026, 5, 22, 5, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ReadRoutesShouldRequireAuthorization()
    {
        using WebApplication app = BuildApp(AllowedAccess(), new FakeProjectionReadStore());

        RouteEndpoint detail = FindEndpoint(app, "/api/v1/conversations/{conversationId}");
        RouteEndpoint citation = FindEndpoint(app, "/api/v1/conversations/{conversationId}/citations/{evidenceEntryId}");
        RouteEndpoint temporal = FindEndpoint(app, "/api/v1/conversations/{conversationId}/temporal");
        RouteEndpoint audit = FindEndpoint(app, "/api/v1/conversations/{conversationId}/audit-records/{auditEvidenceHandle}");
        RouteEndpoint list = FindEndpoint(app, "/api/v1/conversations/");

        detail.Metadata.GetMetadata<IAuthorizeData>().ShouldNotBeNull();
        citation.Metadata.GetMetadata<IAuthorizeData>().ShouldNotBeNull();
        temporal.Metadata.GetMetadata<IAuthorizeData>().ShouldNotBeNull();
        audit.Metadata.GetMetadata<IAuthorizeData>().ShouldNotBeNull();
        list.Metadata.GetMetadata<IAuthorizeData>().ShouldNotBeNull();
        detail.RoutePattern.RawText.ShouldBe("/api/v1/conversations/{conversationId}");
        citation.RoutePattern.RawText.ShouldBe("/api/v1/conversations/{conversationId}/citations/{evidenceEntryId}");
        temporal.RoutePattern.RawText.ShouldBe("/api/v1/conversations/{conversationId}/temporal");
        audit.RoutePattern.RawText.ShouldBe("/api/v1/conversations/{conversationId}/audit-records/{auditEvidenceHandle}");
        list.RoutePattern.RawText.ShouldBe("/api/v1/conversations/");
    }

    [Fact]
    public void ReadRoutesShouldExposeOnlyGetMethodsAndNoMutationRoutes()
    {
        using WebApplication app = BuildApp(AllowedAccess(), new FakeProjectionReadStore());

        RouteEndpoint[] endpoints = ((IEndpointRouteBuilder)app)
            .DataSources
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText?.StartsWith("/api/v1/conversations", StringComparison.Ordinal) == true)
            .ToArray();

        endpoints.Length.ShouldBe(5);
        foreach (RouteEndpoint endpoint in endpoints)
        {
            HttpMethodMetadata methods = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!;
            methods.HttpMethods.ShouldBe([HttpMethods.Get], ignoreOrder: false);
            string route = endpoint.RoutePattern.RawText ?? string.Empty;
            route.ShouldNotContain("commands", Case.Insensitive);
            route.ShouldNotContain("retention", Case.Insensitive);
            route.ShouldNotContain("redact", Case.Insensitive);
            route.ShouldNotContain("sensitive", Case.Insensitive);
        }
    }

    [Fact]
    public async Task DetailRequestMissingTenantClaimShouldReturnHiddenShapeWithoutProjectionRead()
    {
        FakeTenantAccessService access = AllowedAccess();
        FakeProjectionReadStore store = new();
        using WebApplication app = BuildApp(access, store);

        ApiResponse response = await InvokeAsync(app, "/api/v1/conversations/{conversationId}",
            routeValues: new Dictionary<string, object?> { ["conversationId"] = "conversation-001" },
            user: AuthenticatedUserWithoutTenant());

        response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        response.Body.ShouldContain("\"freshnessState\":\"Forbidden\"");
        response.Body.ShouldNotContain("conversation-001", Case.Insensitive);
        access.Calls.ShouldBe(0);
        store.DetailReads.ShouldBe(0);
    }

    [Fact]
    public async Task DetailRequestMalformedConversationIdShouldReturnHiddenShapeWithoutProjectionRead()
    {
        FakeTenantAccessService access = AllowedAccess();
        FakeProjectionReadStore store = new()
        {
            Models = ProjectedModels(Tenant, Conversation),
        };
        using WebApplication app = BuildApp(access, store);

        ApiResponse response = await InvokeAsync(app, "/api/v1/conversations/{conversationId}",
            routeValues: new Dictionary<string, object?> { ["conversationId"] = "   " },
            user: AuthenticatedUser());

        response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        response.Body.ShouldContain("\"freshnessState\":\"Forbidden\"");
        response.Body.ShouldNotContain("conversation-001", Case.Insensitive);
        access.Calls.ShouldBe(0);
        store.DetailReads.ShouldBe(0);
    }

    [Fact]
    public async Task DetailRequestShouldBindTenantAndCallerOnlyFromTrustedClaims()
    {
        FakeTenantAccessService access = AllowedAccess();
        FakeProjectionReadStore store = new()
        {
            Models = ProjectedModels(Tenant, Conversation),
        };
        using WebApplication app = BuildApp(access, store);

        ApiResponse response = await InvokeAsync(app, "/api/v1/conversations/{conversationId}",
            routeValues: new Dictionary<string, object?> { ["conversationId"] = Conversation.Value },
            queryString: "?tenantId=tenant-evil&callerPrincipalId=caller-evil&user=caller-evil&role=admin&commandPermission=conversations.governance",
            user: AuthenticatedUser());

        response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        access.Calls.ShouldBe(2);
        access.LastTrustedTenantId.ShouldBe(Tenant);
        access.LastRouteTenantId.ShouldBe(Tenant);
        access.LastProjectionTenantId.ShouldBe(Tenant);
        access.LastCallerPrincipalId.ShouldBe("caller-001");
        response.Body.ShouldNotContain("tenant-evil", Case.Insensitive);
        response.Body.ShouldNotContain("caller-evil", Case.Insensitive);
        response.Body.ShouldNotContain("commandPermission", Case.Insensitive);
    }

    [Theory]
    [InlineData("?nativeMembershipOnly=invalid")]
    [InlineData("?advisoryMetadataOnly=")]
    [InlineData("?nativeMembershipOnly=true&nativeMembershipOnly=false")]
    [InlineData("?advisoryMetadataOnly=true&advisoryMetadataOnly=true")]
    [InlineData("?nativeMembershipOnly=true&advisoryMetadataOnly=true")]
    public async Task InvalidBoundedDetailSelectorsShouldStopBeforeReading(string query)
    {
        FakeTenantAccessService access = AllowedAccess();
        FakeProjectionReadStore store = new() { Models = ProjectedModels(Tenant, Conversation) };
        using WebApplication app = BuildApp(access, store);

        ApiResponse response = await InvokeAsync(app, "/api/v1/conversations/{conversationId}",
            new Dictionary<string, object?> { ["conversationId"] = Conversation.Value }, query, AuthenticatedUser());

        response.StatusCode.ShouldBe(StatusCodes.Status503ServiceUnavailable);
        JsonSerializer.Deserialize<ConversationDetailResult>(response.Body, JsonSerializerOptions.Web)
            .ShouldBe(ConversationDetailResult.Unavailable(SchemaVersion.Current));
        access.Calls.ShouldBe(0);
        store.DetailReads.ShouldBe(0);
    }

    [Theory]
    [InlineData("matching")]
    [InlineData("sub-only")]
    [InlineData("caller-header-only")]
    [InlineData("different-tenant-header")]
    [InlineData("repeated-caller-header")]
    [InlineData("different-tenant-claim")]
    [InlineData("different-caller-claim")]
    public async Task BoundedDetailShouldCheckClaimAliasesAndScopeHeadersBeforeReading(string scenario)
    {
        FakeTenantAccessService access = AllowedAccess();
        FakeProjectionReadStore store = new() { Models = ProjectedModels(Tenant, Conversation) };
        using WebApplication app = BuildApp(access, store);
        ClaimsPrincipal user = AuthenticatedUser();
        ClaimsIdentity identity = (ClaimsIdentity)user.Identity!;
        if (scenario is "sub-only" or "caller-header-only")
        {
            identity.RemoveClaim(identity.FindFirst(ClaimTypes.NameIdentifier)!);
        }

        identity.AddClaim(new Claim("tenant_id", scenario == "different-tenant-claim" ? OtherTenant.Value : Tenant.Value));
        if (scenario != "caller-header-only")
        {
            identity.AddClaim(new Claim("sub", scenario == "different-caller-claim" ? "caller-other" : "caller-001"));
        }

        var headers = new Dictionary<string, StringValues>
        {
            ["X-Tenant-Id"] = scenario == "different-tenant-header" ? OtherTenant.Value : Tenant.Value,
        };
        if (scenario != "sub-only")
        {
            headers["X-Caller-Principal-Id"] = scenario == "repeated-caller-header"
                ? new StringValues(["caller-001", "caller-001"])
                : "caller-001";
        }

        ApiResponse response = await InvokeAsync(app, "/api/v1/conversations/{conversationId}",
            new Dictionary<string, object?> { ["conversationId"] = Conversation.Value }, "?nativeMembershipOnly=True&advisoryMetadataOnly=false", user, headers);

        var detail = JsonSerializer.Deserialize<ConversationDetailResult>(response.Body, JsonSerializerOptions.Web).ShouldNotBeNull();
        if (scenario is "matching" or "sub-only")
        {
            response.StatusCode.ShouldBe(StatusCodes.Status200OK);
            detail.ReadPurpose.ShouldBe(GetConversationQuery.NativeMembershipPurpose);
            detail.Details.ShouldNotBeNull().Messages.ShouldBeEmpty();
            store.DetailReads.ShouldBe(1);
            access.Calls.ShouldBe(2);
            access.LastCallerPrincipalId.ShouldBe("caller-001");
        }
        else
        {
            response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
            detail.ShouldBe(ConversationDetailResult.Hidden(SchemaVersion.Current));
            access.Calls.ShouldBe(0);
            store.DetailReads.ShouldBe(0);
        }
    }

    [Fact]
    public async Task DetailRequestShouldIgnoreClientSuppliedCommandMetadata()
    {
        FakeProjectionReadStore store = new()
        {
            Models = ProjectedModels(Tenant, Conversation),
        };
        using WebApplication app = BuildApp(AllowedAccess(), store);

        ApiResponse response = await InvokeAsync(app, "/api/v1/conversations/{conversationId}",
            routeValues: new Dictionary<string, object?> { ["conversationId"] = Conversation.Value },
            queryString: "?actionName=redact-message-content&availabilityState=Current&requiredPermission=conversations.admin&actionClassification=client-side-optional",
            user: AuthenticatedUser());

        response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        using JsonDocument document = JsonDocument.Parse(response.Body);
        JsonElement commands = document.RootElement
            .GetProperty("details")
            .GetProperty("trustPosture")
            .GetProperty("commandEligibility");
        commands.GetArrayLength().ShouldBe(1);
        JsonElement command = commands[0];
        command.GetProperty("actionName").GetString().ShouldBe("read-governed-record");
        command.GetProperty("availabilityState").GetString().ShouldBe("Unavailable");
        command.GetProperty("requiredPermission").GetString().ShouldBe("conversations.read");
        command.GetProperty("actionClassification").GetString().ShouldBe("read-only");
        command.GetProperty("requiresFreshServerRecheck").GetBoolean().ShouldBeTrue();
        response.Body.ShouldNotContain("conversations.admin", Case.Insensitive);
        response.Body.ShouldNotContain("client-side-optional", Case.Insensitive);
    }

    [Fact]
    public async Task DetailRequestHandlerFailureShouldReturnUnavailableShape()
    {
        using WebApplication app = BuildApp(new ThrowingTenantAccessService(), new FakeProjectionReadStore());

        ApiResponse response = await InvokeAsync(app, "/api/v1/conversations/{conversationId}",
            routeValues: new Dictionary<string, object?> { ["conversationId"] = "conversation-001" },
            user: AuthenticatedUser());

        response.StatusCode.ShouldBe(StatusCodes.Status503ServiceUnavailable);
        response.Body.ShouldContain("\"freshnessState\":\"Unavailable\"");
        response.Body.ShouldNotContain("tenant-001", Case.Insensitive);
        response.Body.ShouldNotContain("conversation-001", Case.Insensitive);
    }

    [Fact]
    public async Task DetailRequestShouldReturnGovernedTrustPostureAndEvidenceEntries()
    {
        FakeProjectionReadStore store = new()
        {
            Models = ProjectedModels(Tenant, Conversation),
        };
        using WebApplication app = BuildApp(AllowedAccess(), store);

        ApiResponse response = await InvokeAsync(app, "/api/v1/conversations/{conversationId}",
            routeValues: new Dictionary<string, object?> { ["conversationId"] = Conversation.Value },
            user: AuthenticatedUser());

        response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        response.Body.ShouldContain("\"trustPosture\"");
        response.Body.ShouldContain("\"evidenceEntries\"");
        response.Body.ShouldContain("\"commandEligibility\"");
        response.Body.ShouldContain("\"availabilityState\":\"Unavailable\"");
        response.Body.ShouldContain("\"kind\":\"Message\"");
        response.Body.ShouldNotContain("EventStore", Case.Insensitive);
        response.Body.ShouldNotContain("providerSessionReference", Case.Insensitive);
        response.Body.ShouldNotContain("transcript", Case.Insensitive);
        store.DetailReads.ShouldBe(1);
    }

    [Fact]
    public async Task AuditRecordRequestShouldBindTrustedClaimsAndReturnSafeDetails()
    {
        FakeTenantAccessService access = AllowedAccess();
        FakeProjectionReadStore store = new()
        {
            Models = ProjectedModelsWithAuditRecord(Tenant, Conversation),
        };
        using WebApplication app = BuildApp(access, store);

        ApiResponse response = await InvokeAsync(app, "/api/v1/conversations/{conversationId}/audit-records/{auditEvidenceHandle}",
            routeValues: new Dictionary<string, object?>
            {
                ["conversationId"] = Conversation.Value,
                ["auditEvidenceHandle"] = "audit-evidence-001",
            },
            queryString: "?tenantId=tenant-evil&callerPrincipalId=caller-evil&action=Exported",
            user: AuthenticatedUser());

        response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        response.Body.ShouldContain("\"actionClass\":\"Allowed\"");
        response.Body.ShouldContain("\"policyBasis\":\"retention-policy-standard\"");
        response.Body.ShouldContain("\"auditEvidence\"");
        response.Body.ShouldNotContain("tenant-evil", Case.Insensitive);
        response.Body.ShouldNotContain("caller-evil", Case.Insensitive);
        response.Body.ShouldNotContain("storage", Case.Insensitive);
        response.Body.ShouldNotContain("EventStore", Case.Insensitive);
        access.Calls.ShouldBe(1);
        access.LastTrustedTenantId.ShouldBe(Tenant);
        access.LastCallerPrincipalId.ShouldBe("caller-001");
        store.DetailReads.ShouldBe(1);
    }

    [Fact]
    public async Task CitationRequestShouldBindTrustedClaimsAndReturnSafeCopiedText()
    {
        FakeTenantAccessService access = AllowedAccess();
        FakeProjectionReadStore store = new()
        {
            Models = ProjectedModels(Tenant, Conversation),
        };
        using WebApplication app = BuildApp(access, store);

        ApiResponse response = await InvokeAsync(app, "/api/v1/conversations/{conversationId}/citations/{evidenceEntryId}",
            routeValues: new Dictionary<string, object?>
            {
                ["conversationId"] = Conversation.Value,
                ["evidenceEntryId"] = "message:message-001",
            },
            queryString: "?tenantId=tenant-evil&callerPrincipalId=caller-evil&permission=admin",
            user: AuthenticatedUser());

        response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        response.Body.ShouldContain("\"citation\"");
        response.Body.ShouldContain("\"safeCopiedText\"");
        response.Body.ShouldContain("\"temporalCursor\"");
        response.Body.ShouldNotContain("Hello from the adopter.", Case.Insensitive);
        response.Body.ShouldNotContain("tenant-evil", Case.Insensitive);
        response.Body.ShouldNotContain("caller-evil", Case.Insensitive);
        response.Body.ShouldNotContain("permission", Case.Insensitive);
        access.LastTrustedTenantId.ShouldBe(Tenant);
        access.LastCallerPrincipalId.ShouldBe("caller-001");
        store.DetailReads.ShouldBe(1);
    }

    [Fact]
    public async Task CitationMalformedTargetShouldReturnHiddenShapeWithoutProjectionRead()
    {
        FakeTenantAccessService access = AllowedAccess();
        FakeProjectionReadStore store = new()
        {
            Models = ProjectedModels(Tenant, Conversation),
        };
        using WebApplication app = BuildApp(access, store);

        ApiResponse response = await InvokeAsync(app, "/api/v1/conversations/{conversationId}/citations/{evidenceEntryId}",
            routeValues: new Dictionary<string, object?>
            {
                ["conversationId"] = Conversation.Value,
                ["evidenceEntryId"] = "bad target",
            },
            user: AuthenticatedUser());

        response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        response.Body.ShouldContain("\"freshnessState\":\"Forbidden\"");
        response.Body.ShouldNotContain("message-001", Case.Insensitive);
        access.Calls.ShouldBe(0);
        store.DetailReads.ShouldBe(0);
    }

    [Fact]
    public async Task CitationPermissionDowngradeShouldClearClipboardAndLinkMetadata()
    {
        FakeTenantAccessService access = AllowedAccess();
        FakeProjectionReadStore store = new()
        {
            Models = ProjectedModels(Tenant, Conversation),
        };
        using WebApplication app = BuildApp(access, store);
        Dictionary<string, object?> routeValues = new()
        {
            ["conversationId"] = Conversation.Value,
            ["evidenceEntryId"] = "message:message-001",
        };

        ApiResponse visible = await InvokeAsync(app, "/api/v1/conversations/{conversationId}/citations/{evidenceEntryId}",
            routeValues: routeValues,
            user: AuthenticatedUser());
        access.SetDecision(ConversationTenantAccessDecision.Denied(
            ConversationTenantAccessRequirement.Read,
            Tenant,
            "caller-001",
            ConversationTenantAccessDenialReason.MissingMember));

        ApiResponse denied = await InvokeAsync(app, "/api/v1/conversations/{conversationId}/citations/{evidenceEntryId}",
            routeValues: routeValues,
            user: AuthenticatedUser());

        visible.StatusCode.ShouldBe(StatusCodes.Status200OK);
        visible.Body.ShouldContain("\"safeCopiedText\"");
        visible.Body.ShouldContain("\"temporalCursor\"");
        denied.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        denied.Body.ShouldContain("\"freshnessState\":\"Forbidden\"");
        denied.Body.ShouldNotContain("\"safeCopiedText\"", Case.Insensitive);
        denied.Body.ShouldNotContain("\"temporalCursor\"", Case.Insensitive);
        denied.Body.ShouldNotContain("message-001", Case.Insensitive);
        store.DetailReads.ShouldBe(1);
    }

    [Fact]
    public async Task TemporalMalformedCursorShouldReturnHiddenShapeWithoutProjectionRead()
    {
        FakeTenantAccessService access = AllowedAccess();
        FakeProjectionReadStore store = new()
        {
            Models = ProjectedModels(Tenant, Conversation),
        };
        using WebApplication app = BuildApp(access, store);

        ApiResponse response = await InvokeAsync(app, "/api/v1/conversations/{conversationId}/temporal",
            routeValues: new Dictionary<string, object?> { ["conversationId"] = Conversation.Value },
            queryString: "?cursor=raw-stream-position",
            user: AuthenticatedUser());
        ApiResponse malformedProjection = await InvokeAsync(app, "/api/v1/conversations/{conversationId}/temporal",
            routeValues: new Dictionary<string, object?> { ["conversationId"] = Conversation.Value },
            queryString: "?cursor=temporal:v1:pos:0000000002:projection:not-a-number",
            user: AuthenticatedUser());

        response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        response.Body.ShouldContain("\"freshnessState\":\"Forbidden\"");
        response.Body.ShouldNotContain("conversation-001", Case.Insensitive);
        response.Body.ShouldNotContain("raw-stream-position", Case.Insensitive);
        malformedProjection.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        malformedProjection.Body.ShouldContain("\"freshnessState\":\"Forbidden\"");
        malformedProjection.Body.ShouldNotContain("not-a-number", Case.Insensitive);
        access.Calls.ShouldBe(0);
        store.DetailReads.ShouldBe(0);
    }

    [Fact]
    public async Task TemporalBarePositionCursorShouldReturnHiddenShapeWithoutProjectionRead()
    {
        FakeTenantAccessService access = AllowedAccess();
        FakeProjectionReadStore store = new()
        {
            Models = ProjectedModels(Tenant, Conversation),
        };
        using WebApplication app = BuildApp(access, store);

        ApiResponse response = await InvokeAsync(app, "/api/v1/conversations/{conversationId}/temporal",
            routeValues: new Dictionary<string, object?> { ["conversationId"] = Conversation.Value },
            queryString: "?cursor=temporal:v1:pos:0000000001",
            user: AuthenticatedUser());

        response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        response.Body.ShouldContain("\"freshnessState\":\"Forbidden\"");
        response.Body.ShouldNotContain("temporal:v1:pos:0000000001", Case.Insensitive);
        access.Calls.ShouldBe(0);
        store.DetailReads.ShouldBe(0);
    }

    [Fact]
    public async Task AuditRecordMalformedHandleShouldReturnHiddenShape()
    {
        FakeTenantAccessService access = AllowedAccess();
        FakeProjectionReadStore store = new()
        {
            Models = ProjectedModelsWithAuditRecord(Tenant, Conversation),
        };
        using WebApplication app = BuildApp(access, store);

        ApiResponse response = await InvokeAsync(app, "/api/v1/conversations/{conversationId}/audit-records/{auditEvidenceHandle}",
            routeValues: new Dictionary<string, object?>
            {
                ["conversationId"] = Conversation.Value,
                ["auditEvidenceHandle"] = "bad handle",
            },
            user: AuthenticatedUser());

        response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        response.Body.ShouldContain("\"freshnessState\":\"Forbidden\"");
        response.Body.ShouldNotContain("conversation-001", Case.Insensitive);
        store.DetailReads.ShouldBe(0);
    }

    [Fact]
    public async Task AuditRecordMissingTenantClaimShouldReturnHiddenShapeWithoutProjectionRead()
    {
        FakeTenantAccessService access = AllowedAccess();
        FakeProjectionReadStore store = new()
        {
            Models = ProjectedModelsWithAuditRecord(Tenant, Conversation),
        };
        using WebApplication app = BuildApp(access, store);

        ApiResponse response = await InvokeAsync(app, "/api/v1/conversations/{conversationId}/audit-records/{auditEvidenceHandle}",
            routeValues: new Dictionary<string, object?>
            {
                ["conversationId"] = Conversation.Value,
                ["auditEvidenceHandle"] = "audit-evidence-001",
            },
            user: AuthenticatedUserWithoutTenant());

        response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        response.Body.ShouldContain("\"freshnessState\":\"Forbidden\"");
        response.Body.ShouldNotContain("conversation-001", Case.Insensitive);
        response.Body.ShouldNotContain("audit-evidence-001", Case.Insensitive);
        access.Calls.ShouldBe(0);
        store.DetailReads.ShouldBe(0);
    }

    [Fact]
    public async Task AuditRecordStoreFailureShouldReturnUnavailableShapeWithoutRawTerms()
    {
        FakeTenantAccessService access = AllowedAccess();
        FakeProjectionReadStore store = new()
        {
            ReadException = new UnauthorizedAccessException("raw audit backend path"),
        };
        using WebApplication app = BuildApp(access, store);

        ApiResponse response = await InvokeAsync(app, "/api/v1/conversations/{conversationId}/audit-records/{auditEvidenceHandle}",
            routeValues: new Dictionary<string, object?>
            {
                ["conversationId"] = Conversation.Value,
                ["auditEvidenceHandle"] = "audit-evidence-001",
            },
            user: AuthenticatedUser());

        response.StatusCode.ShouldBe(StatusCodes.Status503ServiceUnavailable);
        response.Body.ShouldContain("\"freshnessState\":\"Unavailable\"");
        response.Body.ShouldNotContain("raw", Case.Insensitive);
        response.Body.ShouldNotContain("backend", Case.Insensitive);
        response.Body.ShouldNotContain("conversation-001", Case.Insensitive);
        access.Calls.ShouldBe(1);
        store.DetailReads.ShouldBe(1);
    }

    [Fact]
    public async Task AuditRecordPermissionDowngradeShouldClearProtectedDetail()
    {
        FakeTenantAccessService access = AllowedAccess();
        FakeProjectionReadStore store = new()
        {
            Models = ProjectedModelsWithAuditRecord(Tenant, Conversation),
        };
        using WebApplication app = BuildApp(access, store);
        Dictionary<string, object?> routeValues = new()
        {
            ["conversationId"] = Conversation.Value,
            ["auditEvidenceHandle"] = "audit-evidence-001",
        };

        ApiResponse visible = await InvokeAsync(app, "/api/v1/conversations/{conversationId}/audit-records/{auditEvidenceHandle}",
            routeValues: routeValues,
            user: AuthenticatedUser());
        access.SetDecision(ConversationTenantAccessDecision.Denied(
            ConversationTenantAccessRequirement.Read,
            Tenant,
            "caller-001",
            ConversationTenantAccessDenialReason.MissingMember));

        ApiResponse denied = await InvokeAsync(app, "/api/v1/conversations/{conversationId}/audit-records/{auditEvidenceHandle}",
            routeValues: routeValues,
            user: AuthenticatedUser());

        visible.StatusCode.ShouldBe(StatusCodes.Status200OK);
        visible.Body.ShouldContain("\"policyBasis\":\"retention-policy-standard\"");
        denied.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        denied.Body.ShouldContain("\"freshnessState\":\"Forbidden\"");
        denied.Body.ShouldNotContain("retention-policy-standard", Case.Insensitive);
        denied.Body.ShouldNotContain("audit-evidence-001", Case.Insensitive);
        denied.Body.ShouldNotContain("\"auditEvidence\"", Case.Insensitive);
        store.DetailReads.ShouldBe(1);
    }

    [Fact]
    public async Task ListRequestWithIncompleteBusinessFilterShouldReturnHiddenShapeWithoutProjectionRead()
    {
        FakeTenantAccessService access = AllowedAccess();
        FakeProjectionReadStore store = new()
        {
            Summaries = [Summary(Tenant, new ConversationId("conversation-match"), Business, Project, Folder, Participant)],
        };
        using WebApplication app = BuildApp(access, store);

        ApiResponse response = await InvokeAsync(app, "/api/v1/conversations/",
            queryString: "?businessSystem=crm",
            user: AuthenticatedUser());

        response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        response.Body.ShouldContain("\"freshnessState\":\"Forbidden\"");
        response.Body.ShouldContain("\"conversations\":[]");
        access.Calls.ShouldBe(0);
        store.ListReads.ShouldBe(0);
    }

    [Fact]
    public async Task ListRequestShouldBindFilterAndPageParameters()
    {
        FakeProjectionReadStore store = new()
        {
            Summaries =
            [
                Summary(Tenant, new ConversationId("conversation-match"), Business, Project, Folder, Participant),
                Summary(Tenant, new ConversationId("conversation-business-miss"), new BusinessReference("crm", "case-999"), Project, Folder, Participant),
                Summary(OtherTenant, new ConversationId("conversation-cross-tenant"), Business, Project, Folder, Participant),
            ],
        };
        using WebApplication app = BuildApp(AllowedAccess(), store);

        ApiResponse response = await InvokeAsync(app, "/api/v1/conversations/",
            queryString: "?businessSystem=crm&businessValue=case-123&projectId=project-001&folderId=folder-001&lifecycleState=Open&participantPartyId=party-participant&pageSize=1",
            user: AuthenticatedUser());

        response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        using JsonDocument document = JsonDocument.Parse(response.Body);
        JsonElement conversations = document.RootElement.GetProperty("conversations");
        conversations.GetArrayLength().ShouldBe(1);
        conversations[0].GetProperty("conversationId").GetString().ShouldBe("conv:conversation-match");
        document.RootElement.GetProperty("page").GetProperty("returnedCount").GetInt32().ShouldBe(1);
        response.Body.ShouldNotContain("conversation-business-miss", Case.Insensitive);
        response.Body.ShouldNotContain("conversation-cross-tenant", Case.Insensitive);
    }

    [Fact]
    public async Task ListRequestShouldBindStory31TrustFilterParameters()
    {
        FakeProjectionReadStore store = new()
        {
            Summaries =
            [
                Summary(
                    Tenant,
                    new ConversationId("conversation-match"),
                    Business,
                    Project,
                    Folder,
                    Participant,
                    TrustPreview(
                        ProjectionTrustState.Redacted,
                        ProjectionTrustState.Stale,
                        ConversationAuditReadinessState.Ready,
                        ConversationVerificationState.Verified),
                    ProjectionTrustState.Stale,
                    ProjectionFreshnessReasonCode.StaleThresholdExceeded),
                Summary(
                    Tenant,
                    new ConversationId("conversation-miss"),
                    Business,
                    Project,
                    Folder,
                    Participant,
                    TrustPreview(
                        ProjectionTrustState.Current,
                        ProjectionTrustState.Current,
                        ConversationAuditReadinessState.Incomplete,
                        ConversationVerificationState.Unverified)),
            ],
        };
        using WebApplication app = BuildApp(AllowedAccess(), store);

        ApiResponse response = await InvokeAsync(app, "/api/v1/conversations/",
            queryString: "?redactionState=Redacted&freshnessState=Stale&auditReadiness=Ready&verificationState=Verified",
            user: AuthenticatedUser());

        response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        using JsonDocument document = JsonDocument.Parse(response.Body);
        JsonElement conversations = document.RootElement.GetProperty("conversations");
        conversations.GetArrayLength().ShouldBe(1);
        conversations[0].GetProperty("conversationId").GetString().ShouldBe("conv:conversation-match");
        conversations[0].GetProperty("searchTrustPreview").GetProperty("redactionState").GetString().ShouldBe("Redacted");
        response.Body.ShouldNotContain("conversation-miss", Case.Insensitive);
        response.Body.ShouldNotContain("autocomplete", Case.Insensitive);
        response.Body.ShouldNotContain("recentSearch", Case.Insensitive);
        response.Body.ShouldNotContain("facet", Case.Insensitive);
    }

    [Theory]
    [InlineData("?projectedAtFrom=not-a-date")]
    [InlineData("?redactionState=TranscriptText")]
    [InlineData("?freshnessState=Maybe")]
    [InlineData("?auditReadiness=almost-ready")]
    [InlineData("?verificationState=maybe")]
    [InlineData("?pageSize=not-a-number")]
    public async Task ListRequestWithMalformedStory31FilterShouldReturnHiddenShapeWithoutProjectionRead(string queryString)
    {
        FakeTenantAccessService access = AllowedAccess();
        FakeProjectionReadStore store = new()
        {
            Summaries = [Summary(Tenant, new ConversationId("conversation-match"), Business, Project, Folder, Participant)],
        };
        using WebApplication app = BuildApp(access, store);

        ApiResponse response = await InvokeAsync(app, "/api/v1/conversations/",
            queryString: queryString,
            user: AuthenticatedUser());

        response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        response.Body.ShouldContain("\"freshnessState\":\"Forbidden\"");
        response.Body.ShouldContain("\"conversations\":[]");
        access.Calls.ShouldBe(0);
        store.ListReads.ShouldBe(0);
    }

    /// <summary>
    /// Story 16.2 / AD-7 over HTTP: a missing index and a contradictory index answer 503, while a rebuilding index
    /// answers 200 with its proven rows and a non-current freshness.
    /// </summary>
    /// <param name="state">The tenant index state the read store reports.</param>
    /// <param name="statusCode">The expected HTTP status.</param>
    /// <param name="freshness">The expected public freshness state.</param>
    /// <param name="reason">The expected public reason code.</param>
    /// <param name="rows">The expected number of returned conversations.</param>
    /// <returns>A task.</returns>
    [Theory]
    [InlineData("missing", StatusCodes.Status503ServiceUnavailable, "Unavailable", "unavailable", 0)]
    [InlineData("contradictory", StatusCodes.Status503ServiceUnavailable, "Unavailable", "metadata_contradictory", 0)]
    [InlineData("rebuilding", StatusCodes.Status200OK, "Rebuilding", "rebuilding", 1)]
    public async Task ListRequestShouldMapTenantIndexStatesToHttpStatus(string state, int statusCode, string freshness, string reason, int rows)
    {
        FakeProjectionReadStore store = new()
        {
            Summaries = [Summary(Tenant, Conversation, Business, Project, Folder, Participant)],
            ReadState = state switch
            {
                "missing" => ConversationProjectionIndexReadState.Missing,
                "rebuilding" => ConversationProjectionIndexReadState.Rebuilding,
                _ => ConversationProjectionIndexReadState.Ready,
            },
            ListException = state == "contradictory" ? new ConversationProjectionConsistencyException() : null,
        };
        using WebApplication app = BuildApp(AllowedAccess(), store);

        ApiResponse response = await InvokeAsync(app, "/api/v1/conversations/", user: AuthenticatedUser());

        response.StatusCode.ShouldBe(statusCode);
        using JsonDocument document = JsonDocument.Parse(response.Body);
        document.RootElement.GetProperty("freshnessState").GetString().ShouldBe(freshness);
        ProjectionFreshnessReasonCode.Parse(document.RootElement.GetProperty("reasonCode").GetString()!)
            .ShouldBe(ProjectionFreshnessReasonCode.Parse(reason));
        document.RootElement.GetProperty("conversations").GetArrayLength().ShouldBe(rows);
        store.ListReads.ShouldBe(1);
    }

    public static IEnumerable<object[]> AllReadRoutesScopeHeaderCases()
    {
        string[] routes = ["detail", "citation", "temporal", "audit", "list"];
        string[] headerScenarios =
        [
            "omitted",
            "matching",
            "matching-tenant-only",
            "matching-caller-only",
            "mismatched-tenant",
            "mismatched-caller",
            "mismatched-tenant-only",
            "mismatched-caller-only",
            "empty-tenant",
            "whitespace-caller",
            "case-mismatched-tenant",
            "case-mismatched-caller",
            "comma-joined-tenant",
            "comma-joined-caller",
            "repeated-identical-tenant",
            "repeated-differing-tenant",
            "repeated-identical-caller",
            "repeated-differing-caller",
        ];

        foreach (string route in routes)
        {
            foreach (string scenario in headerScenarios)
            {
                yield return [route, scenario];
            }
        }
    }

    [Theory]
    [MemberData(nameof(AllReadRoutesScopeHeaderCases))]
    public async Task AllReadRoutesShouldEnforceOptionalScopeHeadersConsistentlyBeforeReading(
        string route,
        string scenario)
    {
        FakeTenantAccessService access = AllowedAccess();
        FakeProjectionReadStore store = new()
        {
            Models = route == "audit"
                ? ProjectedModelsWithAuditRecord(Tenant, Conversation)
                : ProjectedModels(Tenant, Conversation),
            Summaries = [Summary(Tenant, Conversation, Business, Project, Folder, Participant)],
        };
        using WebApplication app = BuildApp(access, store);

        Dictionary<string, StringValues>? headers = BuildScopeHeaderScenario(scenario);
        bool allowed = scenario is "omitted" or "matching" or "matching-tenant-only" or "matching-caller-only";

        (string routePattern, IReadOnlyDictionary<string, object?>? routeValues, string? queryString) = route switch
        {
            "detail" => (
                "/api/v1/conversations/{conversationId}",
                new Dictionary<string, object?> { ["conversationId"] = Conversation.Value },
                null),
            "citation" => (
                "/api/v1/conversations/{conversationId}/citations/{evidenceEntryId}",
                new Dictionary<string, object?>
                {
                    ["conversationId"] = Conversation.Value,
                    ["evidenceEntryId"] = "message:message-001",
                },
                null),
            "temporal" => (
                "/api/v1/conversations/{conversationId}/temporal",
                new Dictionary<string, object?> { ["conversationId"] = Conversation.Value },
                "?cursor=temporal:v1:pos:0000000001:projection:1"),
            "audit" => (
                "/api/v1/conversations/{conversationId}/audit-records/{auditEvidenceHandle}",
                new Dictionary<string, object?>
                {
                    ["conversationId"] = Conversation.Value,
                    ["auditEvidenceHandle"] = "audit-evidence-001",
                },
                null),
            "list" => (
                "/api/v1/conversations/",
                null,
                null),
            _ => throw new ArgumentOutOfRangeException(nameof(route)),
        };

        ApiResponse response = await InvokeAsync(
            app,
            routePattern,
            routeValues: routeValues,
            queryString: queryString,
            user: AuthenticatedUser(),
            headers: headers);

        if (allowed)
        {
            access.Calls.ShouldBeGreaterThan(0);
            if (route == "list")
            {
                response.StatusCode.ShouldBe(StatusCodes.Status200OK);
                store.ListReads.ShouldBe(1);
                var list = JsonSerializer.Deserialize<ConversationListResult>(response.Body, JsonSerializerOptions.Web).ShouldNotBeNull();
                list.Conversations.ShouldHaveSingleItem().ConversationId.ShouldBe(Conversation);
            }
            else if (route == "temporal")
            {
                response.StatusCode.ShouldBe(StatusCodes.Status503ServiceUnavailable);
                store.DetailReads.ShouldBe(1);
            }
            else
            {
                response.StatusCode.ShouldBe(StatusCodes.Status200OK);
                store.DetailReads.ShouldBe(1);
            }

            return;
        }

        access.Calls.ShouldBe(0);
        store.DetailReads.ShouldBe(0);
        store.ListReads.ShouldBe(0);
        response.Body.ShouldNotContain(Tenant.Value, Case.Insensitive);
        response.Body.ShouldNotContain(OtherTenant.Value, Case.Insensitive);
        response.Body.ShouldNotContain(Conversation.Value, Case.Insensitive);
        response.Body.ShouldNotContain("Case 123", Case.Insensitive);
        response.Body.ShouldNotContain("Hello from the adopter.", Case.Insensitive);
        response.Body.ShouldNotContain("audit-evidence-001", Case.Insensitive);
        response.Body.ShouldNotContain("retention-policy-standard", Case.Insensitive);
        response.Body.ShouldNotContain("message-001", Case.Insensitive);

        switch (route)
        {
            case "detail":
                response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
                JsonSerializer.Deserialize<ConversationDetailResult>(response.Body, JsonSerializerOptions.Web)
                    .ShouldBe(ConversationDetailResult.Hidden(SchemaVersion.Current));
                break;
            case "citation":
                response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
                JsonSerializer.Deserialize<ConversationCitationResult>(response.Body, JsonSerializerOptions.Web)
                    .ShouldBe(ConversationCitationResult.Hidden(SchemaVersion.Current));
                break;
            case "temporal":
                response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
                JsonSerializer.Deserialize<ConversationTemporalDetailResult>(response.Body, JsonSerializerOptions.Web)
                    .ShouldBe(ConversationTemporalDetailResult.Hidden(SchemaVersion.Current));
                break;
            case "audit":
                response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
                JsonSerializer.Deserialize<ConversationAuditRecordResult>(response.Body, JsonSerializerOptions.Web)
                    .ShouldBe(ConversationAuditRecordResult.Hidden(SchemaVersion.Current));
                break;
            case "list":
                response.StatusCode.ShouldBe(StatusCodes.Status200OK);
                ConversationListResult hiddenList = JsonSerializer.Deserialize<ConversationListResult>(response.Body, JsonSerializerOptions.Web)
                    .ShouldNotBeNull();
                ConversationListResult expectedHidden = ConversationListResult.Hidden(SchemaVersion.Current);
                hiddenList.SchemaVersion.ShouldBe(expectedHidden.SchemaVersion);
                hiddenList.FreshnessState.ShouldBe(expectedHidden.FreshnessState);
                hiddenList.ReasonCode.ShouldBe(expectedHidden.ReasonCode);
                hiddenList.Conversations.ShouldBeEmpty();
                hiddenList.Page.ShouldBe(expectedHidden.Page);
                hiddenList.SafeNextAction.ShouldBe(expectedHidden.SafeNextAction);
                break;
        }
    }

    private static Dictionary<string, StringValues>? BuildScopeHeaderScenario(string scenario)
        => scenario switch
        {
            "omitted" => null,
            "matching" => new Dictionary<string, StringValues>
            {
                ["X-Tenant-Id"] = Tenant.Value,
                ["X-Caller-Principal-Id"] = "caller-001",
            },
            "matching-tenant-only" => new Dictionary<string, StringValues>
            {
                ["X-Tenant-Id"] = Tenant.Value,
            },
            "matching-caller-only" => new Dictionary<string, StringValues>
            {
                ["X-Caller-Principal-Id"] = "caller-001",
            },
            "mismatched-tenant" => new Dictionary<string, StringValues>
            {
                ["X-Tenant-Id"] = OtherTenant.Value,
                ["X-Caller-Principal-Id"] = "caller-001",
            },
            "mismatched-caller" => new Dictionary<string, StringValues>
            {
                ["X-Tenant-Id"] = Tenant.Value,
                ["X-Caller-Principal-Id"] = "caller-other",
            },
            "mismatched-tenant-only" => new Dictionary<string, StringValues>
            {
                ["X-Tenant-Id"] = OtherTenant.Value,
            },
            "mismatched-caller-only" => new Dictionary<string, StringValues>
            {
                ["X-Caller-Principal-Id"] = "caller-other",
            },
            "empty-tenant" => new Dictionary<string, StringValues>
            {
                ["X-Tenant-Id"] = string.Empty,
                ["X-Caller-Principal-Id"] = "caller-001",
            },
            "whitespace-caller" => new Dictionary<string, StringValues>
            {
                ["X-Tenant-Id"] = Tenant.Value,
                ["X-Caller-Principal-Id"] = "   ",
            },
            "case-mismatched-tenant" => new Dictionary<string, StringValues>
            {
                ["X-Tenant-Id"] = Tenant.Value.ToUpperInvariant(),
                ["X-Caller-Principal-Id"] = "caller-001",
            },
            "case-mismatched-caller" => new Dictionary<string, StringValues>
            {
                ["X-Tenant-Id"] = Tenant.Value,
                ["X-Caller-Principal-Id"] = "CALLER-001",
            },
            "comma-joined-tenant" => new Dictionary<string, StringValues>
            {
                ["X-Tenant-Id"] = $"{Tenant.Value}, {Tenant.Value}",
                ["X-Caller-Principal-Id"] = "caller-001",
            },
            "comma-joined-caller" => new Dictionary<string, StringValues>
            {
                ["X-Tenant-Id"] = Tenant.Value,
                ["X-Caller-Principal-Id"] = "caller-001, caller-001",
            },
            "repeated-identical-tenant" => new Dictionary<string, StringValues>
            {
                ["X-Tenant-Id"] = new StringValues([Tenant.Value, Tenant.Value]),
                ["X-Caller-Principal-Id"] = "caller-001",
            },
            "repeated-differing-tenant" => new Dictionary<string, StringValues>
            {
                ["X-Tenant-Id"] = new StringValues([Tenant.Value, OtherTenant.Value]),
                ["X-Caller-Principal-Id"] = "caller-001",
            },
            "repeated-identical-caller" => new Dictionary<string, StringValues>
            {
                ["X-Tenant-Id"] = Tenant.Value,
                ["X-Caller-Principal-Id"] = new StringValues(["caller-001", "caller-001"]),
            },
            "repeated-differing-caller" => new Dictionary<string, StringValues>
            {
                ["X-Tenant-Id"] = Tenant.Value,
                ["X-Caller-Principal-Id"] = new StringValues(["caller-001", "caller-other"]),
            },
            _ => throw new ArgumentOutOfRangeException(nameof(scenario)),
        };

    private static WebApplication BuildApp(IConversationTenantAccessService access, IConversationProjectionReadStore store)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Services.AddAuthorization();
        builder.Services.AddSingleton(access);
        builder.Services.AddSingleton(store);
        builder.Services.AddSingleton(new ConversationProjectionReadService(access, store));
        builder.Services.AddSingleton<IQueryCursorCodec>(CreateCodec());
        builder.Services.AddSingleton<ConversationQueryHandler>();

        WebApplication app = builder.Build();
        app.MapConversationReadApi();
        return app;
    }

    private static async Task<ApiResponse> InvokeAsync(
        WebApplication app,
        string routePattern,
        IReadOnlyDictionary<string, object?>? routeValues = null,
        string? queryString = null,
        ClaimsPrincipal? user = null,
        IReadOnlyDictionary<string, StringValues>? headers = null)
    {
        RouteEndpoint endpoint = FindEndpoint(app, routePattern);
        DefaultHttpContext context = new()
        {
            RequestServices = app.Services,
            User = user ?? new ClaimsPrincipal(new ClaimsIdentity()),
        };
        context.Request.Method = HttpMethods.Get;
        context.Request.QueryString = new QueryString(queryString ?? string.Empty);
        context.Response.Body = new MemoryStream();

        if (headers is not null)
        {
            foreach (var (name, value) in headers)
            {
                context.Request.Headers[name] = value;
            }
        }

        if (routeValues is not null)
        {
            foreach (KeyValuePair<string, object?> routeValue in routeValues)
            {
                context.Request.RouteValues[routeValue.Key] = routeValue.Value;
            }
        }

        await endpoint.RequestDelegate!(context).ConfigureAwait(false);
        context.Response.Body.Position = 0;
        using StreamReader reader = new(context.Response.Body, Encoding.UTF8);
        string body = await reader.ReadToEndAsync(TestContext.Current.CancellationToken).ConfigureAwait(false);
        return new ApiResponse(context.Response.StatusCode, body);
    }

    private static RouteEndpoint FindEndpoint(WebApplication app, string routePattern)
        => ((IEndpointRouteBuilder)app)
            .DataSources
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Single(e => string.Equals(e.RoutePattern.RawText, routePattern, StringComparison.Ordinal));

    private static ClaimsPrincipal AuthenticatedUser() => new(new ClaimsIdentity(
        [new Claim(ConversationReadApi.TenantIdClaimType, Tenant.Value), new Claim(ClaimTypes.NameIdentifier, "caller-001")],
        authenticationType: "Test"));

    private static ClaimsPrincipal AuthenticatedUserWithoutTenant() => new(new ClaimsIdentity(
        [new Claim(ClaimTypes.NameIdentifier, "caller-001")],
        authenticationType: "Test"));

    private static FakeTenantAccessService AllowedAccess()
        => new(ConversationTenantAccessDecision.Allowed(
            ConversationTenantAccessRequirement.Read,
            Tenant,
            "caller-001"));

    private static IQueryCursorCodec CreateCodec()
        => new QueryCursorCodec(
            new EphemeralDataProtectionProvider(),
            ConversationQueryServiceCollectionExtensions.CursorCodecPurpose);

    private static ConversationSummaryProjectionV1 Summary(
        TenantId tenantId,
        ConversationId conversationId,
        BusinessReference? business,
        ProjectId? project,
        FolderId? folder,
        PartyId participant,
        ConversationSearchTrustPreviewV1? trustPreview = null,
        ProjectionTrustState? freshnessState = null,
        ProjectionFreshnessReasonCode? reason = null)
        => new(
            SchemaVersion.Current,
            tenantId,
            conversationId,
            new ProjectionFreshnessV1(
                SchemaVersion.Current,
                "pos:0000000001",
                1,
                Now,
                Now.AddSeconds(1),
                TimeSpan.FromSeconds(1),
                IsStale: freshnessState == ProjectionTrustState.Stale,
                freshnessState ?? ProjectionTrustState.Current,
                reason ?? ProjectionFreshnessReasonCode.Current),
            "Open",
            "Case 123",
            business,
            project,
            folder,
            [participant],
            MessageCount: 1,
            FileReferenceCount: 0,
            SearchTrustPreview: trustPreview);

    private static ConversationSearchTrustPreviewV1 TrustPreview(
        ProjectionTrustState redactionState,
        ProjectionTrustState freshnessState,
        ConversationAuditReadinessState auditReadiness,
        ConversationVerificationState verificationState)
        => new(
            freshnessState,
            freshnessState == ProjectionTrustState.Current
                ? ProjectionFreshnessReasonCode.Current
                : ProjectionFreshnessReasonCode.StaleThresholdExceeded,
            redactionState,
            ProjectionTrustState.Current,
            ConversationCitationAvailability.Available,
            auditReadiness,
            verificationState,
            ConversationSearchMatchSource.TenantScope,
            "Visible through authorized tenant scope.");

    private static ConversationProjectedReadModels ProjectedModels(TenantId tenantId, ConversationId conversationId)
        => new(
            Summary(tenantId, conversationId, Business, Project, Folder, Participant),
            new ConversationDetailProjectionV1(
                SchemaVersion.Current,
                tenantId,
                conversationId,
                Freshness(),
                "Open",
                "Case 123",
                Business,
                Project,
                Folder,
                null,
                [new ConversationParticipantProjectionV1(Participant, ParticipantType.Human, ParticipantRole.Member)],
                [new ConversationTimelineMessageProjectionV1(new MessageId("message-001"), Actor, "Hello from the adopter.", Now)],
                [],
                TrustPosture: new ConversationEvidenceTrustPostureV1(
                    SchemaVersion.Current,
                    tenantId,
                    conversationId,
                    "pos:0000000001",
                    Freshness(),
                    ProjectionTrustState.Current,
                    ProjectionTrustState.Unavailable,
                    ConversationCitationAvailability.Available,
                    ConversationAuditReadinessState.Incomplete,
                    ConversationVerificationState.Unknown),
                EvidenceEntries:
                [
                    new ConversationEvidenceEntryV1(
                        "message:message-001",
                        "Message",
                        Actor,
                        Now,
                        ProjectionTrustState.Current,
                        ConversationCitationAvailability.Available,
                        ConversationAuditReadinessState.Incomplete,
                        ProjectionTrustState.Current,
                        MessageId: new MessageId("message-001"),
                        VisibleText: "Hello from the adopter."),
                ]));

    private static ConversationProjectedReadModels ProjectedModelsWithAuditRecord(TenantId tenantId, ConversationId conversationId)
        => new(
            Summary(tenantId, conversationId, Business, Project, Folder, Participant),
            new ConversationDetailProjectionV1(
                SchemaVersion.Current,
                tenantId,
                conversationId,
                Freshness(),
                "Open",
                "Case 123",
                Business,
                Project,
                Folder,
                null,
                [new ConversationParticipantProjectionV1(Participant, ParticipantType.Human, ParticipantRole.Member)],
                [new ConversationTimelineMessageProjectionV1(new MessageId("message-001"), Actor, "Hello from the adopter.", Now)],
                [],
                ActiveRetentionPolicy: new ConversationRetentionPolicyProjectionV1(
                    "retention-policy-standard",
                    "customer-request",
                    Actor,
                    Now,
                    new GovernanceAuditEvidenceReference(
                        new AuditEvidenceHandle("audit-evidence-001"),
                        "retention-policy-standard",
                        Now))));

    private static ProjectionFreshnessV1 Freshness()
        => new(
            SchemaVersion.Current,
            "pos:0000000001",
            1,
            Now,
            Now.AddSeconds(1),
            TimeSpan.FromSeconds(1),
            IsStale: false,
            ProjectionTrustState.Current,
            ProjectionFreshnessReasonCode.Current);

    private sealed record ApiResponse(int StatusCode, string Body);

    private sealed class FakeTenantAccessService(ConversationTenantAccessDecision decision) : IConversationTenantAccessService
    {
        private ConversationTenantAccessDecision _decision = decision;

        public int Calls { get; private set; }

        public string? LastCallerPrincipalId { get; private set; }

        public TenantId? LastProjectionTenantId { get; private set; }

        public TenantId? LastRouteTenantId { get; private set; }

        public TenantId? LastTrustedTenantId { get; private set; }

        public void SetDecision(ConversationTenantAccessDecision decision)
            => _decision = decision;

        public ValueTask<ConversationTenantAccessDecision> CheckAccessAsync(
            ConversationTenantAccessRequirement requirement,
            TenantId? trustedTenantId,
            string? callerPrincipalId,
            TenantId? routeTenantId = null,
            TenantId? commandTenantId = null,
            TenantId? aggregateTenantId = null,
            TenantId? projectionTenantId = null,
            TenantId? idempotencyTenantId = null,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            LastTrustedTenantId = trustedTenantId;
            LastCallerPrincipalId = callerPrincipalId;
            LastRouteTenantId = routeTenantId;
            LastProjectionTenantId = projectionTenantId;
            return ValueTask.FromResult(_decision);
        }
    }

    private sealed class ThrowingTenantAccessService : IConversationTenantAccessService
    {
        public ValueTask<ConversationTenantAccessDecision> CheckAccessAsync(
            ConversationTenantAccessRequirement requirement,
            TenantId? trustedTenantId,
            string? callerPrincipalId,
            TenantId? routeTenantId = null,
            TenantId? commandTenantId = null,
            TenantId? aggregateTenantId = null,
            TenantId? projectionTenantId = null,
            TenantId? idempotencyTenantId = null,
            CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Synthetic tenant projection outage.");
    }

    private sealed class FakeProjectionReadStore : IConversationProjectionReadStore
    {
        public IReadOnlyList<ConversationSummaryProjectionV1> Summaries { get; init; } = [];

        public ConversationProjectedReadModels? Models { get; init; }

        public Exception? ReadException { get; init; }

        public ConversationProjectionIndexReadState ReadState { get; init; } = ConversationProjectionIndexReadState.Ready;

        public Exception? ListException { get; init; }

        public int DetailReads { get; private set; }

        public int ListReads { get; private set; }

        public ValueTask<ConversationProjectedReadModels?> ReadAsync(
            TenantId tenantId,
            ConversationId conversationId,
            CancellationToken cancellationToken = default)
        {
            DetailReads++;
            if (ReadException is not null)
            {
                throw ReadException;
            }

            return ValueTask.FromResult(Models);
        }

        public ValueTask<IReadOnlySet<string>> ValidatePageAsync(
            TenantId tenantId,
            ConversationProjectionIndexSnapshot snapshot,
            IReadOnlyList<ConversationSummaryProjectionV1> page,
            CancellationToken cancellationToken = default)
            => ValueTask.FromResult(ProjectionIndexSnapshotTestExtensions.NoInconsistentRows());

        public ValueTask<ConversationProjectionIndexSnapshot> ListAsync(
            TenantId tenantId,
            CancellationToken cancellationToken = default)
        {
            ListReads++;
            if (ListException is not null)
            {
                throw ListException;
            }

            return ValueTask.FromResult(Summaries.ToConsistentSnapshot() with { ReadState = ReadState });
        }
    }
}
