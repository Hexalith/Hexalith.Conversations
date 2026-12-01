// <copyright file="ConversationClientTest.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

using Hexalith.Conversations.Client;
using Hexalith.Conversations.Contracts.Commands;
using Hexalith.Conversations.Contracts.Errors;
using Hexalith.Conversations.Contracts.Identifiers;
using Hexalith.Conversations.Contracts.Participants;
using Hexalith.Conversations.Contracts.Projections;
using Hexalith.Conversations.Contracts.Queries;
using Hexalith.Conversations.Contracts.Results;
using Hexalith.Conversations.Contracts.TrustStates;
using Hexalith.Conversations.Contracts.Versioning;

using Microsoft.Extensions.DependencyInjection;

using Shouldly;

using Xunit;

namespace Hexalith.Conversations.Client.Tests;

public sealed class ConversationClientTest
{
    private static readonly TenantId Tenant = new("tenant-001");
    private static readonly ConversationId Conversation = new("conversation-001");
    private static readonly PartyId Actor = new("party-actor");
    private static readonly MessageId Message = new("message-001");
    private static readonly DateTimeOffset Now = new(2026, 5, 22, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task CreateConversationShouldPostV1ContractBodyAndSafeHeaders()
    {
        using FakeHttpMessageHandler handler = new();
        ConversationCreatedResult response = CreatedResult(idempotencyKey: "idem-create-001");
        handler.EnqueueJson(HttpStatusCode.Created, response);
        ConversationClient client = CreateClient(handler);
        CreateConversationCommand command = CreateCommand(idempotencyKey: "idem-create-001");

        ConversationClientResult<ConversationCreatedResult> result = await client
            .CreateConversationAsync(command, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(response);
        handler.Requests.Count.ShouldBe(1);
        RecordedRequest request = handler.Requests.Single();
        request.Method.ShouldBe(HttpMethod.Post);
        request.PathAndQuery.ShouldBe("/api/v1/conversations");
        request.Header("X-Correlation-Id").ShouldBe("corr-001");
        request.Header("X-Causation-Id").ShouldBe("cause-001");
        request.Header("Idempotency-Key").ShouldBe("idem-create-001");
        request.Body.ShouldContain("\"schemaVersion\":1");
        request.Body.ShouldContain("\"tenantId\":\"tenant:tenant-001\"");
        request.Body.ShouldContain("\"actorPartyId\":\"party:party-actor\"");
        request.Body.ShouldContain("\"correlationId\":\"corr-001\"");
        request.Body.ShouldContain("\"idempotencyKey\":\"idem-create-001\"");
        request.Body.ShouldNotContain("EventStore", Case.Insensitive);
        request.Body.ShouldNotContain("stream", Case.Insensitive);
        request.PathAndQuery.ShouldNotContain("provider-session-001", Case.Insensitive);
    }

    [Fact]
    public async Task AppendMessageShouldPostV1ContractBodyWithoutProviderIdentityHeaders()
    {
        using FakeHttpMessageHandler handler = new();
        ConversationCommandAcceptedResult response = AcceptedResult(ConversationCommandType.AppendMessageCommand, "idem-append-001");
        handler.EnqueueJson(HttpStatusCode.Accepted, response);
        ConversationClient client = CreateClient(handler);
        AppendMessageCommand command = AppendCommand(idempotencyKey: "idem-append-001");

        ConversationClientResult<ConversationCommandAcceptedResult> result = await client
            .AppendMessageAsync(command, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(response);
        RecordedRequest request = handler.Requests.Single();
        request.Method.ShouldBe(HttpMethod.Post);
        request.PathAndQuery.ShouldBe("/api/v1/conversations/conversation-001/messages");
        request.Header("X-Correlation-Id").ShouldBe("corr-001");
        request.Header("Idempotency-Key").ShouldBe("idem-append-001");
        request.Body.ShouldContain("\"conversationId\":\"conv:conversation-001\"");
        request.Body.ShouldContain("\"messageId\":\"message:message-001\"");
        request.Body.ShouldContain("\"providerCorrelation\"");
        request.PathAndQuery.ShouldNotContain("provider-session-001", Case.Insensitive);
        request.Headers.Values.SelectMany(static values => values).ShouldNotContain("provider-session-001");
    }

    [Fact]
    public async Task ReassignProjectShouldPostV1ContractBodyAndSafeHeaders()
    {
        using FakeHttpMessageHandler handler = new();
        ConversationCommandAcceptedResult response = AcceptedResult(
            ConversationCommandType.ReassignConversationProjectCommand,
            "idem-project-001");
        handler.EnqueueJson(HttpStatusCode.Accepted, response);
        ConversationClient client = CreateClient(handler);
        ReassignConversationProjectCommand command = ProjectCommand(idempotencyKey: "idem-project-001");

        ConversationClientResult<ConversationCommandAcceptedResult> result = await client
            .ReassignConversationProjectAsync(command, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(response);
        RecordedRequest request = handler.Requests.Single();
        request.Method.ShouldBe(HttpMethod.Post);
        request.PathAndQuery.ShouldBe("/api/v1/conversations/conversation-001/project");
        request.Header("X-Correlation-Id").ShouldBe("corr-001");
        request.Header("Idempotency-Key").ShouldBe("idem-project-001");
        request.Body.ShouldContain("\"conversationId\":\"conv:conversation-001\"");
        request.Body.ShouldContain("\"operation\":\"Assign\"");
        request.Body.ShouldContain("\"projectId\":\"project:project-002\"");
        request.Body.ShouldNotContain("EventStore", Case.Insensitive);
        request.Body.ShouldNotContain("stream", Case.Insensitive);
    }

    [Fact]
    public async Task GetConversationShouldUseReadRouteAndPreserveCurrentFreshnessMetadata()
    {
        using FakeHttpMessageHandler handler = new();
        ConversationDetailResult response = ConversationDetailResult.Visible(
            SchemaVersion.Current,
            Details(ProjectionTrustState.Current, ProjectionFreshnessReasonCode.Current, isStale: false),
            "Timeline is current.");
        handler.EnqueueJson(HttpStatusCode.OK, response);
        ConversationClient client = CreateClient(handler);

        ConversationClientResult<ConversationDetailResult> result = await client
            .GetConversationAsync(Query(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();
        result.Value!.Details.ShouldNotBeNull();
        result.Value.Details.Freshness.AllowsTrustBearingDecision().ShouldBeTrue();
        result.Value.FreshnessState.ShouldBe(ProjectionTrustState.Current);
        result.Value.ReasonCode.ShouldBe(ProjectionFreshnessReasonCode.Current);
        result.Value.Details.Messages.ShouldBe(response.Details.ShouldNotBeNull().Messages);
        RecordedRequest request = handler.Requests.Single();
        request.Method.ShouldBe(HttpMethod.Get);
        request.PathAndQuery.ShouldBe("/api/v1/conversations/conversation-001");
        request.Header("X-Correlation-Id").ShouldBe("corr-001");
        request.Body.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetConversationShouldDeserializeNonSeekableHttpContent()
    {
        using FakeHttpMessageHandler handler = new();
        ConversationDetailResult response = ConversationDetailResult.Visible(
            SchemaVersion.Current,
            Details(ProjectionTrustState.Current, ProjectionFreshnessReasonCode.Current, isStale: false),
            "Timeline is current.");
        handler.EnqueueNonSeekableJson(HttpStatusCode.OK, response);
        ConversationClient client = CreateClient(handler);

        ConversationClientResult<ConversationDetailResult> result = await client
            .GetConversationAsync(Query(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();
        result.Value!.Details.ShouldNotBeNull();
        result.Value.Details.ConversationId.ShouldBe(Conversation);
    }

    [Theory]
    [InlineData("omitted", false)]
    [InlineData("null", false)]
    [InlineData("empty", true)]
    [InlineData("case-varied", true)]
    [InlineData("duplicated", false)]
    public async Task GetConversationShouldRequireAnExplicitFullTimeline(string timeline, bool accepted)
    {
        using FakeHttpMessageHandler handler = new();
        var response = ConversationDetailResult.Visible(SchemaVersion.Current,
            Details(ProjectionTrustState.Current, ProjectionFreshnessReasonCode.Current, isStale: false),
            "Timeline is current.");
        JsonNode body = JsonSerializer.SerializeToNode(response, JsonOptions).ShouldNotBeNull();
        JsonObject details = body["details"].ShouldNotBeNull().AsObject();
        if (timeline == "omitted")
        {
            details.Remove("messages").ShouldBeTrue();
        }
        else
        {
            details["messages"] = timeline == "null" ? null : new JsonArray();
        }

        if (timeline == "case-varied")
        {
            details.Remove("messages").ShouldBeTrue();
            details["Messages"] = new JsonArray();
        }
        else if (timeline == "duplicated")
        {
            details["Messages"] = null;
        }

        handler.EnqueueString(HttpStatusCode.OK, body.ToJsonString());

        var result = await CreateClient(handler).GetConversationAsync(Query(), TestContext.Current.CancellationToken);

        result.StatusCode.ShouldBe(HttpStatusCode.OK);
        result.IsSuccess.ShouldBe(accepted);
        if (accepted)
        {
            result.Value.ShouldNotBeNull().Details.ShouldNotBeNull().Messages.ShouldBeEmpty();
            result.Error.ShouldBeNull();
        }
        else
        {
            result.Value.ShouldBeNull();
            result.Error.ShouldNotBeNull().Errors.ShouldHaveSingleItem().Code.ShouldBe(ConversationErrorCode.CommandValidationFailed);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetConversationShouldRejectBoundedEvidenceForFullDetail(bool advisory)
    {
        using FakeHttpMessageHandler handler = new();
        string purpose = advisory ? ConversationResolutionScoringLabel.SupportedPurpose : GetConversationQuery.NativeMembershipPurpose;
        var response = ConversationDetailResult.Visible(SchemaVersion.Current, BoundedDetails(advisory), "Bounded detail is available.")
            with { ReadPurpose = purpose };
        handler.EnqueueJson(HttpStatusCode.OK, response);

        var result = await CreateClient(handler).GetConversationAsync(Query(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Value.ShouldBeNull();
        result.Error.ShouldNotBeNull().Errors.ShouldHaveSingleItem().Code.ShouldBe(ConversationErrorCode.CommandValidationFailed);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetConversationShouldAcceptMatchingBoundedDetail(bool advisory)
    {
        using FakeHttpMessageHandler handler = new();
        string purpose = advisory ? ConversationResolutionScoringLabel.SupportedPurpose : GetConversationQuery.NativeMembershipPurpose;
        var response = ConversationDetailResult.Visible(SchemaVersion.Current, BoundedDetails(advisory),
            "Bounded detail is available.") with { ReadPurpose = purpose };
        JsonNode body = JsonSerializer.SerializeToNode(response, JsonOptions).ShouldNotBeNull();
        body["details"].ShouldNotBeNull().AsObject().Remove("messages").ShouldBeTrue();
        handler.EnqueueString(HttpStatusCode.OK, body.ToJsonString());

        var result = await CreateClient(handler).GetConversationAsync(
            Query() with { NativeMembershipOnly = !advisory, AdvisoryMetadataOnly = advisory }, TestContext.Current.CancellationToken);

        var detail = result.Value.ShouldNotBeNull().Details.ShouldNotBeNull();
        result.Value.ReadPurpose.ShouldBe(purpose);
        detail.ProjectId.ShouldBe(new ProjectId("project-001"));
        detail.Label.ShouldBe(advisory ? "Case 123" : null);
        detail.Messages.ShouldBeEmpty();
        result.Value.FreshnessState.ShouldBe(advisory ? ProjectionTrustState.Stale : ProjectionTrustState.Current);
        result.Value.SafeNextAction.ShouldBe(advisory ? "Classified advisory evidence is available." : "Native membership evidence is available.");
        handler.Requests.Single().PathAndQuery.ShouldBe(
            $"/api/v1/conversations/conversation-001?{(advisory ? "advisoryMetadataOnly" : "nativeMembershipOnly")}=true");
    }

    [Theory]
    [InlineData("missing-purpose")]
    [InlineData("wrong-purpose")]
    [InlineData("rich-shape")]
    [InlineData("different-tenant")]
    [InlineData("different-conversation")]
    [InlineData("native-label")]
    [InlineData("unclassified-advisory-label")]
    [InlineData("rich-trust-posture")]
    [InlineData("visible-on-error-status")]
    [InlineData("stale-native-membership")]
    [InlineData("forbidden-advisory-detail")]
    public async Task GetConversationShouldRejectAnOwnerResponseOutsideTheRequestedBound(string mismatch)
    {
        bool advisory = mismatch is "unclassified-advisory-label" or "forbidden-advisory-detail";
        string? purpose = mismatch switch
        {
            "missing-purpose" => null,
            "wrong-purpose" => ConversationResolutionScoringLabel.SupportedPurpose,
            _ when advisory => ConversationResolutionScoringLabel.SupportedPurpose,
            _ => GetConversationQuery.NativeMembershipPurpose,
        };
        ConversationDetailsV1 detail = BoundedDetails(advisory);
        detail = mismatch switch
        {
            "rich-shape" => Details(ProjectionTrustState.Current, ProjectionFreshnessReasonCode.Current, isStale: false) with { Label = null },
            "different-tenant" => BoundedDetails(false, tenant: new TenantId("tenant-002")),
            "different-conversation" => BoundedDetails(false, conversation: new ConversationId("conversation-002")),
            "native-label" => detail with { Label = "Case 123" },
            "unclassified-advisory-label" => detail with { Label = new string('x', ConversationResolutionScoringLabel.MaximumLength + 1) },
            "rich-trust-posture" => BoundedDetails(false, withRichTrustPosture: true),
            "stale-native-membership" => BoundedDetails(false, freshness: Freshness(
                ProjectionTrustState.Stale, ProjectionFreshnessReasonCode.StaleThresholdExceeded, isStale: true)),
            "forbidden-advisory-detail" => BoundedDetails(true, freshness: Freshness(
                ProjectionTrustState.Forbidden, ProjectionFreshnessReasonCode.Forbidden, isStale: false)),
            _ => detail,
        };
        HttpStatusCode status = mismatch == "visible-on-error-status" ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK;
        using FakeHttpMessageHandler handler = new();
        handler.EnqueueJson(status, ConversationDetailResult.Visible(SchemaVersion.Current, detail,
            "Detail is available.") with { ReadPurpose = purpose });

        var result = await CreateClient(handler).GetConversationAsync(
            Query() with { NativeMembershipOnly = !advisory, AdvisoryMetadataOnly = advisory }, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Value.ShouldBeNull();
        result.StatusCode.ShouldBe(status);
        result.Error.ShouldNotBeNull().Errors.Single().Code.ShouldBe(ConversationErrorCode.CommandValidationFailed);
    }

    [Theory]
    [InlineData("hidden", HttpStatusCode.NotFound)]
    [InlineData("rebuilding", HttpStatusCode.NotFound)]
    [InlineData("unavailable", HttpStatusCode.ServiceUnavailable)]
    public async Task GetConversationShouldPreserveContentFreeBoundedOutcomes(string state, HttpStatusCode status)
    {
        using FakeHttpMessageHandler handler = new();
        ConversationDetailResult expected = state switch
        {
            "hidden" => ConversationDetailResult.Hidden(SchemaVersion.Current),
            "rebuilding" => new(SchemaVersion.Current, ProjectionTrustState.Rebuilding, ProjectionFreshnessReasonCode.GapDetected,
                null, "Retry after the read model finishes rebuilding."),
            _ => ConversationDetailResult.Unavailable(SchemaVersion.Current),
        };
        handler.EnqueueJson(status, new ConversationDetailResult(expected.SchemaVersion, expected.FreshnessState, expected.ReasonCode,
            null, "Owner supplied guidance."));

        var result = await CreateClient(handler).GetConversationAsync(
            Query() with { AdvisoryMetadataOnly = true }, TestContext.Current.CancellationToken);

        result.Value.ShouldBe(expected);
        result.StatusCode.ShouldBe(status);
    }

    [Fact]
    public async Task GetConversationShouldRejectInconsistentContentFreeResponse()
    {
        using FakeHttpMessageHandler handler = new();
        handler.EnqueueJson(HttpStatusCode.NotFound, new ConversationDetailResult(SchemaVersion.Current, ProjectionTrustState.Forbidden,
            ProjectionFreshnessReasonCode.Current, null, "Owner supplied guidance."));

        var result = await CreateClient(handler).GetConversationAsync(
            Query() with { NativeMembershipOnly = true }, TestContext.Current.CancellationToken);

        result.Value.ShouldBeNull();
        result.Error.ShouldNotBeNull();
        result.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ListConversationsShouldUseReadListRouteWithProjectFilterAndPaging()
    {
        using FakeHttpMessageHandler handler = new();
        ConversationListResult response = ListResult(continuationCursor: "next-cursor-001");
        handler.EnqueueJson(HttpStatusCode.OK, response);
        ConversationClient client = CreateClient(handler);
        ListConversationsQuery query = new(
            SchemaVersion.Current,
            Tenant,
            "caller-001",
            "corr-001",
            new ConversationListFilterV1(ProjectId: new ProjectId("project-001")),
            new ConversationPageRequest(10, "cursor-001"));

        ConversationClientResult<ConversationListResult> result = await client
            .ListConversationsAsync(query, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();
        result.Value!.FreshnessState.ShouldBe(response.FreshnessState);
        result.Value.Page.ShouldBe(response.Page);
        result.Value.Conversations.Single().ConversationId.ShouldBe(Conversation);
        RecordedRequest request = handler.Requests.Single();
        request.Method.ShouldBe(HttpMethod.Get);
        request.PathAndQuery.ShouldBe("/api/v1/conversations?projectId=project-001&pageSize=10&cursor=cursor-001");
        request.Header("X-Correlation-Id").ShouldBe("corr-001");
        request.Header("X-Tenant-Id").ShouldBe("tenant-001");
        request.Header("X-Caller-Principal-Id").ShouldBe("caller-001");
        request.Body.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Stale", "stale_threshold_exceeded", true, HttpStatusCode.OK)]
    [InlineData("Rebuilding", "rebuilding", false, HttpStatusCode.OK)]
    [InlineData("Unavailable", "unavailable", false, HttpStatusCode.ServiceUnavailable)]
    [InlineData("Forbidden", "forbidden", false, HttpStatusCode.NotFound)]
    public async Task GetConversationShouldNotConvertNonCurrentFreshnessIntoFreshTimeline(
        string stateValue,
        string reasonValue,
        bool isStale,
        HttpStatusCode statusCode)
    {
        ProjectionTrustState state = ProjectionTrustState.Parse(stateValue);
        ProjectionFreshnessReasonCode reason = ProjectionFreshnessReasonCode.Parse(reasonValue);
        ConversationDetailResult response = state == ProjectionTrustState.Forbidden
            ? ConversationDetailResult.Hidden(SchemaVersion.Current)
            : state == ProjectionTrustState.Unavailable
                ? ConversationDetailResult.Unavailable(SchemaVersion.Current)
                : ConversationDetailResult.Visible(
                    SchemaVersion.Current,
                    Details(state, reason, isStale),
                    "Timeline is not current.");
        using FakeHttpMessageHandler handler = new();
        handler.EnqueueJson(statusCode, response);
        ConversationClient client = CreateClient(handler);

        ConversationClientResult<ConversationDetailResult> result = await client
            .GetConversationAsync(Query(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();
        result.Value!.FreshnessState.ShouldBe(state);
        (result.Value.Details?.Freshness.AllowsTrustBearingDecision() ?? false).ShouldBeFalse();
    }

    [Fact]
    public async Task CommandsShouldReturnTypedErrorsForUnsupportedSchemaWithoutSendingRequest()
    {
        using FakeHttpMessageHandler handler = new();
        ConversationClient client = CreateClient(handler);
        CreateConversationCommand command = CreateCommand(schemaVersion: new SchemaVersion(99));

        ConversationClientResult<ConversationCreatedResult> result = await client
            .CreateConversationAsync(command, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.ShouldNotBeNull();
        result.Error!.Errors.Single().Code.ShouldBe(ConversationErrorCode.SchemaVersionUnsupported);
        result.Error.Errors.Single().Category.ShouldBe(ConversationErrorCategory.Versioning);
        result.Error.Errors.Single().ClientAction.ShouldBe(ConversationErrorClientAction.UseSupportedVersion);
        result.Error.Errors.Single().SafeMessage.ShouldBe("Use supported Conversations contract and client versions.");
        handler.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task CommandsShouldMapIdempotencyConflictAndDuplicateReplayAsTypedOutcomes()
    {
        using FakeHttpMessageHandler handler = new();
        ConversationCommandAcceptedResult replay = AcceptedResult(
            ConversationCommandType.AppendMessageCommand,
            "idem-append-001");
        handler.EnqueueJson(HttpStatusCode.OK, replay);
        handler.EnqueueJson(
            HttpStatusCode.Conflict,
            ErrorResult(
                ConversationErrorCode.IdempotencyConflict,
                ConversationErrorCategory.Conflict,
                retryable: false,
                "corr-001"));
        ConversationClient client = CreateClient(handler);

        ConversationClientResult<ConversationCommandAcceptedResult> duplicate = await client
            .AppendMessageAsync(AppendCommand(idempotencyKey: "idem-append-001"), TestContext.Current.CancellationToken);
        ConversationClientResult<ConversationCommandAcceptedResult> conflict = await client
            .AppendMessageAsync(AppendCommand(idempotencyKey: "idem-append-001", text: "changed payload"), TestContext.Current.CancellationToken);

        duplicate.IsSuccess.ShouldBeTrue();
        duplicate.Value.ShouldBe(replay);
        conflict.IsSuccess.ShouldBeFalse();
        conflict.Error.ShouldNotBeNull();
        conflict.Error!.Errors.Single().Code.ShouldBe(ConversationErrorCode.IdempotencyConflict);
        conflict.Error.Errors.Single().ClientAction.ShouldBe(ConversationErrorClientAction.UseNewIdempotencyKey);
        handler.Requests.Select(r => r.Header("Idempotency-Key")).ShouldBe(["idem-append-001", "idem-append-001"]);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, "idempotency_key_missing", "provide-idempotency-key")]
    [InlineData(HttpStatusCode.Conflict, "idempotency_outcome_unknown", null)]
    public async Task MutationErrorsShouldPreserveTheTypedBodyFromANonSeekableResponse(
        HttpStatusCode status, string code, string? action)
    {
        using FakeHttpMessageHandler handler = new();
        const string correlation = "wire-correlation";
        const string reconciliation = "Reconcile the original conversation and message before issuing another mutation.";
        ConversationError error = action is null
            ? new(SchemaVersion.Current, ConversationErrorCode.Parse(code), ConversationErrorCategory.Uncertainty,
                IsRetryable: false, correlation, SafeMessage: reconciliation)
            : ConversationErrorCatalog.CreateError(ConversationErrorCode.Parse(code), correlation);
        handler.EnqueueNonSeekableJson(status, new ConversationErrorResult([error]));
        ConversationClient client = CreateClient(handler);

        var result = await client.AppendMessageAsync(AppendCommand(), TestContext.Current.CancellationToken);

        result.StatusCode.ShouldBe(status);
        result.Value.ShouldBeNull();
        var actual = result.Error.ShouldNotBeNull().Errors.ShouldHaveSingleItem();
        actual.Code.ShouldBe(error.Code);
        actual.CorrelationId.ShouldBe(correlation);
        actual.IsRetryable.ShouldBeFalse();
        actual.ClientAction?.Value.ShouldBe(action);
        actual.SafeMessage.ShouldBe(error.SafeMessage);
    }

    [Fact]
    public async Task ReadErrorsShouldPreserveTypedErrorsFromANonSeekableResponse()
    {
        using FakeHttpMessageHandler handler = new();
        var error = ConversationErrorCatalog.CreateError(ConversationErrorCode.TenantProjectionStale, "wire-correlation");
        handler.EnqueueNonSeekableJson(HttpStatusCode.ServiceUnavailable, new ConversationErrorResult([error]));
        ConversationClient client = CreateClient(handler);

        var result = await client.GetConversationAsync(Query(), TestContext.Current.CancellationToken);

        result.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        result.Value.ShouldBeNull();
        result.Error.ShouldNotBeNull().Errors.ShouldHaveSingleItem().ShouldBe(error);
    }

    [Theory]
    [InlineData("create")]
    [InlineData("append")]
    [InlineData("append-replay")]
    [InlineData("reassign")]
    [InlineData("detail-full")]
    [InlineData("detail-native")]
    [InlineData("detail-advisory")]
    [InlineData("list")]
    public async Task AllOperationsShouldSucceedOverNonSeekableResponses(string operation)
    {
        using FakeHttpMessageHandler handler = new();
        ConversationClient client = CreateClient(handler);
        CancellationToken ct = TestContext.Current.CancellationToken;

        switch (operation)
        {
            case "create":
                {
                    ConversationCreatedResult expected = CreatedResult("idem-create-001");
                    handler.EnqueueNonSeekableJson(HttpStatusCode.Created, expected);
                    var result = await client.CreateConversationAsync(CreateCommand(), ct);
                    result.IsSuccess.ShouldBeTrue();
                    result.StatusCode.ShouldBe(HttpStatusCode.Created);
                    result.Value.ShouldBe(expected);
                    break;
                }

            case "append":
            case "append-replay":
                {
                    HttpStatusCode status = operation == "append" ? HttpStatusCode.Accepted : HttpStatusCode.OK;
                    ConversationCommandAcceptedResult expected = AcceptedResult(ConversationCommandType.AppendMessageCommand, "idem-append-001");
                    handler.EnqueueNonSeekableJson(status, expected);
                    var result = await client.AppendMessageAsync(AppendCommand(), ct);
                    result.IsSuccess.ShouldBeTrue();
                    result.StatusCode.ShouldBe(status);
                    result.Value.ShouldBe(expected);
                    break;
                }

            case "reassign":
                {
                    ConversationCommandAcceptedResult expected = AcceptedResult(ConversationCommandType.ReassignConversationProjectCommand, "idem-project-001");
                    handler.EnqueueNonSeekableJson(HttpStatusCode.Accepted, expected);
                    var result = await client.ReassignConversationProjectAsync(ProjectCommand(), ct);
                    result.IsSuccess.ShouldBeTrue();
                    result.StatusCode.ShouldBe(HttpStatusCode.Accepted);
                    result.Value.ShouldBe(expected);
                    break;
                }

            case "detail-full":
                {
                    ConversationDetailResult expected = ConversationDetailResult.Visible(
                        SchemaVersion.Current,
                        Details(ProjectionTrustState.Current, ProjectionFreshnessReasonCode.Current, isStale: false),
                        "Timeline is current.");
                    handler.EnqueueNonSeekableJson(HttpStatusCode.OK, expected);
                    var result = await client.GetConversationAsync(Query(), ct);
                    result.IsSuccess.ShouldBeTrue();
                    result.StatusCode.ShouldBe(HttpStatusCode.OK);
                    result.Value.ShouldNotBeNull().Details.ShouldNotBeNull().ConversationId.ShouldBe(Conversation);
                    JsonSerializer.Serialize(result.Value, JsonOptions).ShouldBe(JsonSerializer.Serialize(expected, JsonOptions));
                    break;
                }

            case "detail-native":
            case "detail-advisory":
                {
                    bool advisory = operation == "detail-advisory";
                    string purpose = advisory ? ConversationResolutionScoringLabel.SupportedPurpose : GetConversationQuery.NativeMembershipPurpose;
                    ConversationDetailResult expected = ConversationDetailResult.Visible(
                        SchemaVersion.Current,
                        BoundedDetails(advisory),
                        advisory ? "Classified advisory evidence is available." : "Native membership evidence is available.")
                        with { ReadPurpose = purpose };
                    handler.EnqueueNonSeekableJson(HttpStatusCode.OK, expected);
                    var result = await client.GetConversationAsync(
                        Query() with { NativeMembershipOnly = !advisory, AdvisoryMetadataOnly = advisory }, ct);
                    result.IsSuccess.ShouldBeTrue();
                    result.StatusCode.ShouldBe(HttpStatusCode.OK);
                    result.Value.ShouldNotBeNull().ReadPurpose.ShouldBe(purpose);
                    JsonSerializer.Serialize(result.Value, JsonOptions).ShouldBe(JsonSerializer.Serialize(expected, JsonOptions));
                    break;
                }

            case "list":
                {
                    ConversationListResult expected = ListResult(continuationCursor: "next-cursor-001");
                    handler.EnqueueNonSeekableJson(HttpStatusCode.OK, expected);
                    var result = await client.ListConversationsAsync(ListQuery(), ct);
                    result.IsSuccess.ShouldBeTrue();
                    result.StatusCode.ShouldBe(HttpStatusCode.OK);
                    result.Value.ShouldNotBeNull().Conversations.ShouldHaveSingleItem().ConversationId.ShouldBe(Conversation);
                    result.Value.Page.ShouldBe(expected.Page);
                    JsonSerializer.Serialize(result.Value, JsonOptions).ShouldBe(JsonSerializer.Serialize(expected, JsonOptions));
                    break;
                }
        }
    }

    [Theory]
    [InlineData("detail-full")]
    [InlineData("detail-native")]
    [InlineData("detail-advisory")]
    [InlineData("list")]
    public async Task ReadOperationsShouldPreserve503UnavailableDtoOverNonSeekableResponses(string operation)
    {
        using FakeHttpMessageHandler handler = new();
        ConversationClient client = CreateClient(handler);
        CancellationToken ct = TestContext.Current.CancellationToken;

        if (operation == "list")
        {
            ConversationListResult unavailable = ConversationListResult.Unavailable(SchemaVersion.Current);
            handler.EnqueueNonSeekableJson(HttpStatusCode.ServiceUnavailable, unavailable);

            var result = await client.ListConversationsAsync(ListQuery(), ct);

            result.IsSuccess.ShouldBeTrue();
            result.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
            result.Error.ShouldBeNull();
            result.Value.ShouldNotBeNull().FreshnessState.ShouldBe(ProjectionTrustState.Unavailable);
            result.Value.ReasonCode.ShouldBe(ProjectionFreshnessReasonCode.Unavailable);
            result.Value.Conversations.ShouldBeEmpty();
            JsonSerializer.Serialize(result.Value, JsonOptions).ShouldBe(JsonSerializer.Serialize(unavailable, JsonOptions));
            return;
        }

        ConversationDetailResult unavailableDetail = ConversationDetailResult.Unavailable(SchemaVersion.Current);
        handler.EnqueueNonSeekableJson(HttpStatusCode.ServiceUnavailable, unavailableDetail);
        GetConversationQuery query = operation switch
        {
            "detail-native" => Query() with { NativeMembershipOnly = true },
            "detail-advisory" => Query() with { AdvisoryMetadataOnly = true },
            _ => Query(),
        };

        var detailResult = await client.GetConversationAsync(query, ct);

        detailResult.IsSuccess.ShouldBeTrue();
        detailResult.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        detailResult.Error.ShouldBeNull();
        detailResult.Value.ShouldBe(unavailableDetail);
    }

    [Theory]
    [InlineData("create", HttpStatusCode.BadRequest, "idempotency_key_missing")]
    [InlineData("create", HttpStatusCode.Forbidden, "tenant_context_mismatch")]
    [InlineData("create", HttpStatusCode.Conflict, "idempotency_conflict")]
    [InlineData("create", HttpStatusCode.ServiceUnavailable, "participant_validation_unavailable")]
    [InlineData("append", HttpStatusCode.ServiceUnavailable, "idempotency_outcome_unknown")]
    [InlineData("reassign", HttpStatusCode.ServiceUnavailable, "participant_validation_unavailable")]
    [InlineData("detail-full", HttpStatusCode.ServiceUnavailable, "participant_validation_unavailable")]
    [InlineData("detail-native", HttpStatusCode.ServiceUnavailable, "tenant_projection_stale")]
    [InlineData("detail-advisory", HttpStatusCode.ServiceUnavailable, "participant_validation_unavailable")]
    [InlineData("list", HttpStatusCode.ServiceUnavailable, "participant_validation_unavailable")]
    [InlineData("list", HttpStatusCode.Forbidden, "tenant_isolation_violation")]
    public async Task AllOperationsShouldPreserveStructuredErrorsOverNonSeekableResponses(
        string operation,
        HttpStatusCode status,
        string codeValue)
    {
        using FakeHttpMessageHandler handler = new();
        ConversationError expected = ConversationErrorCatalog.CreateError(
            ConversationErrorCode.Parse(codeValue),
            "wire-correlation-999");
        handler.EnqueueNonSeekableJson(status, new ConversationErrorResult([expected]));
        ConversationClient client = CreateClient(handler);

        (bool isSuccess, HttpStatusCode? actualStatus, ConversationErrorResult? error) = await InvokeOperationAsync(client, operation);

        isSuccess.ShouldBeFalse();
        actualStatus.ShouldBe(status);
        ConversationError actual = error.ShouldNotBeNull().Errors.ShouldHaveSingleItem();
        actual.Code.ShouldBe(expected.Code);
        actual.Category.ShouldBe(expected.Category);
        actual.IsRetryable.ShouldBe(expected.IsRetryable);
        actual.ClientAction.ShouldBe(expected.ClientAction);
        actual.SafeMessage.ShouldBe(expected.SafeMessage);
        actual.CorrelationId.ShouldBe("wire-correlation-999");
    }

    [Theory]
    [InlineData("create", HttpStatusCode.Created)]
    [InlineData("create", HttpStatusCode.ServiceUnavailable)]
    [InlineData("append", HttpStatusCode.Accepted)]
    [InlineData("append", HttpStatusCode.ServiceUnavailable)]
    [InlineData("reassign", HttpStatusCode.Accepted)]
    [InlineData("reassign", HttpStatusCode.ServiceUnavailable)]
    [InlineData("detail-full", HttpStatusCode.OK)]
    [InlineData("detail-full", HttpStatusCode.ServiceUnavailable)]
    [InlineData("detail-native", HttpStatusCode.OK)]
    [InlineData("detail-native", HttpStatusCode.ServiceUnavailable)]
    [InlineData("detail-advisory", HttpStatusCode.OK)]
    [InlineData("detail-advisory", HttpStatusCode.ServiceUnavailable)]
    [InlineData("list", HttpStatusCode.OK)]
    [InlineData("list", HttpStatusCode.ServiceUnavailable)]
    public async Task AmbiguousBodiesMatchingBothPayloadAndErrorsShouldUseSafeFallback(
        string operation,
        HttpStatusCode status)
    {
        using FakeHttpMessageHandler handler = new();
        JsonObject payload = BuildValidPayloadNode(operation, status);
        ConversationError wireError = ConversationErrorCatalog.CreateError(
            ConversationErrorCode.ParticipantValidationUnavailable,
            "wire-error-corr");
        payload["errors"] = JsonSerializer.SerializeToNode(new[] { wireError }, JsonOptions);
        handler.EnqueueNonSeekableString(status, payload.ToJsonString());
        ConversationClient client = CreateClient(handler);

        (bool isSuccess, HttpStatusCode? actualStatus, ConversationErrorResult? error) = await InvokeOperationAsync(
            client,
            operation,
            correlationId: "store-private");

        isSuccess.ShouldBeFalse();
        actualStatus.ShouldBe(status);
        ConversationError actual = error.ShouldNotBeNull().Errors.ShouldHaveSingleItem();
        actual.Code.ShouldBe(status == HttpStatusCode.ServiceUnavailable
            ? ConversationErrorCode.IdempotencyOutcomeUnknown
            : ConversationErrorCode.CommandValidationFailed);
        actual.CorrelationId.ShouldNotBe("wire-error-corr");
        actual.CorrelationId.ShouldNotBe("store-private");
    }

    [Theory]
    [InlineData("empty", HttpStatusCode.ServiceUnavailable, "idempotency_outcome_unknown")]
    [InlineData("empty", HttpStatusCode.BadRequest, "command_validation_failed")]
    [InlineData("bad-json", HttpStatusCode.ServiceUnavailable, "idempotency_outcome_unknown")]
    [InlineData("empty-errors", HttpStatusCode.ServiceUnavailable, "idempotency_outcome_unknown")]
    [InlineData("missing-code", HttpStatusCode.ServiceUnavailable, "idempotency_outcome_unknown")]
    [InlineData("missing-category", HttpStatusCode.Conflict, "idempotency_conflict")]
    [InlineData("missing-schema-version", HttpStatusCode.Forbidden, "tenant_isolation_violation")]
    [InlineData("missing-is-retryable", HttpStatusCode.ServiceUnavailable, "idempotency_outcome_unknown")]
    [InlineData("string-is-retryable", HttpStatusCode.BadRequest, "command_validation_failed")]
    [InlineData("duplicate-errors", HttpStatusCode.ServiceUnavailable, "idempotency_outcome_unknown")]
    public async Task MalformedErrorResponsesShouldFallBackSafelyOverNonSeekableStreams(
        string variant,
        HttpStatusCode status,
        string expectedCode)
    {
        using FakeHttpMessageHandler handler = new();
        string wireJson = variant switch
        {
            "empty" => string.Empty,
            "bad-json" => "{invalid",
            "empty-errors" => """{"errors":[]}""",
            "missing-code" => """{"errors":[{"schemaVersion":1,"category":"validation","isRetryable":true,"correlationId":"wire-corr"}]}""",
            "missing-category" => """{"errors":[{"schemaVersion":1,"code":"idempotency_conflict","isRetryable":false,"correlationId":"wire-corr"}]}""",
            "missing-schema-version" => """{"errors":[{"code":"tenant_isolation_violation","category":"authorization","isRetryable":false,"correlationId":"wire-corr"}]}""",
            "missing-is-retryable" => """{"errors":[{"schemaVersion":1,"code":"participant_validation_unavailable","category":"validation","correlationId":"wire-corr"}]}""",
            "string-is-retryable" => """{"errors":[{"schemaVersion":1,"code":"idempotency_key_missing","category":"validation","isRetryable":"false","correlationId":"wire-corr"}]}""",
            "duplicate-errors" => """{"errors":[{"schemaVersion":1,"code":"participant_validation_unavailable","category":"validation","isRetryable":true,"correlationId":"wire-corr"}],"Errors":[]}""",
            _ => throw new ArgumentOutOfRangeException(nameof(variant)),
        };
        handler.EnqueueNonSeekableString(status, wireJson);
        ConversationClient client = CreateClient(handler);

        var result = await client.AppendMessageAsync(
            AppendCommand() with { Metadata = Metadata("idem-append-001", correlationId: "store-private") },
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.StatusCode.ShouldBe(status);
        result.Value.ShouldBeNull();
        ConversationError actual = result.Error.ShouldNotBeNull().Errors.ShouldHaveSingleItem();
        actual.Code.ShouldBe(ConversationErrorCode.Parse(expectedCode));
        actual.CorrelationId.ShouldNotBe("wire-corr");
        actual.CorrelationId.ShouldNotBe("store-private");
    }

    [Theory]
    [InlineData("missing-conversations", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("null-conversations", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("duplicate-conversations", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("mismatched-returned-count", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("missing-returned-count", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("unavailable-on-200", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("current-on-503", HttpStatusCode.ServiceUnavailable, "idempotency_outcome_unknown")]
    [InlineData("hidden-on-404", HttpStatusCode.NotFound, "aggregate_not_found")]
    [InlineData("detail-sent-to-list-200", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("detail-sent-to-list-503", HttpStatusCode.ServiceUnavailable, "idempotency_outcome_unknown")]
    public async Task MalformedOrCrossShapeListBodiesShouldFailSafelyOverNonSeekableStreams(
        string variant,
        HttpStatusCode status,
        string expectedCode)
    {
        using FakeHttpMessageHandler handler = new();
        string body = variant switch
        {
            "missing-conversations" => """{"schemaVersion":1,"freshnessState":"Current","reasonCode":"current","page":{"returnedCount":0},"safeNextAction":"Ready."}""",
            "null-conversations" => """{"schemaVersion":1,"freshnessState":"Current","reasonCode":"current","conversations":null,"page":{"returnedCount":0},"safeNextAction":"Ready."}""",
            "duplicate-conversations" => """{"schemaVersion":1,"freshnessState":"Current","reasonCode":"current","conversations":[],"Conversations":[],"page":{"returnedCount":0},"safeNextAction":"Ready."}""",
            "mismatched-returned-count" => """{"schemaVersion":1,"freshnessState":"Current","reasonCode":"current","conversations":[],"page":{"returnedCount":1},"safeNextAction":"Ready."}""",
            "missing-returned-count" => """{"schemaVersion":1,"freshnessState":"Current","reasonCode":"current","conversations":[],"page":{},"safeNextAction":"Ready."}""",
            "unavailable-on-200" => JsonSerializer.Serialize(ConversationListResult.Unavailable(SchemaVersion.Current), JsonOptions),
            "current-on-503" => JsonSerializer.Serialize(ListResult(), JsonOptions),
            "hidden-on-404" => JsonSerializer.Serialize(ConversationListResult.Hidden(SchemaVersion.Current), JsonOptions),
            "detail-sent-to-list-200" => JsonSerializer.Serialize(ConversationDetailResult.Visible(SchemaVersion.Current, Details(ProjectionTrustState.Current, ProjectionFreshnessReasonCode.Current, false), "Ready."), JsonOptions),
            "detail-sent-to-list-503" => JsonSerializer.Serialize(ConversationDetailResult.Unavailable(SchemaVersion.Current), JsonOptions),
            _ => throw new ArgumentOutOfRangeException(nameof(variant)),
        };
        handler.EnqueueNonSeekableString(status, body);

        var result = await CreateClient(handler).ListConversationsAsync(ListQuery(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.StatusCode.ShouldBe(status);
        result.Value.ShouldBeNull();
        result.Error.ShouldNotBeNull().Errors.ShouldHaveSingleItem().Code.ShouldBe(ConversationErrorCode.Parse(expectedCode));
    }

    [Theory]
    [InlineData("list-sent-to-detail-200", false, HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("list-sent-to-detail-503", false, HttpStatusCode.ServiceUnavailable, "idempotency_outcome_unknown")]
    [InlineData("list-sent-to-bounded-detail-200", true, HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("list-sent-to-bounded-detail-503", true, HttpStatusCode.ServiceUnavailable, "idempotency_outcome_unknown")]
    [InlineData("unavailable-on-200", false, HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("hidden-on-200", false, HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("visible-on-503", false, HttpStatusCode.ServiceUnavailable, "idempotency_outcome_unknown")]
    [InlineData("hidden-on-500", false, HttpStatusCode.InternalServerError, "idempotency_outcome_unknown")]
    [InlineData("duplicate-details", false, HttpStatusCode.NotFound, "aggregate_not_found")]
    public async Task MalformedOrCrossShapeDetailBodiesShouldFailSafelyOverNonSeekableStreams(
        string variant,
        bool bounded,
        HttpStatusCode status,
        string expectedCode)
    {
        using FakeHttpMessageHandler handler = new();
        string body = variant switch
        {
            "list-sent-to-detail-200" or "list-sent-to-bounded-detail-200" => JsonSerializer.Serialize(ListResult(), JsonOptions),
            "list-sent-to-detail-503" or "list-sent-to-bounded-detail-503" => JsonSerializer.Serialize(ConversationListResult.Unavailable(SchemaVersion.Current), JsonOptions),
            "unavailable-on-200" => JsonSerializer.Serialize(ConversationDetailResult.Unavailable(SchemaVersion.Current), JsonOptions),
            "hidden-on-200" or "hidden-on-500" => JsonSerializer.Serialize(ConversationDetailResult.Hidden(SchemaVersion.Current), JsonOptions),
            "visible-on-503" => JsonSerializer.Serialize(ConversationDetailResult.Visible(SchemaVersion.Current, Details(ProjectionTrustState.Current, ProjectionFreshnessReasonCode.Current, false), "Ready."), JsonOptions),
            "duplicate-details" => """{"schemaVersion":1,"freshnessState":"Forbidden","reasonCode":"forbidden","details":null,"Details":null,"safeNextAction":"Not available."}""",
            _ => throw new ArgumentOutOfRangeException(nameof(variant)),
        };
        handler.EnqueueNonSeekableString(status, body);
        GetConversationQuery query = bounded ? Query() with { NativeMembershipOnly = true } : Query();

        var result = await CreateClient(handler).GetConversationAsync(query, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.StatusCode.ShouldBe(status);
        result.Value.ShouldBeNull();
        result.Error.ShouldNotBeNull().Errors.ShouldHaveSingleItem().Code.ShouldBe(ConversationErrorCode.Parse(expectedCode));
    }

    [Theory]
    [InlineData("create", "missing-visibility")]
    [InlineData("create", "missing-visibility-state")]
    [InlineData("append", "missing-visibility")]
    [InlineData("append", "missing-visibility-state")]
    [InlineData("reassign", "missing-visibility")]
    [InlineData("reassign", "empty")]
    public async Task CommandResponsesMissingVisibilityOrBodyShouldFailValidationOverNonSeekableStreams(
        string operation,
        string variant)
    {
        using FakeHttpMessageHandler handler = new();
        HttpStatusCode status = operation == "create" ? HttpStatusCode.Created : HttpStatusCode.Accepted;
        string body;
        if (variant == "empty")
        {
            body = string.Empty;
        }
        else
        {
            JsonObject node = BuildValidPayloadNode(operation, status);
            if (variant == "missing-visibility")
            {
                node.Remove("visibility").ShouldBeTrue();
            }
            else
            {
                node["visibility"] = new JsonObject { ["guidance"] = "Read model is catching up." };
            }

            body = node.ToJsonString();
        }

        handler.EnqueueNonSeekableString(status, body);
        ConversationClient client = CreateClient(handler);

        (bool isSuccess, HttpStatusCode? actualStatus, ConversationErrorResult? error) = await InvokeOperationAsync(client, operation);

        isSuccess.ShouldBeFalse();
        actualStatus.ShouldBe(status);
        error.ShouldNotBeNull().Errors.ShouldHaveSingleItem().Code.ShouldBe(ConversationErrorCode.CommandValidationFailed);
    }

    [Theory]
    [InlineData("create", HttpStatusCode.ServiceUnavailable, "idempotency_outcome_unknown")]
    [InlineData("append", HttpStatusCode.Conflict, "idempotency_conflict")]
    [InlineData("reassign", HttpStatusCode.ServiceUnavailable, "idempotency_outcome_unknown")]
    public async Task Non2xxCommandPayloadWithoutErrorsShouldUseStatusFallbackAndPreserveSafeCorrelation(
        string operation,
        HttpStatusCode status,
        string expectedCode)
    {
        using FakeHttpMessageHandler handler = new();
        JsonObject payload = BuildValidPayloadNode(operation, HttpStatusCode.Accepted);
        handler.EnqueueNonSeekableString(status, payload.ToJsonString());

        (bool isSuccess, HttpStatusCode? actualStatus, ConversationErrorResult? error) = await InvokeOperationAsync(
            CreateClient(handler),
            operation,
            correlationId: "corr-safe-123");

        isSuccess.ShouldBeFalse();
        actualStatus.ShouldBe(status);
        ConversationError actual = error.ShouldNotBeNull().Errors.ShouldHaveSingleItem();
        actual.Code.ShouldBe(ConversationErrorCode.Parse(expectedCode));
        actual.CorrelationId.ShouldBe("corr-safe-123");
    }

    [Theory]
    [InlineData("detail-full")]
    [InlineData("list")]
    public async Task DualShapeWithNonMatchingStatusShouldFallBackInsteadOfReturningWireError(string operation)
    {
        using FakeHttpMessageHandler handler = new();
        JsonObject payload = BuildValidPayloadNode(operation, HttpStatusCode.OK);
        ConversationError wireError = ConversationErrorCatalog.CreateError(
            ConversationErrorCode.ParticipantValidationUnavailable,
            "wire-error-corr");
        payload["errors"] = JsonSerializer.SerializeToNode(new[] { wireError }, JsonOptions);
        handler.EnqueueNonSeekableString(HttpStatusCode.ServiceUnavailable, payload.ToJsonString());

        (bool isSuccess, HttpStatusCode? actualStatus, ConversationErrorResult? error) = await InvokeOperationAsync(
            CreateClient(handler),
            operation,
            correlationId: "corr-safe-123");

        isSuccess.ShouldBeFalse();
        actualStatus.ShouldBe(HttpStatusCode.ServiceUnavailable);
        ConversationError actual = error.ShouldNotBeNull().Errors.ShouldHaveSingleItem();
        actual.Code.ShouldBe(ConversationErrorCode.IdempotencyOutcomeUnknown);
        actual.CorrelationId.ShouldBe("corr-safe-123");
    }

    [Theory]
    [InlineData("create", "AppendMessageCommand")]
    [InlineData("append", "ReassignConversationProjectCommand")]
    [InlineData("reassign", "AppendMessageCommand")]
    public async Task CrossOperationCommandTypeShouldFailValidationOverNonSeekableStreams(
        string operation,
        string wrongCommandType)
    {
        using FakeHttpMessageHandler handler = new();
        HttpStatusCode status = operation == "create" ? HttpStatusCode.Created : HttpStatusCode.Accepted;
        JsonObject payload = BuildValidPayloadNode(operation, status);
        payload["commandType"] = wrongCommandType;
        handler.EnqueueNonSeekableString(status, payload.ToJsonString());

        (bool isSuccess, HttpStatusCode? actualStatus, ConversationErrorResult? error) = await InvokeOperationAsync(
            CreateClient(handler),
            operation,
            correlationId: "corr-safe-123");

        isSuccess.ShouldBeFalse();
        actualStatus.ShouldBe(status);
        ConversationError actual = error.ShouldNotBeNull().Errors.ShouldHaveSingleItem();
        actual.Code.ShouldBe(ConversationErrorCode.CommandValidationFailed);
        actual.CorrelationId.ShouldBe("corr-safe-123");
    }

    [Theory]
    [InlineData("create", "outer", HttpStatusCode.Created, "command_validation_failed")]
    [InlineData("append", "outer", HttpStatusCode.Accepted, "command_validation_failed")]
    [InlineData("reassign", "outer", HttpStatusCode.Accepted, "command_validation_failed")]
    [InlineData("detail-full", "outer", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("detail-full", "details", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("detail-full", "freshness", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("list", "outer", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("list", "summary", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("list", "summary-freshness", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("append", "error", HttpStatusCode.ServiceUnavailable, "idempotency_outcome_unknown")]
    public async Task UnsupportedSchemaVersionShouldBeRejectedOverNonSeekableStreams(
        string operation,
        string target,
        HttpStatusCode status,
        string expectedCode)
    {
        using FakeHttpMessageHandler handler = new();
        string wireJson;
        if (target == "error")
        {
            wireJson = """{"errors":[{"schemaVersion":2,"code":"participant_validation_unavailable","category":"validation","isRetryable":true,"correlationId":"wire-corr"}]}""";
        }
        else
        {
            JsonObject payload = BuildValidPayloadNode(operation, status);
            switch (target)
            {
                case "outer":
                    payload["schemaVersion"] = 2;
                    break;
                case "details":
                    payload["details"]!.AsObject()["schemaVersion"] = 2;
                    break;
                case "freshness":
                    payload["details"]!.AsObject()["freshness"]!.AsObject()["projectionContractSchemaVersion"] = 2;
                    break;
                case "summary":
                    payload["conversations"]!.AsArray()[0]!.AsObject()["schemaVersion"] = 2;
                    break;
                case "summary-freshness":
                    payload["conversations"]!.AsArray()[0]!.AsObject()["freshness"]!.AsObject()["projectionContractSchemaVersion"] = 2;
                    break;
            }

            wireJson = payload.ToJsonString();
        }

        handler.EnqueueNonSeekableString(status, wireJson);

        (bool isSuccess, HttpStatusCode? actualStatus, ConversationErrorResult? error) = await InvokeOperationAsync(
            CreateClient(handler),
            operation,
            correlationId: "corr-safe-123");

        isSuccess.ShouldBeFalse();
        actualStatus.ShouldBe(status);
        ConversationError actual = error.ShouldNotBeNull().Errors.ShouldHaveSingleItem();
        actual.Code.ShouldBe(ConversationErrorCode.Parse(expectedCode));
        actual.CorrelationId.ShouldBe("corr-safe-123");
    }

    [Theory]
    [InlineData("Forbidden", "forbidden")]
    [InlineData("Rebuilding", "rebuilding")]
    [InlineData("Rebuilding", "gap_detected")]
    public async Task FullDetailShouldAcceptValidContentFree404OutcomesOverNonSeekableStreams(
        string stateValue,
        string reasonValue)
    {
        using FakeHttpMessageHandler handler = new();
        ConversationDetailResult expected = new(
            SchemaVersion.Current,
            ProjectionTrustState.Parse(stateValue),
            ProjectionFreshnessReasonCode.Parse(reasonValue),
            null,
            "Not available.");
        handler.EnqueueNonSeekableJson(HttpStatusCode.NotFound, expected);

        var result = await CreateClient(handler).GetConversationAsync(Query(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        result.Value.ShouldBe(expected);
    }

    [Theory]
    [InlineData("404-forbidden-wrong-reason", HttpStatusCode.NotFound, "aggregate_not_found")]
    [InlineData("404-rebuilding-wrong-reason", HttpStatusCode.NotFound, "aggregate_not_found")]
    [InlineData("503-unavailable-wrong-reason", HttpStatusCode.ServiceUnavailable, "idempotency_outcome_unknown")]
    [InlineData("visible-mismatched-freshness", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("visible-unavailable", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("visible-forbidden", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("visible-reason-only-mismatch", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("duplicate-read-purpose", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("whitespace-lifecycle", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("null-lifecycle", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("wrong-tenant", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("wrong-conversation", HttpStatusCode.OK, "command_validation_failed")]
    public async Task FullDetailShouldRejectInconsistentReasonDuplicateKeysLifecycleAndScope(
        string variant,
        HttpStatusCode status,
        string expectedCode)
    {
        using FakeHttpMessageHandler handler = new();
        string body;
        if (variant is "404-forbidden-wrong-reason" or "404-rebuilding-wrong-reason" or "503-unavailable-wrong-reason")
        {
            ConversationDetailResult dto = variant switch
            {
                "404-forbidden-wrong-reason" => new(SchemaVersion.Current, ProjectionTrustState.Forbidden, ProjectionFreshnessReasonCode.Current, null, "Hidden."),
                "404-rebuilding-wrong-reason" => new(SchemaVersion.Current, ProjectionTrustState.Rebuilding, ProjectionFreshnessReasonCode.Current, null, "Rebuilding."),
                _ => new(SchemaVersion.Current, ProjectionTrustState.Unavailable, ProjectionFreshnessReasonCode.MetadataContradictory, null, "Unavailable."),
            };
            body = JsonSerializer.Serialize(dto, JsonOptions);
        }
        else if (variant == "duplicate-read-purpose")
        {
            JsonObject payload = BuildValidPayloadNode("detail-full", HttpStatusCode.OK);
            string baseJson = payload.ToJsonString();
            body = baseJson[..^1] + ",\"readPurpose\":\"native-membership\",\"ReadPurpose\":null}";
        }
        else
        {
            JsonObject payload = BuildValidPayloadNode("detail-full", HttpStatusCode.OK);
            switch (variant)
            {
                case "visible-mismatched-freshness":
                    payload["freshnessState"] = "Stale";
                    payload["reasonCode"] = "stale_threshold_exceeded";
                    break;
                case "visible-unavailable":
                    payload["freshnessState"] = "Unavailable";
                    payload["reasonCode"] = "unavailable";
                    payload["details"]!.AsObject()["freshness"]!.AsObject()["freshnessState"] = "Unavailable";
                    payload["details"]!.AsObject()["freshness"]!.AsObject()["reasonCode"] = "unavailable";
                    break;
                case "visible-forbidden":
                    payload["freshnessState"] = "Forbidden";
                    payload["reasonCode"] = "forbidden";
                    payload["details"]!.AsObject()["freshness"]!.AsObject()["freshnessState"] = "Forbidden";
                    payload["details"]!.AsObject()["freshness"]!.AsObject()["reasonCode"] = "forbidden";
                    break;
                case "visible-reason-only-mismatch":
                    payload["reasonCode"] = "stale_threshold_exceeded";
                    break;
                case "whitespace-lifecycle":
                    payload["details"]!.AsObject()["lifecycleState"] = "   ";
                    break;
                case "null-lifecycle":
                    payload["details"]!.AsObject()["lifecycleState"] = null;
                    break;
                case "wrong-tenant":
                    payload["details"]!.AsObject()["tenantId"] = "tenant:tenant-other";
                    break;
                case "wrong-conversation":
                    payload["details"]!.AsObject()["conversationId"] = "conv:conversation-other";
                    break;
            }

            body = payload.ToJsonString();
        }

        handler.EnqueueNonSeekableString(status, body);

        var result = await CreateClient(handler).GetConversationAsync(Query("corr-safe-123"), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.StatusCode.ShouldBe(status);
        result.Value.ShouldBeNull();
        ConversationError actual = result.Error.ShouldNotBeNull().Errors.ShouldHaveSingleItem();
        actual.Code.ShouldBe(ConversationErrorCode.Parse(expectedCode));
        actual.CorrelationId.ShouldBe("corr-safe-123");
    }

    [Theory]
    [InlineData("create", HttpStatusCode.Created, "wrong-tenant")]
    [InlineData("create", HttpStatusCode.Created, "wrong-idempotency-key")]
    [InlineData("append", HttpStatusCode.Accepted, "wrong-tenant")]
    [InlineData("append", HttpStatusCode.Accepted, "wrong-conversation")]
    [InlineData("append", HttpStatusCode.Accepted, "wrong-idempotency-key")]
    [InlineData("reassign", HttpStatusCode.Accepted, "wrong-tenant")]
    [InlineData("reassign", HttpStatusCode.Accepted, "wrong-conversation")]
    [InlineData("reassign", HttpStatusCode.Accepted, "wrong-idempotency-key")]
    public async Task CommandReceiptsShouldRejectMismatchedScopeOverNonSeekableStreams(
        string operation,
        HttpStatusCode status,
        string mismatch)
    {
        using FakeHttpMessageHandler handler = new();
        JsonObject payload = BuildValidPayloadNode(operation, status);
        switch (mismatch)
        {
            case "wrong-tenant":
                payload["tenantId"] = "tenant:tenant-other";
                break;
            case "wrong-conversation":
                payload["conversationId"] = "conv:conversation-other";
                break;
            case "wrong-idempotency-key":
                payload["idempotencyKey"] = "idem-other-999";
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(mismatch));
        }

        handler.EnqueueNonSeekableString(status, payload.ToJsonString());

        (bool isSuccess, HttpStatusCode? actualStatus, ConversationErrorResult? error) = await InvokeOperationAsync(
            CreateClient(handler),
            operation,
            correlationId: "corr-safe-123");

        isSuccess.ShouldBeFalse();
        actualStatus.ShouldBe(status);
        ConversationError actual = error.ShouldNotBeNull().Errors.ShouldHaveSingleItem();
        actual.Code.ShouldBe(ConversationErrorCode.CommandValidationFailed);
        actual.CorrelationId.ShouldBe("corr-safe-123");
    }

    [Fact]
    public async Task CommandReceiptReplayWithOriginalCorrelationIdShouldStillSucceed()
    {
        using FakeHttpMessageHandler handler = new();
        ConversationCommandAcceptedResult replayed = new(
            SchemaVersion.Current,
            Tenant,
            Conversation,
            ConversationCommandType.AppendMessageCommand,
            "corr-original-attempt",
            "idem-append-001",
            new ReadModelVisibility(ProjectionTrustState.Rebuilding, "Read model is catching up."));
        handler.EnqueueNonSeekableJson(HttpStatusCode.OK, replayed);

        var result = await CreateClient(handler).AppendMessageAsync(
            AppendCommand() with { Metadata = Metadata("idem-append-001", correlationId: "corr-retry-attempt") },
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.StatusCode.ShouldBe(HttpStatusCode.OK);
        result.Value.ShouldBe(replayed);
    }

    [Theory]
    [InlineData("create", "command-body", HttpStatusCode.Created, "command_validation_failed")]
    [InlineData("create", "command-visibility", HttpStatusCode.Created, "command_validation_failed")]
    [InlineData("detail-full", "full-detail-details", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("detail-native", "bounded-detail-body", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("detail-native", "bounded-detail-details", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("list", "list-body", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("list", "list-page", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("list", "list-item", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("append", "error-body", HttpStatusCode.ServiceUnavailable, "idempotency_outcome_unknown")]
    [InlineData("append", "error-item", HttpStatusCode.ServiceUnavailable, "idempotency_outcome_unknown")]
    public async Task ReadersShouldRejectDuplicateCaseVariantKeysAcrossAllPaths(
        string operation,
        string duplicateTarget,
        HttpStatusCode status,
        string expectedCode)
    {
        using FakeHttpMessageHandler handler = new();
        string body = duplicateTarget switch
        {
            "command-body" => InjectDuplicateProperty(
                BuildValidPayloadNode("create", HttpStatusCode.Created).ToJsonString(),
                "\"conversationId\":\"conv:conversation-001\"",
                "\"conversationId\":\"conv:conversation-001\",\"ConversationId\":\"conv:conversation-other\""),
            "command-visibility" => InjectDuplicateProperty(
                BuildValidPayloadNode("create", HttpStatusCode.Created).ToJsonString(),
                "\"guidance\":\"Read model is catching up.\"",
                "\"guidance\":\"Read model is catching up.\",\"Guidance\":\"Other\""),
            "full-detail-details" => InjectDuplicateProperty(
                BuildValidPayloadNode("detail-full", HttpStatusCode.OK).ToJsonString(),
                "\"lifecycleState\":\"Open\"",
                "\"lifecycleState\":\"Open\",\"LifecycleState\":\"Closed\""),
            "bounded-detail-body" => InjectDuplicateProperty(
                BuildValidPayloadNode("detail-native", HttpStatusCode.OK).ToJsonString(),
                "\"readPurpose\":\"native-project-membership\"",
                "\"readPurpose\":\"native-project-membership\",\"ReadPurpose\":\"native-project-membership\""),
            "bounded-detail-details" => InjectDuplicateProperty(
                BuildValidPayloadNode("detail-native", HttpStatusCode.OK).ToJsonString(),
                "\"lifecycleState\":\"Open\"",
                "\"lifecycleState\":\"Open\",\"LifecycleState\":\"Closed\""),
            "list-body" => InjectDuplicateProperty(
                BuildValidPayloadNode("list", HttpStatusCode.OK).ToJsonString(),
                "\"safeNextAction\":",
                "\"SafeNextAction\":\"Other\",\"safeNextAction\":"),
            "list-page" => InjectDuplicateProperty(
                BuildValidPayloadNode("list", HttpStatusCode.OK).ToJsonString(),
                "\"returnedCount\":1",
                "\"returnedCount\":1,\"continuationCursor\":null,\"ContinuationCursor\":\"cursor-other\""),
            "list-item" => InjectDuplicateProperty(
                BuildValidPayloadNode("list", HttpStatusCode.OK).ToJsonString(),
                "\"tenantId\":\"tenant:tenant-001\"",
                "\"tenantId\":\"tenant:tenant-001\",\"TenantId\":\"tenant:tenant-other\""),
            "error-body" => """{"trace":"a","Trace":"b","errors":[{"schemaVersion":1,"code":"participant_validation_unavailable","category":"validation","isRetryable":true,"clientAction":"retry_later","safeMessage":"Retry.","correlationId":"wire-corr"}]}""",
            "error-item" => """{"errors":[{"schemaVersion":1,"code":"participant_validation_unavailable","category":"validation","isRetryable":true,"clientAction":"retry_later","ClientAction":"check_access","safeMessage":"Retry.","correlationId":"wire-corr"}]}""",
            _ => throw new ArgumentOutOfRangeException(nameof(duplicateTarget)),
        };

        handler.EnqueueNonSeekableString(status, body);

        (bool isSuccess, HttpStatusCode? actualStatus, ConversationErrorResult? error) = await InvokeOperationAsync(
            CreateClient(handler),
            operation,
            correlationId: "corr-safe-123");

        isSuccess.ShouldBeFalse();
        actualStatus.ShouldBe(status);
        ConversationError actual = error.ShouldNotBeNull().Errors.ShouldHaveSingleItem();
        actual.Code.ShouldBe(ConversationErrorCode.Parse(expectedCode));
        actual.CorrelationId.ShouldBe("corr-safe-123");
    }

    private static string InjectDuplicateProperty(string json, string marker, string replacement)
    {
        int index = json.IndexOf(marker, StringComparison.Ordinal);
        index.ShouldBeGreaterThanOrEqualTo(0);
        return string.Concat(json.AsSpan(0, index), replacement, json.AsSpan(index + marker.Length));
    }

    [Theory]
    [InlineData("503-unavailable-with-rows", HttpStatusCode.ServiceUnavailable, "idempotency_outcome_unknown")]
    [InlineData("503-unavailable-with-cursor", HttpStatusCode.ServiceUnavailable, "idempotency_outcome_unknown")]
    [InlineData("503-unavailable-wrong-reason", HttpStatusCode.ServiceUnavailable, "idempotency_outcome_unknown")]
    [InlineData("200-forbidden-with-rows", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("200-forbidden-with-cursor", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("200-forbidden-wrong-reason", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("200-summary-whitespace-lifecycle", HttpStatusCode.OK, "command_validation_failed")]
    [InlineData("200-summary-wrong-tenant", HttpStatusCode.OK, "command_validation_failed")]
    public async Task ListShouldRejectInvalidUnavailableForbiddenLifecycleAndScopeResponses(
        string variant,
        HttpStatusCode status,
        string expectedCode)
    {
        using FakeHttpMessageHandler handler = new();
        JsonObject payload = variant.StartsWith("503-", StringComparison.Ordinal) || variant.StartsWith("200-forbidden", StringComparison.Ordinal)
            ? JsonSerializer.SerializeToNode(
                variant.StartsWith("503-", StringComparison.Ordinal)
                    ? ConversationListResult.Unavailable(SchemaVersion.Current)
                    : ConversationListResult.Hidden(SchemaVersion.Current),
                JsonOptions)!.AsObject()
            : BuildValidPayloadNode("list", HttpStatusCode.OK);

        switch (variant)
        {
            case "503-unavailable-with-rows":
            case "200-forbidden-with-rows":
                payload["conversations"] = BuildValidPayloadNode("list", HttpStatusCode.OK)["conversations"]!.DeepClone();
                payload["page"] = new JsonObject { ["returnedCount"] = 1 };
                break;
            case "503-unavailable-with-cursor":
            case "200-forbidden-with-cursor":
                payload["page"] = new JsonObject { ["returnedCount"] = 0, ["continuationCursor"] = "cursor-leak" };
                break;
            case "503-unavailable-wrong-reason":
                payload["reasonCode"] = "metadata_contradictory";
                break;
            case "200-forbidden-wrong-reason":
                payload["reasonCode"] = "current";
                break;
            case "200-summary-whitespace-lifecycle":
                payload["conversations"]!.AsArray()[0]!.AsObject()["lifecycleState"] = "  ";
                break;
            case "200-summary-wrong-tenant":
                payload["conversations"]!.AsArray()[0]!.AsObject()["tenantId"] = "tenant:tenant-other";
                break;
        }

        handler.EnqueueNonSeekableString(status, payload.ToJsonString());

        var result = await CreateClient(handler).ListConversationsAsync(ListQuery("corr-safe-123"), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.StatusCode.ShouldBe(status);
        result.Value.ShouldBeNull();
        ConversationError actual = result.Error.ShouldNotBeNull().Errors.ShouldHaveSingleItem();
        actual.Code.ShouldBe(ConversationErrorCode.Parse(expectedCode));
        actual.CorrelationId.ShouldBe("corr-safe-123");
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, "Unavailable", "current", "idempotency_outcome_unknown", true)]
    [InlineData(HttpStatusCode.NotFound, "Forbidden", "current", "aggregate_not_found", false)]
    public async Task MalformedNon2xxContentFreeBoundedDetailShouldUseStatusFallback(
        HttpStatusCode status,
        string stateValue,
        string reasonValue,
        string expectedCode,
        bool expectedRetryable)
    {
        using FakeHttpMessageHandler handler = new();
        handler.EnqueueNonSeekableJson(
            status,
            new ConversationDetailResult(
                SchemaVersion.Current,
                ProjectionTrustState.Parse(stateValue),
                ProjectionFreshnessReasonCode.Parse(reasonValue),
                null,
                "Owner supplied guidance."));

        var result = await CreateClient(handler).GetConversationAsync(
            Query("corr-safe-123") with { NativeMembershipOnly = true },
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.StatusCode.ShouldBe(status);
        result.Value.ShouldBeNull();
        ConversationError actual = result.Error.ShouldNotBeNull().Errors.ShouldHaveSingleItem();
        actual.Code.ShouldBe(ConversationErrorCode.Parse(expectedCode));
        actual.IsRetryable.ShouldBe(expectedRetryable);
        actual.CorrelationId.ShouldBe("corr-safe-123");
    }

    [Fact]
    public async Task WireErrorWithControlCharactersInCorrelationIdShouldFallBackSafely()
    {
        using FakeHttpMessageHandler handler = new();
        handler.EnqueueNonSeekableString(
            HttpStatusCode.ServiceUnavailable,
            """{"errors":[{"schemaVersion":1,"code":"participant_validation_unavailable","category":"validation","isRetryable":true,"correlationId":"corr-\n-001"}]}""");

        var result = await CreateClient(handler).AppendMessageAsync(
            AppendCommand() with { Metadata = Metadata("idem-append-001", correlationId: "corr-safe-123") },
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        ConversationError actual = result.Error.ShouldNotBeNull().Errors.ShouldHaveSingleItem();
        actual.Code.ShouldBe(ConversationErrorCode.IdempotencyOutcomeUnknown);
        actual.CorrelationId.ShouldBe("corr-safe-123");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task MultiErrorArraysShouldPreserveAllValidErrorsAndRejectPartiallyMalformedArrays(bool allValid)
    {
        using FakeHttpMessageHandler handler = new();
        ConversationError first = ConversationErrorCatalog.CreateError(
            ConversationErrorCode.CommandValidationFailed,
            "wire-multi-1");
        ConversationError second = ConversationErrorCatalog.CreateError(
            ConversationErrorCode.IdempotencyKeyMissing,
            "wire-multi-2");
        string wireJson;
        if (allValid)
        {
            wireJson = JsonSerializer.Serialize(new ConversationErrorResult([first, second]), JsonOptions);
        }
        else
        {
            JsonObject envelope = JsonSerializer.SerializeToNode(new ConversationErrorResult([first, second]), JsonOptions)!.AsObject();
            envelope["errors"]!.AsArray()[1]!.AsObject().Remove("isRetryable").ShouldBeTrue();
            wireJson = envelope.ToJsonString();
        }

        handler.EnqueueNonSeekableString(HttpStatusCode.BadRequest, wireJson);

        var result = await CreateClient(handler).AppendMessageAsync(
            AppendCommand() with { Metadata = Metadata("idem-append-001", correlationId: "corr-safe-123") },
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        if (allValid)
        {
            result.Error.ShouldNotBeNull().Errors.Count.ShouldBe(2);
            result.Error.Errors[0].Code.ShouldBe(first.Code);
            result.Error.Errors[0].CorrelationId.ShouldBe("wire-multi-1");
            result.Error.Errors[1].Code.ShouldBe(second.Code);
            result.Error.Errors[1].CorrelationId.ShouldBe("wire-multi-2");
        }
        else
        {
            ConversationError actual = result.Error.ShouldNotBeNull().Errors.ShouldHaveSingleItem();
            actual.Code.ShouldBe(ConversationErrorCode.CommandValidationFailed);
            actual.CorrelationId.ShouldBe("corr-safe-123");
        }
    }

    [Fact]
    public async Task TimeoutRetryShouldPreserveCallerIdempotencyMetadata()
    {
        using FakeHttpMessageHandler handler = new();
        handler.EnqueueException(new TaskCanceledException("Synthetic timeout."));
        handler.EnqueueJson(HttpStatusCode.Accepted, AcceptedResult(ConversationCommandType.AppendMessageCommand, "idem-timeout-001"));
        ConversationClient client = CreateClient(handler);
        AppendMessageCommand command = AppendCommand(idempotencyKey: "idem-timeout-001");

        ConversationClientResult<ConversationCommandAcceptedResult> timeout = await client
            .AppendMessageAsync(command, TestContext.Current.CancellationToken);
        ConversationClientResult<ConversationCommandAcceptedResult> retry = await client
            .AppendMessageAsync(command, TestContext.Current.CancellationToken);

        timeout.IsSuccess.ShouldBeFalse();
        timeout.Error.ShouldNotBeNull();
        timeout.Error!.Errors.Single().Code.ShouldBe(ConversationErrorCode.IdempotencyOutcomeUnknown);
        timeout.Error.Errors.Single().ClientAction.ShouldBe(ConversationErrorClientAction.RetrySameRequest);
        retry.IsSuccess.ShouldBeTrue();
        handler.Requests.Count.ShouldBe(2);
        handler.Requests.Select(r => r.Header("Idempotency-Key")).ShouldBe(["idem-timeout-001", "idem-timeout-001"]);
        handler.Requests.Select(r => r.Body).Distinct(StringComparer.Ordinal).Count().ShouldBe(1);
    }

    [Fact]
    public async Task SanitizedServerErrorsShouldRemainTypedAndContentSafe()
    {
        using FakeHttpMessageHandler handler = new();
        handler.EnqueueString(
            HttpStatusCode.InternalServerError,
            "EventStore stream exception at D:\\secret\\path");
        ConversationClient client = CreateClient(handler);

        ConversationClientResult<ConversationDetailResult> result = await client
            .GetConversationAsync(Query(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.ShouldNotBeNull();
        string serialized = JsonSerializer.Serialize(result.Error, JsonOptions);
        serialized.ShouldContain("idempotency_outcome_unknown");
        serialized.ShouldContain("retry-same-request");
        serialized.ShouldNotContain("EventStore", Case.Insensitive);
        serialized.ShouldNotContain("D:\\", Case.Insensitive);
        serialized.ShouldNotContain("stream", Case.Insensitive);
    }

    [Fact]
    public async Task TenantDenialWithoutTypedBodyShouldMapToSafeAuthorizationError()
    {
        using FakeHttpMessageHandler handler = new();
        handler.EnqueueString(HttpStatusCode.Forbidden, "tenant tenant-999 denied at server route /api/v1/conversations");
        ConversationClient client = CreateClient(handler);

        ConversationClientResult<ConversationCreatedResult> result = await client
            .CreateConversationAsync(CreateCommand(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.ShouldNotBeNull();
        string serialized = JsonSerializer.Serialize(result.Error, JsonOptions);
        serialized.ShouldContain("tenant_isolation_violation");
        serialized.ShouldContain("check-access");
        serialized.ShouldNotContain("tenant-999", Case.Insensitive);
        serialized.ShouldNotContain("server route", Case.Insensitive);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, "command_validation_failed", "correct-request")]
    [InlineData(HttpStatusCode.RequestEntityTooLarge, "command_validation_failed", "correct-request")]
    [InlineData(HttpStatusCode.Unauthorized, "tenant_isolation_violation", "check-access")]
    [InlineData(HttpStatusCode.Forbidden, "tenant_isolation_violation", "check-access")]
    [InlineData(HttpStatusCode.NotFound, "aggregate_not_found", "hide-or-refresh")]
    [InlineData(HttpStatusCode.Conflict, "idempotency_conflict", "use-new-idempotency-key")]
    [InlineData(HttpStatusCode.InternalServerError, "idempotency_outcome_unknown", "retry-same-request")]
    public async Task NonJsonErrorResponsesShouldMapToTypedSafeFallback(
        HttpStatusCode statusCode,
        string expectedCode,
        string expectedAction)
    {
        using FakeHttpMessageHandler handler = new();
        handler.EnqueueString(statusCode, "EventStore handler stream failure at C:\\private");
        ConversationClient client = CreateClient(handler);

        ConversationClientResult<ConversationCreatedResult> result = await client
            .CreateConversationAsync(CreateCommand(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.ShouldNotBeNull();
        string serialized = JsonSerializer.Serialize(result.Error, JsonOptions);
        serialized.ShouldContain(expectedCode);
        serialized.ShouldContain(expectedAction);
        serialized.ShouldNotContain("EventStore", Case.Insensitive);
        serialized.ShouldNotContain("handler", Case.Insensitive);
        serialized.ShouldNotContain("C:\\", Case.Insensitive);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OversizeFallbackPreservesKnownStatusAndUsesASafeCorrelation(bool unreadableBody)
    {
        using FakeHttpMessageHandler handler = new();
        if (unreadableBody)
        {
            handler.EnqueueUnreadableBody(HttpStatusCode.RequestEntityTooLarge);
        }
        else
        {
            handler.EnqueueString(HttpStatusCode.RequestEntityTooLarge, "Payload too large.");
        }

        var command = CreateCommand() with
        {
            Metadata = new(SchemaVersion.Current, Tenant, Actor, "store-private", IdempotencyKey: "create-key"),
        };
        var result = await CreateClient(handler).CreateConversationAsync(command, TestContext.Current.CancellationToken);

        result.StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
        var error = result.Error.ShouldNotBeNull().Errors.ShouldHaveSingleItem();
        error.Code.ShouldBe(ConversationErrorCode.CommandValidationFailed);
        error.IsRetryable.ShouldBeFalse();
        error.ClientAction.ShouldBe(ConversationErrorClientAction.CorrectRequest);
        error.CorrelationId.ShouldNotBe("store-private");
    }

    [Fact]
    public void ServiceCollectionExtensionShouldRegisterTypedClientWithConfiguredEndpoint()
    {
        ServiceCollection services = new();

        services.AddHexalithConversationsClient(options =>
        {
            options.Endpoint = new Uri("https://conversations.example.test/");
        });

        using ServiceProvider provider = services.BuildServiceProvider();
        IConversationClient client = provider.GetRequiredService<IConversationClient>();

        client.ShouldBeOfType<ConversationClient>();
    }

    [Fact]
    public void ServiceCollectionExtensionShouldRejectMissingEndpoint()
    {
        ServiceCollection services = new();

        Should.Throw<InvalidOperationException>(() =>
            services.AddHexalithConversationsClient(options => options.Endpoint = null));
    }

    [Fact]
    public void ServiceCollectionExtensionShouldRejectRelativeEndpoint()
    {
        ServiceCollection services = new();

        Should.Throw<InvalidOperationException>(() =>
            services.AddHexalithConversationsClient(options => options.Endpoint = new Uri("/relative", UriKind.Relative)));
    }

    [Fact]
    public void ServiceCollectionExtensionShouldRejectNonHttpScheme()
    {
        ServiceCollection services = new();

        Should.Throw<InvalidOperationException>(() =>
            services.AddHexalithConversationsClient(options => options.Endpoint = new Uri("ftp://conversations.example.test/")));
    }

    [Fact]
    public async Task ServiceCollectionExtensionShouldReturnBuilderForHandlerChainingAndUseConfiguredEndpoint()
    {
        ServiceCollection services = new();
        using FakeHttpMessageHandler primaryHandler = new();
        primaryHandler.EnqueueJson(HttpStatusCode.Created, CreatedResult("idem-create-001"));
        HandlerProbe probe = new();

        IHttpClientBuilder builder = services.AddHexalithConversationsClient(options =>
        {
            options.Endpoint = new Uri("https://conversations.example.test/");
        });

        builder.ShouldNotBeNull();
        builder.AddHttpMessageHandler(() => new ProbeDelegatingHandler(probe));
        builder.ConfigurePrimaryHttpMessageHandler(() => primaryHandler);

        using ServiceProvider provider = services.BuildServiceProvider();
        IConversationClient client = provider.GetRequiredService<IConversationClient>();

        ConversationClientResult<ConversationCreatedResult> result = await client
            .CreateConversationAsync(CreateCommand(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        probe.Paths.ShouldBe(["/api/v1/conversations"]);
        RecordedRequest request = primaryHandler.Requests.Single();
        request.AbsoluteUri.ShouldBe("https://conversations.example.test/api/v1/conversations");
        request.Header(ProbeDelegatingHandler.HeaderName).ShouldBe("observed");
    }

    private static ConversationClient CreateClient(FakeHttpMessageHandler handler)
        => new(new HttpClient(handler)
        {
            BaseAddress = new Uri("https://conversations.example.test/"),
        });

    private static CreateConversationCommand CreateCommand(
        string idempotencyKey = "idem-create-001",
        SchemaVersion? schemaVersion = null)
        => new(
            Metadata(idempotencyKey, schemaVersion),
            new BusinessReference("crm", "case-123"),
            new ProjectId("project-001"),
            new FolderId("folder-001"),
            "Case 123",
            new ProviderCorrelationMetadata(
                "provider-a",
                "llm",
                SchemaVersion.Current,
                ProviderSessionReference: "provider-session-001"));

    private static AppendMessageCommand AppendCommand(string idempotencyKey = "idem-append-001", string text = "Hello from the adopter.")
        => new(
            Metadata(idempotencyKey),
            Conversation,
            Message,
            Actor,
            text,
            new ProviderCorrelationMetadata(
                "provider-a",
                "llm",
                SchemaVersion.Current,
                ProviderSessionReference: "provider-session-001"));

    private static ReassignConversationProjectCommand ProjectCommand(string idempotencyKey = "idem-project-001")
        => new(
            Metadata(idempotencyKey),
            Conversation,
            new ConversationProjectAssignment(
                ConversationProjectAssignmentOperation.Assign,
                new ProjectId("project-002")),
            ExpectedCurrentProjectId: new ProjectId("project-001"));

    private static ConversationCommandMetadata Metadata(
        string idempotencyKey,
        SchemaVersion? schemaVersion = null,
        string correlationId = "corr-001")
        => new(
            schemaVersion ?? SchemaVersion.Current,
            Tenant,
            Actor,
            correlationId,
            "cause-001",
            idempotencyKey);

    private static GetConversationQuery Query(string correlationId = "corr-001")
        => new(SchemaVersion.Current, Tenant, "caller-001", correlationId, Conversation);

    private static ListConversationsQuery ListQuery(string correlationId = "corr-001")
        => new(SchemaVersion.Current, Tenant, "caller-001", correlationId);

    private static async Task<(bool IsSuccess, HttpStatusCode? StatusCode, ConversationErrorResult? Error)> InvokeOperationAsync(
        ConversationClient client,
        string operation,
        string correlationId = "corr-001")
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        switch (operation)
        {
            case "create":
                {
                    var result = await client.CreateConversationAsync(
                        CreateCommand() with { Metadata = Metadata("idem-create-001", correlationId: correlationId) },
                        ct);
                    return (result.IsSuccess, result.StatusCode, result.Error);
                }

            case "append":
                {
                    var result = await client.AppendMessageAsync(
                        AppendCommand() with { Metadata = Metadata("idem-append-001", correlationId: correlationId) },
                        ct);
                    return (result.IsSuccess, result.StatusCode, result.Error);
                }

            case "reassign":
                {
                    var result = await client.ReassignConversationProjectAsync(
                        ProjectCommand() with { Metadata = Metadata("idem-project-001", correlationId: correlationId) },
                        ct);
                    return (result.IsSuccess, result.StatusCode, result.Error);
                }

            case "detail-full":
                {
                    var result = await client.GetConversationAsync(Query(correlationId), ct);
                    return (result.IsSuccess, result.StatusCode, result.Error);
                }

            case "detail-native":
                {
                    var result = await client.GetConversationAsync(Query(correlationId) with { NativeMembershipOnly = true }, ct);
                    return (result.IsSuccess, result.StatusCode, result.Error);
                }

            case "detail-advisory":
                {
                    var result = await client.GetConversationAsync(Query(correlationId) with { AdvisoryMetadataOnly = true }, ct);
                    return (result.IsSuccess, result.StatusCode, result.Error);
                }

            case "list":
                {
                    var result = await client.ListConversationsAsync(ListQuery(correlationId), ct);
                    return (result.IsSuccess, result.StatusCode, result.Error);
                }

            default:
                throw new ArgumentOutOfRangeException(nameof(operation));
        }
    }

    private static JsonObject BuildValidPayloadNode(string operation, HttpStatusCode status)
    {
        object payload = (operation, status) switch
        {
            ("create", _) => CreatedResult("idem-create-001"),
            ("append", _) => AcceptedResult(ConversationCommandType.AppendMessageCommand, "idem-append-001"),
            ("reassign", _) => AcceptedResult(ConversationCommandType.ReassignConversationProjectCommand, "idem-project-001"),
            ("detail-full", HttpStatusCode.ServiceUnavailable) => ConversationDetailResult.Unavailable(SchemaVersion.Current),
            ("detail-full", _) => ConversationDetailResult.Visible(
                SchemaVersion.Current,
                Details(ProjectionTrustState.Current, ProjectionFreshnessReasonCode.Current, isStale: false),
                "Timeline is current."),
            ("detail-native", HttpStatusCode.ServiceUnavailable) => ConversationDetailResult.Unavailable(SchemaVersion.Current),
            ("detail-native", _) => ConversationDetailResult.Visible(
                SchemaVersion.Current,
                BoundedDetails(advisory: false),
                "Native membership evidence is available.") with { ReadPurpose = GetConversationQuery.NativeMembershipPurpose },
            ("detail-advisory", HttpStatusCode.ServiceUnavailable) => ConversationDetailResult.Unavailable(SchemaVersion.Current),
            ("detail-advisory", _) => ConversationDetailResult.Visible(
                SchemaVersion.Current,
                BoundedDetails(advisory: true),
                "Classified advisory evidence is available.") with { ReadPurpose = ConversationResolutionScoringLabel.SupportedPurpose },
            ("list", HttpStatusCode.ServiceUnavailable) => ConversationListResult.Unavailable(SchemaVersion.Current),
            ("list", _) => ListResult(),
            _ => throw new ArgumentOutOfRangeException(nameof(operation)),
        };
        return JsonSerializer.SerializeToNode(payload, JsonOptions).ShouldNotBeNull().AsObject();
    }

    private static ConversationListResult ListResult(string? continuationCursor = null)
        => new(
            SchemaVersion.Current,
            ProjectionTrustState.Current,
            ProjectionFreshnessReasonCode.Current,
            [
                new ConversationSummaryV1(
                    SchemaVersion.Current,
                    Tenant,
                    Conversation,
                    Freshness(ProjectionTrustState.Current, ProjectionFreshnessReasonCode.Current, isStale: false),
                    "Open",
                    Label: "Case 123",
                    ProjectId: new ProjectId("project-001")),
            ],
            new ConversationPageMetadata(1, continuationCursor),
            "Use the cursor only with the same tenant, caller, filters, and ordering.");

    private static ConversationCreatedResult CreatedResult(string idempotencyKey)
        => new(
            SchemaVersion.Current,
            Tenant,
            Conversation,
            "corr-001",
            idempotencyKey,
            new ReadModelVisibility(ProjectionTrustState.Rebuilding, "Read model is catching up."),
            ConversationCommandType.CreateConversationCommand);

    private static ConversationCommandAcceptedResult AcceptedResult(ConversationCommandType commandType, string idempotencyKey)
        => new(
            SchemaVersion.Current,
            Tenant,
            Conversation,
            commandType,
            "corr-001",
            idempotencyKey,
            new ReadModelVisibility(ProjectionTrustState.Rebuilding, "Read model is catching up."));

    private static ConversationDetailsV1 BoundedDetails(
        bool advisory, TenantId? tenant = null, ConversationId? conversation = null, bool withRichTrustPosture = false,
        ProjectionFreshnessV1? freshness = null)
    {
        tenant ??= Tenant;
        conversation ??= Conversation;
        freshness ??= advisory ? Freshness(ProjectionTrustState.Stale, ProjectionFreshnessReasonCode.StaleThresholdExceeded, isStale: true)
            : Freshness(ProjectionTrustState.Current, ProjectionFreshnessReasonCode.Current, isStale: false);
        var trustPosture = withRichTrustPosture
            ? ConversationEvidenceTrustPostureV1.FromFreshness(SchemaVersion.Current, tenant, conversation, freshness)
                .WithParticipantResolution(ProjectionTrustState.Current)
            : null;
        return new(SchemaVersion.Current, tenant, conversation, freshness, "Open", advisory ? "Case 123" : null,
            ProjectId: new ProjectId("project-001"), TrustPosture: trustPosture);
    }

    private static ConversationDetailsV1 Details(
        ProjectionTrustState state,
        ProjectionFreshnessReasonCode reason,
        bool isStale)
        => new(
            SchemaVersion.Current,
            Tenant,
            Conversation,
            new ProjectionFreshnessV1(
                SchemaVersion.Current,
                "pos:0000000001",
                1,
                Now,
                Now.AddSeconds(1),
                TimeSpan.FromSeconds(1),
                isStale,
                state,
                reason),
            "Open",
            "Case 123",
            Participants:
            [
                new ConversationParticipantProjectionV1(Actor, ParticipantType.Human, ParticipantRole.Member),
            ],
            Messages:
            [
                new ConversationTimelineMessageProjectionV1(Message, Actor, "Hello from the adopter.", Now),
                new ConversationTimelineMessageProjectionV1(new MessageId("message-002"), new PartyId("party-reply"), "Second message.", Now.AddSeconds(1)),
            ]);

    private static ProjectionFreshnessV1 Freshness(
        ProjectionTrustState state,
        ProjectionFreshnessReasonCode reason,
        bool isStale)
        => new(
            SchemaVersion.Current,
            "pos:0000000001",
            1,
            Now,
            Now.AddSeconds(1),
            TimeSpan.FromSeconds(1),
            isStale,
            state,
            reason);

    private static ConversationErrorResult ErrorResult(
        ConversationErrorCode code,
        ConversationErrorCategory category,
        bool retryable,
        string correlationId)
        => new(
            [
                ConversationErrorCatalog.CreateError(
                    code,
                    correlationId,
                    developerGuidance: "Use the typed Conversations result to decide retry behavior."),
            ]);

    private static JsonSerializerOptions JsonOptions => new(JsonSerializerDefaults.Web);

    private sealed class FakeHttpMessageHandler : HttpMessageHandler, IDisposable
    {
        private readonly Queue<object> _responses = new();

        public List<RecordedRequest> Requests { get; } = [];

        public void EnqueueJson<T>(HttpStatusCode statusCode, T body)
            => _responses.Enqueue(new HttpResponseMessage(statusCode)
            {
                Content = JsonContent.Create(body, options: JsonOptions),
            });

        public void EnqueueString(HttpStatusCode statusCode, string body)
            => _responses.Enqueue(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(body),
            });

        public void EnqueueNonSeekableJson<T>(HttpStatusCode statusCode, T body)
            => EnqueueNonSeekableString(statusCode, JsonSerializer.Serialize(body, JsonOptions));

        public void EnqueueNonSeekableString(HttpStatusCode statusCode, string body)
            => _responses.Enqueue(new HttpResponseMessage(statusCode)
            {
                Content = new StreamContent(new NonSeekableMemoryStream(Encoding.UTF8.GetBytes(body))),
            });

        public void EnqueueUnreadableBody(HttpStatusCode statusCode)
            => _responses.Enqueue(new HttpResponseMessage(statusCode)
            {
                Content = new StreamContent(new UnreadableBodyStream()),
            });

        public void EnqueueException(Exception exception)
            => _responses.Enqueue(exception);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string body = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(true);
            Requests.Add(new RecordedRequest(
                request.Method,
                request.RequestUri?.ToString() ?? string.Empty,
                request.RequestUri?.PathAndQuery ?? string.Empty,
                request.Headers.ToDictionary(h => h.Key, h => h.Value.ToArray(), StringComparer.Ordinal),
                body));

            object next = _responses.Dequeue();
            if (next is Exception exception)
            {
                throw exception;
            }

            return (HttpResponseMessage)next;
        }
    }

    private sealed record RecordedRequest(
        HttpMethod Method,
        string AbsoluteUri,
        string PathAndQuery,
        IReadOnlyDictionary<string, string[]> Headers,
        string Body)
    {
        public string? Header(string name)
            => Headers.TryGetValue(name, out string[]? values) ? values.SingleOrDefault() : null;
    }

    private sealed class HandlerProbe
    {
        public List<string> Paths { get; } = [];
    }

    private sealed class ProbeDelegatingHandler(HandlerProbe probe) : DelegatingHandler
    {
        public const string HeaderName = "X-Builder-Probe";

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            probe.Paths.Add(request.RequestUri?.PathAndQuery ?? string.Empty);
            request.Headers.Add(HeaderName, "observed");
            return base.SendAsync(request, cancellationToken);
        }
    }

    private sealed class UnreadableBodyStream : MemoryStream
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            => ValueTask.FromException<int>(new IOException("Truncated HTTP response body."));
    }

    private sealed class NonSeekableMemoryStream(byte[] buffer) : MemoryStream(buffer)
    {
        public override bool CanSeek => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override long Seek(long offset, SeekOrigin loc)
            => throw new NotSupportedException();
    }
}
