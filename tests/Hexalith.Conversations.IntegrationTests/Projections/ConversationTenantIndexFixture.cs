// <copyright file="ConversationTenantIndexFixture.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Text.Json.Nodes;

using Hexalith.EventStore.Client.Projections;

namespace Hexalith.Conversations.IntegrationTests.Projections;

/// <summary>Seeds an independently established complete empty index for test scenarios that start with coverage.</summary>
internal static class ConversationTenantIndexFixture
{
    /// <summary>Installs the persisted Ready shape without using tenant delivery or a production recovery path.</summary>
    internal static async Task SeedReadyAsync(
        IReadModelStore store, string stateStoreName, string key, CancellationToken cancellationToken)
    {
        JsonObject ready = new()
        {
            ["schemaVersion"] = 2,
            ["lifecycle"] = 2,
            ["watermarks"] = new JsonObject(),
            ["summaries"] = new JsonArray(),
            ["dispatches"] = new JsonObject(),
        };

        (await store.TrySaveAsync(stateStoreName, key, ready, string.Empty, cancellationToken)).ShouldBeTrue();
    }
}
