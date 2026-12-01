extern alias pilot;

using System.Security.Claims;
using System.Text.Json;
using Hexalith.Conversations.Commands;
using Hexalith.Conversations.Contracts.Commands;
using Hexalith.Conversations.Contracts.Errors;
using Hexalith.Conversations.Contracts.Projections;
using Hexalith.Conversations.Contracts.Queries;
using Hexalith.Conversations.Contracts.TrustStates;
using Hexalith.Conversations.Contracts.Versioning;
using Hexalith.Conversations.Events;
using Hexalith.EventStore.Client.Gateway;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Queries;
using Microsoft.AspNetCore.Http;
using NSubstitute;
using Shouldly;
using Xunit;
using F = Hexalith.Conversations.Server.Tests.Agents.ConversationAgentLocalFixture;
using PilotCommands = pilot::Hexalith.Conversations.Api.PilotCommands;
using PilotQueries = pilot::Hexalith.Conversations.Api.PilotQueries;

namespace Hexalith.Conversations.Server.Tests.Api;

public sealed class PilotApiTests
{
    [Theory]
    [InlineData("nativeMembershipOnly", GetConversationQuery.NativeMembershipPurpose, false)]
    [InlineData("advisoryMetadataOnly", ConversationResolutionScoringLabel.SupportedPurpose, true)]
    public async Task BoundedDetailChecksRequestedOwnerPurposeAndProjectsOnlyAllowedFields(string mode, string purpose, bool allowLabel)
    {
        var context = Caller();
        context.Request.QueryString = new("?" + mode + "=true");
        var gateway = Substitute.For<IEventStoreGatewayClient>();
        var freshness = new ProjectionFreshnessV1(SchemaVersion.Current, "pos:0000000001", 1, F.At, F.At, TimeSpan.Zero,
            false, ProjectionTrustState.Current, ProjectionFreshnessReasonCode.Current);
        var row = new ConversationDetailsV1(SchemaVersion.Current, F.Tenant, F.Conversation, freshness, "Active", "advisory label",
            Messages: [new(new("message-one"), F.Human, "private message", F.At)]);
        var rich = ConversationDetailResult.Visible(SchemaVersion.Current, row, "Ready.");
        gateway.SubmitQueryAsync<ConversationDetailResult>(Arg.Is<SubmitQueryRequest>(q => q.Payload!.Value.GetProperty(mode).GetBoolean()),
            null, Arg.Any<CancellationToken>()).Returns(new EventStoreQueryResult<ConversationDetailResult>("correlation", rich, false, null),
                new EventStoreQueryResult<ConversationDetailResult>("correlation", rich with { ReadPurpose = purpose }, false, null));

        var refused = await PilotQueries.DetailAsync(F.Conversation.Value, context, gateway, TestContext.Current.CancellationToken);
        Status(refused).ShouldBe(503);
        Body<ConversationDetailResult>(refused).Details.ShouldBeNull();

        var safe = await PilotQueries.DetailAsync(F.Conversation.Value, context, gateway, TestContext.Current.CancellationToken);
        Status(safe).ShouldBe(200);
        var detail = Body<ConversationDetailResult>(safe).Details.ShouldNotBeNull();
        detail.Messages.ShouldBeEmpty();
        detail.Label.ShouldBe(allowLabel ? row.Label : null);
    }

