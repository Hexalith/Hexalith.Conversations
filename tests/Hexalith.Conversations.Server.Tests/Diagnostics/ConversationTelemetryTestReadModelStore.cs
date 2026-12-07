// <copyright file="ConversationTelemetryTestReadModelStore.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using Hexalith.EventStore.Client.Projections;
using Hexalith.EventStore.Testing.Fakes;

namespace Hexalith.Conversations.Server.Tests.Diagnostics;

/// <summary>
/// Wraps <see cref="InMemoryReadModelStore"/> with an optional fault injection hook on read operations.
/// </summary>
/// <param name="inner">The backing in-memory read-model store.</param>
internal sealed class ConversationTelemetryTestReadModelStore(InMemoryReadModelStore inner)
    : IReadModelStore, IReadModelExpiringStore
{
    private readonly InMemoryReadModelStore _inner = inner ?? throw new ArgumentNullException(nameof(inner));

    /// <summary>
    /// Gets or sets an optional exception thrown on <see cref="GetAsync{TValue}"/> and <see cref="GetCompactedAsync{TValue}"/>.
    /// </summary>
    public Exception? GetException { get; set; }

    /// <inheritdoc />
    public Task<ReadModelEntry<TValue>> GetAsync<TValue>(
        string storeName,
        string key,
        CancellationToken cancellationToken = default)
        where TValue : class
    {
        if (GetException is not null)
        {
            return Task.FromException<ReadModelEntry<TValue>>(GetException);
        }

        return _inner.GetAsync<TValue>(storeName, key, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ReadModelEntry<TValue>> GetCompactedAsync<TValue>(
        string storeName,
        string key,
        CancellationToken cancellationToken = default)
        where TValue : class
    {
        if (GetException is not null)
        {
            return Task.FromException<ReadModelEntry<TValue>>(GetException);
        }

        return _inner.GetCompactedAsync<TValue>(storeName, key, cancellationToken);
    }

    /// <inheritdoc />
    public Task SaveAsync<TValue>(
        string storeName,
        string key,
        TValue value,
        CancellationToken cancellationToken = default)
        where TValue : class
        => _inner.SaveAsync(storeName, key, value, cancellationToken);

    /// <inheritdoc />
    public Task<bool> TrySaveAsync<TValue>(
        string storeName,
        string key,
        TValue value,
        string etag,
        CancellationToken cancellationToken = default)
        where TValue : class
        => _inner.TrySaveAsync(storeName, key, value, etag, cancellationToken);

    /// <inheritdoc />
    public Task<bool> TrySaveWithTimeToLiveAsync<TValue>(
        string storeName,
        string key,
        TValue value,
        string etag,
        TimeSpan timeToLive,
        CancellationToken cancellationToken = default)
        where TValue : class
        => _inner.TrySaveWithTimeToLiveAsync(storeName, key, value, etag, timeToLive, cancellationToken);
}
