// <copyright file="DerivedKeyPersistedTypeResolver.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using Hexalith.Conversations.Server.Projections;

namespace Hexalith.Conversations.Server.Tests.Projections;

/// <summary>Simulates a store resolver that publishes the persisted model metadata but not the read surrogates.</summary>
internal sealed class DerivedKeyPersistedTypeResolver : IJsonTypeInfoResolver
{
    private readonly DefaultJsonTypeInfoResolver _fallback = new();

    /// <inheritdoc/>
    public JsonTypeInfo? GetTypeInfo(Type type, JsonSerializerOptions options)
        => type == typeof(ConversationProjectionIndexLookupResult) || type == typeof(ConversationPageValidationRecord)
            ? null
            : _fallback.GetTypeInfo(type, options);
}