    [Theory]
    [InlineData("?nativeMembershipOnly=value")]
    [InlineData("?advisoryMetadataOnly=true&nativeMembershipOnly=true")]
    [InlineData("?nativeMembershipOnly=true&nativeMembershipOnly=false")]
    public async Task AmbiguousBoundedModePreventsDispatch(string query)
    {
        var context = Caller();
        context.Request.QueryString = new(query);
        var gateway = Substitute.For<IEventStoreGatewayClient>();
        var denied = await PilotQueries.DetailAsync(F.Conversation.Value, context, gateway, TestContext.Current.CancellationToken);
        Status(denied).ShouldBe(503);
        gateway.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task ReadsPreserveDownstreamUnauthorized()
    {
        var gateway = Substitute.For<IEventStoreGatewayClient>();
        var unauthorized = new EventStoreGatewayException(401, "Unauthorized");
        gateway.SubmitQueryAsync<ConversationDetailResult>(Arg.Any<SubmitQueryRequest>(), null, TestContext.Current.CancellationToken)
            .Returns(Task.FromException<EventStoreQueryResult<ConversationDetailResult>>(unauthorized));
        gateway.SubmitQueryAsync<JsonElement>(Arg.Any<SubmitQueryRequest>(), null, TestContext.Current.CancellationToken)
            .Returns(Task.FromException<EventStoreQueryResult<JsonElement>>(unauthorized));
        Status(await PilotQueries.DetailAsync(F.Conversation.Value, Caller(), gateway, TestContext.Current.CancellationToken)).ShouldBe(401);
        Status(await PilotQueries.ListAsync(Caller(), gateway, TestContext.Current.CancellationToken)).ShouldBe(401);
    }

    [Theory]
    [InlineData(503, "owner_admission_deferred", null, false, 403)]
    [InlineData(503, null, "owner_admission_deferred", false, 403)]
    [InlineData(503, "service_unavailable", null, false, 503)]
    [InlineData(503, "owner_admission_deferred", null, true, 503)]
    public async Task OnlyVerifiedPreProcessingDeferralUsesTheOrdinaryTenantDenial(
        int upstreamStatus, string? code, string? reason, bool afterReceipt, int expectedStatus)
    {
        var token = TestContext.Current.CancellationToken;
        var gateway = Substitute.For<IEventStoreGatewayClient>();
        var failure = new EventStoreGatewayException(upstreamStatus, "Upstream failure", code: code, reasonCode: reason);
        var command = new CreateConversationCommand(new F().CommandMetadata(F.Human));
        if (afterReceipt)
        {
            gateway.SubmitCommandAsync(Arg.Any<SubmitCommandRequest>(), Arg.Any<CancellationToken>())
                .Returns(new SubmitCommandResponse(command.Metadata.CorrelationId, MessageId: "original-receipt"));
            gateway.GetCommandStatusAsync("original-receipt", Arg.Any<CancellationToken>())
                .Returns(Task.FromException<CommandStatusQueryResponse?>(failure));
        }
        else
        {
            gateway.SubmitCommandAsync(Arg.Any<SubmitCommandRequest>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromException<SubmitCommandResponse>(failure));
        }

        var result = await PilotCommands.CreateAsync(Caller(command), gateway, token);

        Status(result).ShouldBe(expectedStatus);
        var error = Body<ConversationErrorResult>(result).Errors.Single();
        error.CorrelationId.ShouldBe(command.Metadata.CorrelationId);
        if (expectedStatus == 403)
        {
            gateway.SubmitCommandAsync(Arg.Any<SubmitCommandRequest>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromException<SubmitCommandResponse>(new EventStoreGatewayException(403, "Forbidden")));
            var ordinary = await PilotCommands.CreateAsync(Caller(command), gateway, token);
            Status(ordinary).ShouldBe(403);
            JsonSerializer.Serialize(Body<ConversationErrorResult>(result))
                .ShouldBe(JsonSerializer.Serialize(Body<ConversationErrorResult>(ordinary)));
            error.IsRetryable.ShouldBeFalse();
        }
        else
        {
            error.Code.ShouldBe(ConversationErrorCode.IdempotencyOutcomeUnknown);
            error.ClientAction.ShouldBe(ConversationErrorClientAction.RetrySameRequest);
        }
    }

    [Theory]
    [InlineData(400)]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(409)]
    [InlineData(413)]
    public async Task FailedConfirmationKeepsOriginalKeyRecoverable(int status)
    {
        var gateway = Substitute.For<IEventStoreGatewayClient>();
        var command = new CreateConversationCommand(new F().CommandMetadata(F.Human));
        var requests = new List<SubmitCommandRequest>();
        gateway.SubmitCommandAsync(Arg.Do<SubmitCommandRequest>(requests.Add), Arg.Any<CancellationToken>())
            .Returns(new SubmitCommandResponse("original-correlation", MessageId: "original-receipt"));
        int polls = 0;
        gateway.GetCommandStatusAsync("original-receipt", Arg.Any<CancellationToken>()).Returns(_ =>
        {
            if (++polls == 1) throw new EventStoreGatewayException(status, "Confirmation failure", code: "idempotency_conflict");
            return new CommandStatusQueryResponse("original-correlation", "Completed", (int)CommandStatus.Completed, MessageId: "original-receipt")
            { Domain = requests[0].Domain, AggregateId = requests[0].AggregateId, TenantId = requests[0].Tenant };
        });
        var unknown = await PilotCommands.CreateAsync(Caller(command), gateway, TestContext.Current.CancellationToken);
        Status(unknown).ShouldBe(503);
        Body<ConversationErrorResult>(unknown).Errors.Single().Code.ShouldBe(ConversationErrorCode.IdempotencyOutcomeUnknown);
        Status(await PilotCommands.CreateAsync(Caller(command), gateway, TestContext.Current.CancellationToken)).ShouldBe(201);
        requests.Count.ShouldBe(2);
        requests[0].IdempotencyKey.ShouldBe(requests[1].IdempotencyKey);
        requests[0].AggregateId.ShouldBe(requests[1].AggregateId);
    }

    /// <summary>Verifies caller control of the key and allocation after a confirmed pilot rejection.</summary>
    /// <param name="create">Whether to submit a create instead of an append.</param>
    /// <param name="successStatus">Expected status for a completed fresh attempt.</param>
    [Theory]
    [InlineData(true, 201)]
    [InlineData(false, 202)]
    public async Task ConfirmedPilotRejectionKeepsOriginalKeyUntilCallerStartsAFreshAttempt(bool create, int successStatus)
    {
        const string originalKey = "original-key";
        const string freshKey = "fresh-key";
        const string rejectedReceipt = "rejected-receipt";
        const string acceptedReceipt = "accepted-receipt";
        var gateway = Substitute.For<IEventStoreGatewayClient>();
        var metadata = new F().CommandMetadata(F.Human) with { IdempotencyKey = originalKey };
        var append = new AppendMessageCommand(metadata, F.Conversation, new("message-one"), F.Human, "message");
        var submitted = new List<SubmitCommandRequest>();
        var token = TestContext.Current.CancellationToken;
        gateway.SubmitCommandAsync(Arg.Do<SubmitCommandRequest>(submitted.Add), Arg.Any<CancellationToken>())
            .Returns(call => new SubmitCommandResponse(metadata.CorrelationId,
                MessageId: call.Arg<SubmitCommandRequest>().IdempotencyKey == originalKey ? rejectedReceipt : acceptedReceipt));
        gateway.GetCommandStatusAsync(rejectedReceipt, Arg.Any<CancellationToken>()).Returns(_ =>
            new CommandStatusQueryResponse(metadata.CorrelationId, nameof(CommandStatus.Rejected), (int)CommandStatus.Rejected,
                RejectionEventType: nameof(ConversationRejectedDomainEvent), MessageId: rejectedReceipt)
            {
                TenantId = submitted[0].Tenant,
                Domain = submitted[0].Domain,
                AggregateId = submitted[0].AggregateId,
            });
        gateway.GetCommandStatusAsync(acceptedReceipt, Arg.Any<CancellationToken>()).Returns(_ =>
            new CommandStatusQueryResponse(metadata.CorrelationId, nameof(CommandStatus.Completed), (int)CommandStatus.Completed,
                MessageId: acceptedReceipt)
            {
                TenantId = submitted[^1].Tenant,
                Domain = submitted[^1].Domain,
                AggregateId = submitted[^1].AggregateId,
            });

        var rejected = await SubmitAsync(metadata);
        var replayed = await SubmitAsync(metadata);
        var accepted = await SubmitAsync(metadata with { IdempotencyKey = freshKey });

        foreach (IResult response in new[] { rejected, replayed })
        {
            Status(response).ShouldBe(400);
            var error = Body<ConversationErrorResult>(response).Errors.ShouldHaveSingleItem();
            error.Code.ShouldBe(ConversationErrorCode.CommandValidationFailed);
            error.IsRetryable.ShouldBeFalse();
        }

        Status(accepted).ShouldBe(successStatus);
        submitted.Select(request => request.IdempotencyKey).ShouldBe([originalKey, originalKey, freshKey]);
        submitted[1].AggregateId.ShouldBe(submitted[0].AggregateId);
        if (create)
        {
            submitted[2].AggregateId.ShouldNotBe(submitted[0].AggregateId);
        }
        else
        {
            submitted[2].AggregateId.ShouldBe(submitted[0].AggregateId);
            var retriedAppend = submitted[2].Payload.Deserialize<AppendMessage>(JsonSerializerOptions.Web).ShouldNotBeNull();
            retriedAppend.PublicCommand.MessageId.ShouldBe(append.MessageId);
        }

        Task<IResult> SubmitAsync(ConversationCommandMetadata attempt) => create
            ? PilotCommands.CreateAsync(Caller(new CreateConversationCommand(attempt)), gateway, token)
            : PilotCommands.AppendAsync(F.Conversation.Value, Caller(append with { Metadata = attempt }), gateway, token);
    }

    [Theory]
    [InlineData("messageId")]
    [InlineData("tenant")]
    [InlineData("domain")]
    [InlineData("aggregate")]
    public async Task CompletedStatusForDifferentCommandKeepsOutcomeUnknown(string mismatchedField)
    {
        const string receipt = "original-receipt";
        var token = TestContext.Current.CancellationToken;
        var gateway = Substitute.For<IEventStoreGatewayClient>();
        var command = new CreateConversationCommand(new F().CommandMetadata(F.Human));
        SubmitCommandRequest request = null!;
        gateway.SubmitCommandAsync(Arg.Do<SubmitCommandRequest>(value => request = value), Arg.Any<CancellationToken>())
            .Returns(new SubmitCommandResponse("original-correlation", MessageId: receipt));
        gateway.GetCommandStatusAsync(receipt, Arg.Any<CancellationToken>()).Returns(_ =>
            new CommandStatusQueryResponse("original-correlation", nameof(CommandStatus.Completed), (int)CommandStatus.Completed,
                MessageId: mismatchedField == "messageId" ? "another-receipt" : receipt)
            {
                TenantId = mismatchedField == "tenant" ? "another-tenant" : request.Tenant,
                Domain = mismatchedField == "domain" ? "another-domain" : request.Domain,
                AggregateId = mismatchedField == "aggregate" ? "another-aggregate" : request.AggregateId,
            });

        var unknown = await PilotCommands.CreateAsync(Caller(command), gateway, token);

        Status(unknown).ShouldBe(503);
        var error = Body<ConversationErrorResult>(unknown).Errors.Single();
        error.Code.ShouldBe(ConversationErrorCode.IdempotencyOutcomeUnknown);
        error.CorrelationId.ShouldBe(command.Metadata.CorrelationId);
        error.IsRetryable.ShouldBeTrue();
        error.ClientAction.ShouldBe(ConversationErrorClientAction.RetrySameRequest);
        await gateway.Received(1).GetCommandStatusAsync(receipt, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("idempotency_conflict", 409, true)]
    [InlineData("idempotency_key_expired", 409, false)]
    [InlineData("idempotency_in_progress", 503, false)]
    [InlineData(null, 503, false)]
    public async Task SubmissionConflictRequiresActualChangedIntent(string? code, int status, bool conflict)
    {
        var gateway = Substitute.For<IEventStoreGatewayClient>();
        gateway.SubmitCommandAsync(Arg.Any<SubmitCommandRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<SubmitCommandResponse>(new EventStoreGatewayException(409, "Conflict", reasonCode: code)));
        var command = new CreateConversationCommand(new F().CommandMetadata(F.Human));
        var error = await PilotCommands.CreateAsync(Caller(command), gateway, TestContext.Current.CancellationToken);
        Status(error).ShouldBe(status);
        Body<ConversationErrorResult>(error).Errors.Single().Code.ShouldBe(conflict
            ? ConversationErrorCode.IdempotencyConflict : ConversationErrorCode.IdempotencyOutcomeUnknown);
    }

    [Theory]
    [InlineData("correlation-body", "correlation-header", "correlation-body")]
    [InlineData("store-private", "correlation-header", "correlation-header")]
    [InlineData("store-private", "tenant-private", "correlation-trace")]
    [InlineData(null, "correlation-header", "correlation-header")]
    [InlineData(null, null, "correlation-trace")]
    public async Task ValidationErrorsSelectASafeCorrelation(string? bodyCorrelation, string? header, string expected)
    {
        var gateway = Substitute.For<IEventStoreGatewayClient>();
        var context = bodyCorrelation is null ? Caller() : Caller(new CreateConversationCommand(
            new ConversationCommandMetadata(SchemaVersion.Current, F.Tenant, F.Human, bodyCorrelation)));
        context.TraceIdentifier = "correlation-trace";
        if (header is not null) context.Request.Headers["X-Correlation-Id"] = header;
        if (bodyCorrelation is null) context.Request.Body = new MemoryStream("{broken"u8.ToArray());

        var response = await PilotCommands.CreateAsync(context, gateway, TestContext.Current.CancellationToken);

        Status(response).ShouldBe(400);
        var error = Body<ConversationErrorResult>(response).Errors.ShouldHaveSingleItem();
        error.Code.ShouldBe(bodyCorrelation is null ? ConversationErrorCode.CommandValidationFailed : ConversationErrorCode.IdempotencyKeyMissing);
        error.CorrelationId.ShouldBe(expected);
        gateway.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task GatewaySubmissionKeepsOriginalCorrelationWhenPublicErrorUsesAFallback()
    {
        var gateway = Substitute.For<IEventStoreGatewayClient>();
        SubmitCommandRequest? submission = null;
        gateway.SubmitCommandAsync(Arg.Do<SubmitCommandRequest>(request => submission = request), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<SubmitCommandResponse>(new EventStoreGatewayException(413, "Payload too large")));
        var command = new CreateConversationCommand(new ConversationCommandMetadata(
            SchemaVersion.Current, F.Tenant, F.Human, "store-private", IdempotencyKey: "create-key"));
        var context = Caller(command);
        context.TraceIdentifier = "correlation-trace";

        var response = await PilotCommands.CreateAsync(context, gateway, TestContext.Current.CancellationToken);

        Status(response).ShouldBe(413);
        submission.ShouldNotBeNull().CorrelationId.ShouldBe(command.Metadata.CorrelationId);
        Body<ConversationErrorResult>(response).Errors.ShouldHaveSingleItem().CorrelationId.ShouldBe(context.TraceIdentifier);
    }

    [Fact]
    public async Task ExpiredReceiptDirectsReconciliationWithoutRetrying()
    {
        var gateway = Substitute.For<IEventStoreGatewayClient>();
        gateway.SubmitCommandAsync(Arg.Any<SubmitCommandRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<SubmitCommandResponse>(new EventStoreGatewayException(409, "Conflict", code: "idempotency_key_expired")));
        var command = new CreateConversationCommand(new F().CommandMetadata(F.Human));

        var response = await PilotCommands.CreateAsync(Caller(command), gateway, TestContext.Current.CancellationToken);

        Status(response).ShouldBe(409);
        var wire = JsonSerializer.Serialize(Body<ConversationErrorResult>(response), JsonSerializerOptions.Web);
        var error = JsonSerializer.Deserialize<ConversationErrorResult>(wire, JsonSerializerOptions.Web)
            .ShouldNotBeNull().Errors.ShouldHaveSingleItem();
        error.Code.ShouldBe(ConversationErrorCode.IdempotencyOutcomeUnknown);
        error.CorrelationId.ShouldBe(command.Metadata.CorrelationId);
        error.IsRetryable.ShouldBeFalse();
        error.ClientAction.ShouldBeNull();
        error.SafeMessage.ShouldNotBeNull().ShouldContain("Reconcile the original conversation and message");
        error.DeveloperGuidance.ShouldBe(error.SafeMessage);
    }

    [Fact]
    public async Task OversizedSubmissionPreservesTheNonRetryableRefusal()
    {
        var gateway = Substitute.For<IEventStoreGatewayClient>();
        gateway.SubmitCommandAsync(Arg.Any<SubmitCommandRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<SubmitCommandResponse>(new EventStoreGatewayException(413, "Payload too large")));
        var command = new CreateConversationCommand(new F().CommandMetadata(F.Human));

        var response = await PilotCommands.CreateAsync(Caller(command), gateway, TestContext.Current.CancellationToken);

        Status(response).ShouldBe(413);
        var error = Body<ConversationErrorResult>(response).Errors.ShouldHaveSingleItem();
        error.Code.ShouldBe(ConversationErrorCode.CommandValidationFailed);
        error.CorrelationId.ShouldBe(command.Metadata.CorrelationId);
        error.IsRetryable.ShouldBeFalse();
        error.ClientAction.ShouldBe(ConversationErrorClientAction.CorrectRequest);
        error.DeveloperGuidance.ShouldNotBeNull().ShouldContain("Reduce the command payload size");
        await gateway.DidNotReceiveWithAnyArgs().GetCommandStatusAsync(default!, TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData("\"conversations\": []", 503)]
    [InlineData("\"conversations\": [null], \"page\": {\"returnedCount\": 1}", 503)]
    [InlineData("\"page\": {\"returnedCount\": 0}", 503)]
    [InlineData("\"conversations\": null, \"page\": {\"returnedCount\": 0}", 503)]
    [InlineData("\"conversations\": [], \"page\": {\"returnedCount\": 1}", 503)]
    [InlineData("\"conversations\": [], \"page\": {\"returnedCount\": 0}", 200)]
    public async Task OnlyAWellFormedOwnerListIsAvailable(string listFields, int expectedStatus)
    {
        var gateway = Substitute.For<IEventStoreGatewayClient>();
        var data = $$"""
            {"schemaVersion": 1, "freshnessState": "Current", "reasonCode": "current", "safeNextAction": "Ready", {{listFields}}}
            """;
        gateway.SubmitQueryAsync<JsonElement>(Arg.Any<SubmitQueryRequest>(), null, Arg.Any<CancellationToken>())
            .Returns(new EventStoreQueryResult<JsonElement>("correlation", JsonSerializer.Deserialize<JsonElement>(data), false, null));

        var response = await PilotQueries.ListAsync(Caller(), gateway, TestContext.Current.CancellationToken);

        Status(response).ShouldBe(expectedStatus);
        Body<ConversationListResult>(response).FreshnessState.ShouldBe(expectedStatus == 200 ? ProjectionTrustState.Current : ProjectionTrustState.Unavailable);
    }

    [Fact]
    public async Task InvalidListPageIsHiddenBeforeDispatch()
    {
        var gateway = Substitute.For<IEventStoreGatewayClient>();
        var context = Caller();
        context.Request.QueryString = new("?pageSize=invalid");

        var response = await PilotQueries.ListAsync(context, gateway, TestContext.Current.CancellationToken);

        Status(response).ShouldBe(200);
        Body<ConversationListResult>(response).FreshnessState.ShouldBe(ProjectionTrustState.Forbidden);
        gateway.ReceivedCalls().ShouldBeEmpty();
    }

    public static IEnumerable<object[]> PilotReadScopeHeaderCases()
    {
        string[] routes = ["detail", "list"];
        string[] scenarios =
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
            foreach (string scenario in scenarios)
            {
                yield return [route, scenario];
            }
        }
    }

    [Theory]
    [MemberData(nameof(PilotReadScopeHeaderCases))]
    public async Task PilotReadsShouldEnforceOptionalScopeHeadersBeforeGatewayDispatch(string route, string scenario)
    {
        var context = Caller();
        ApplyScopeHeaders(context, scenario);
        var gateway = Substitute.For<IEventStoreGatewayClient>();
        var freshness = new ProjectionFreshnessV1(SchemaVersion.Current, "pos:0000000001", 1, F.At, F.At, TimeSpan.Zero,
            false, ProjectionTrustState.Current, ProjectionFreshnessReasonCode.Current);
        var details = new ConversationDetailsV1(SchemaVersion.Current, F.Tenant, F.Conversation, freshness, "Open", "Secret Label");
        var visibleDetail = ConversationDetailResult.Visible(SchemaVersion.Current, details, "Ready.");
        gateway.SubmitQueryAsync<ConversationDetailResult>(Arg.Any<SubmitQueryRequest>(), null, Arg.Any<CancellationToken>())
            .Returns(new EventStoreQueryResult<ConversationDetailResult>("correlation", visibleDetail, false, null));
        var listPayload = JsonSerializer.SerializeToElement(
            new ConversationListResult(SchemaVersion.Current, ProjectionTrustState.Current, ProjectionFreshnessReasonCode.Current,
                [new ConversationSummaryV1(SchemaVersion.Current, F.Tenant, F.Conversation, freshness, "Open", Label: "Secret Label")],
                new ConversationPageMetadata(1), "Ready."),
            JsonSerializerOptions.Web);
        gateway.SubmitQueryAsync<JsonElement>(Arg.Any<SubmitQueryRequest>(), null, Arg.Any<CancellationToken>())
            .Returns(new EventStoreQueryResult<JsonElement>("correlation", listPayload, false, null));

        IResult response = route == "detail"
            ? await PilotQueries.DetailAsync(F.Conversation.Value, context, gateway, TestContext.Current.CancellationToken)
            : await PilotQueries.ListAsync(context, gateway, TestContext.Current.CancellationToken);

        bool allowed = scenario is "omitted" or "matching" or "matching-tenant-only" or "matching-caller-only";
        if (allowed)
        {
            Status(response).ShouldBe(200);
            gateway.ReceivedCalls().ShouldNotBeEmpty();
            if (route == "detail")
            {
                Body<ConversationDetailResult>(response).Details.ShouldNotBeNull().ConversationId.ShouldBe(F.Conversation);
            }
            else
            {
                Body<ConversationListResult>(response).Conversations.ShouldHaveSingleItem().ConversationId.ShouldBe(F.Conversation);
            }

            return;
        }

        gateway.ReceivedCalls().ShouldBeEmpty();
        string serialized = JsonSerializer.Serialize(((IValueHttpResult)response).Value, JsonSerializerOptions.Web);
        serialized.ShouldNotContain(F.Tenant.Value, Case.Insensitive);
        serialized.ShouldNotContain(F.Conversation.Value, Case.Insensitive);
        serialized.ShouldNotContain("Secret Label", Case.Insensitive);
        if (route == "detail")
        {
            Status(response).ShouldBe(404);
            Body<ConversationDetailResult>(response).ShouldBe(ConversationDetailResult.Hidden(SchemaVersion.Current));
        }
        else
        {
            Status(response).ShouldBe(200);
            var actual = Body<ConversationListResult>(response);
            var expected = ConversationListResult.Hidden(SchemaVersion.Current);
            actual.SchemaVersion.ShouldBe(expected.SchemaVersion);
            actual.FreshnessState.ShouldBe(expected.FreshnessState);
            actual.ReasonCode.ShouldBe(expected.ReasonCode);
            actual.Conversations.ShouldBeEmpty();
            actual.Page.ShouldBe(expected.Page);
            actual.SafeNextAction.ShouldBe(expected.SafeNextAction);
        }
    }

    public static IEnumerable<object[]> PilotCommandScopeHeaderCases()
    {
        foreach (string route in new[] { "create", "append" })
        {
            foreach (object[] readCase in PilotReadScopeHeaderCases())
            {
                if ((string)readCase[0] == "detail")
                {
                    yield return [route, readCase[1]];
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(PilotCommandScopeHeaderCases))]
    public async Task PilotCommandsShouldEnforceOptionalScopeHeadersBeforeGatewayDispatch(string route, string scenario)
    {
        var gateway = Substitute.For<IEventStoreGatewayClient>();
        SubmitCommandRequest? sent = null;
        gateway.SubmitCommandAsync(Arg.Do<SubmitCommandRequest>(r => sent = r), Arg.Any<CancellationToken>())
            .Returns(new SubmitCommandResponse("correlation", MessageId: "receipt-scope"));
        gateway.GetCommandStatusAsync("receipt-scope", Arg.Any<CancellationToken>())
            .Returns(_ => new CommandStatusQueryResponse("correlation", nameof(CommandStatus.Completed), (int)CommandStatus.Completed, MessageId: "receipt-scope")
            {
                Domain = sent!.Domain,
                AggregateId = sent.AggregateId,
                TenantId = sent.Tenant,
            });

        IResult response;
        if (route == "create")
        {
            var command = new CreateConversationCommand(new F().CommandMetadata(F.Human));
            var context = Caller(command);
            ApplyScopeHeaders(context, scenario);
            response = await PilotCommands.CreateAsync(context, gateway, TestContext.Current.CancellationToken);
        }
        else
        {
            var command = new AppendMessageCommand(new F().CommandMetadata(F.Human), F.Conversation, new("message-scope"), F.Human, "message");
            var context = Caller(command);
            ApplyScopeHeaders(context, scenario);
            response = await PilotCommands.AppendAsync(F.Conversation.Value, context, gateway, TestContext.Current.CancellationToken);
        }

        bool allowed = scenario is "omitted" or "matching" or "matching-tenant-only" or "matching-caller-only";
        if (allowed)
        {
            Status(response).ShouldBe(route == "create" ? 201 : 202);
            gateway.ReceivedCalls().ShouldNotBeEmpty();
            return;
        }

        Status(response).ShouldBe(403);
        Body<ConversationErrorResult>(response).Errors.ShouldHaveSingleItem().Code.ShouldBe(ConversationErrorCode.TenantContextMismatch);
        gateway.ReceivedCalls().ShouldBeEmpty();
    }

    private static void ApplyScopeHeaders(DefaultHttpContext context, string scenario)
    {
        switch (scenario)
        {
            case "omitted":
                break;
            case "matching":
                context.Request.Headers["X-Tenant-Id"] = F.Tenant.Value;
                context.Request.Headers["X-Caller-Principal-Id"] = "subject-one";
                break;
            case "matching-tenant-only":
                context.Request.Headers["X-Tenant-Id"] = F.Tenant.Value;
                break;
            case "matching-caller-only":
                context.Request.Headers["X-Caller-Principal-Id"] = "subject-one";
                break;
            case "mismatched-tenant":
                context.Request.Headers["X-Tenant-Id"] = "other-tenant";
                context.Request.Headers["X-Caller-Principal-Id"] = "subject-one";
                break;
            case "mismatched-caller":
                context.Request.Headers["X-Tenant-Id"] = F.Tenant.Value;
                context.Request.Headers["X-Caller-Principal-Id"] = "subject-other";
                break;
            case "mismatched-tenant-only":
                context.Request.Headers["X-Tenant-Id"] = "other-tenant";
                break;
            case "mismatched-caller-only":
                context.Request.Headers["X-Caller-Principal-Id"] = "subject-other";
                break;
            case "empty-tenant":
                context.Request.Headers["X-Tenant-Id"] = string.Empty;
                context.Request.Headers["X-Caller-Principal-Id"] = "subject-one";
                break;
            case "whitespace-caller":
                context.Request.Headers["X-Tenant-Id"] = F.Tenant.Value;
                context.Request.Headers["X-Caller-Principal-Id"] = "   ";
                break;
            case "case-mismatched-tenant":
                context.Request.Headers["X-Tenant-Id"] = F.Tenant.Value.ToUpperInvariant();
                context.Request.Headers["X-Caller-Principal-Id"] = "subject-one";
                break;
            case "case-mismatched-caller":
                context.Request.Headers["X-Tenant-Id"] = F.Tenant.Value;
                context.Request.Headers["X-Caller-Principal-Id"] = "SUBJECT-ONE";
                break;
            case "comma-joined-tenant":
                context.Request.Headers["X-Tenant-Id"] = $"{F.Tenant.Value}, {F.Tenant.Value}";
                context.Request.Headers["X-Caller-Principal-Id"] = "subject-one";
                break;
            case "comma-joined-caller":
                context.Request.Headers["X-Tenant-Id"] = F.Tenant.Value;
                context.Request.Headers["X-Caller-Principal-Id"] = "subject-one, subject-one";
                break;
            case "repeated-identical-tenant":
                context.Request.Headers["X-Tenant-Id"] = new Microsoft.Extensions.Primitives.StringValues([F.Tenant.Value, F.Tenant.Value]);
                context.Request.Headers["X-Caller-Principal-Id"] = "subject-one";
                break;
            case "repeated-differing-tenant":
                context.Request.Headers["X-Tenant-Id"] = new Microsoft.Extensions.Primitives.StringValues([F.Tenant.Value, "other-tenant"]);
                context.Request.Headers["X-Caller-Principal-Id"] = "subject-one";
                break;
            case "repeated-identical-caller":
                context.Request.Headers["X-Tenant-Id"] = F.Tenant.Value;
                context.Request.Headers["X-Caller-Principal-Id"] = new Microsoft.Extensions.Primitives.StringValues(["subject-one", "subject-one"]);
                break;
            case "repeated-differing-caller":
                context.Request.Headers["X-Tenant-Id"] = F.Tenant.Value;
                context.Request.Headers["X-Caller-Principal-Id"] = new Microsoft.Extensions.Primitives.StringValues(["subject-one", "subject-other"]);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(scenario));
        }
    }

    [Fact]
    public async Task AppendAllocatesOccurrenceAndRetainsSubmittedTimeAsIntent()
    {
        var gateway = Substitute.For<IEventStoreGatewayClient>();
        var request = new AppendMessageCommand(new F().CommandMetadata(F.Human), F.Conversation, new("message-one"), F.Human,
            "message", OperationTimestamp: DateTimeOffset.UtcNow.AddYears(10));
        SubmitCommandRequest? sent = null;
        gateway.SubmitCommandAsync(Arg.Do<SubmitCommandRequest>(r => sent = r), Arg.Any<CancellationToken>())
            .Returns(new SubmitCommandResponse("correlation"));
        var before = DateTimeOffset.UtcNow;
        await PilotCommands.AppendAsync(F.Conversation.Value, Caller(request), gateway, TestContext.Current.CancellationToken);
        var occurred = sent.ShouldNotBeNull().Payload.Deserialize<AppendMessage>(JsonSerializerOptions.Web).ShouldNotBeNull();
        occurred.PostedAt.ShouldBeInRange(before, DateTimeOffset.UtcNow);
        occurred.PublicCommand.OperationTimestamp.ShouldBe(request.OperationTimestamp);
    }

    [Theory]
    [InlineData(false, 400)]
    [InlineData(true, 403)]
    public async Task DeniedFreshAppendNeverReachesTheGateway(bool foreignCaller, int expectedStatus)
    {
        var gateway = Substitute.For<IEventStoreGatewayClient>();
        var metadata = new F().CommandMetadata(F.Human) with { IdempotencyKey = foreignCaller ? "foreign-key" : null };
        var command = new AppendMessageCommand(metadata, F.Conversation, new("fresh-denied-message"), F.Human, "message");
        var context = Caller(command);
        if (foreignCaller)
        {
            context.User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim("sub", "another-subject"), new Claim("tid", "another-tenant")], "authenticated"));
        }

        var denied = await PilotCommands.AppendAsync(F.Conversation.Value, context, gateway, TestContext.Current.CancellationToken);

        Status(denied).ShouldBe(expectedStatus);
        Body<ConversationErrorResult>(denied).Errors.Single().Code.ShouldBe(foreignCaller
            ? ConversationErrorCode.TenantContextMismatch : ConversationErrorCode.IdempotencyKeyMissing);
        gateway.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task ReadCorrelationFollowsTheAuthenticatedRequestThroughTheGateway()
    {
        var context = Caller();
        context.Request.Headers.Authorization = "Bearer caller";
        context.Request.Headers["X-Correlation-ID"] = "original-correlation";
        var transport = new Hexalith.Conversations.Server.Tests.Agents.StubHttpHandler((request, _) =>
        {
            request.Headers.GetValues("X-Correlation-ID").ShouldBe(["original-correlation"]);
            request.Headers.Authorization!.ToString().ShouldBe("Bearer caller");
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        });
        using var client = new HttpClient(new pilot::Hexalith.Conversations.Api.HumanGatewayBearerHandler(
            new HttpContextAccessor { HttpContext = context }) { InnerHandler = transport });
        using var response = await client.PostAsync(new Uri("http://gateway/query"), null, TestContext.Current.CancellationToken);
        response.IsSuccessStatusCode.ShouldBeTrue();
        context.Response.Headers["X-Correlation-ID"].ToString().ShouldBe("original-correlation");
    }

    private static DefaultHttpContext Caller(object? command = null)
    {
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "subject-one"), new Claim("tid", F.Tenant.Value)], "authenticated")),
        };
        context.Request.Method = command is null ? "GET" : "POST";
        if (command is not null)
            context.Request.Body = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(command, JsonSerializerOptions.Web));
        return context;
    }

    private static int? Status(IResult result) => ((IStatusCodeHttpResult)result).StatusCode;

    private static T Body<T>(IResult result) => ((IValueHttpResult)result).Value.ShouldBeOfType<T>();
}
