// <copyright file="ConversationProjectionTelemetryServiceCollectionExtensions.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using Hexalith.Conversations.Server.Publication;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using OpenTelemetry.Metrics;

namespace Hexalith.Conversations.Server.Diagnostics;

/// <summary>
/// Registers projection freshness and publication-failure telemetry services.
/// </summary>
public static class ConversationProjectionTelemetryServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IConversationProjectionTelemetry"/> and <see cref="ConversationPublicationService"/>
    /// as singletons and subscribes the <c>Hexalith.Conversations</c> meter on the host OpenTelemetry
    /// <see cref="MeterProvider"/>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddConversationProjectionTelemetry(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddSingleton<IConversationProjectionTelemetry, ConversationProjectionTelemetry>();
        services.TryAddSingleton<ConversationPublicationService>();
        services.ConfigureOpenTelemetryMeterProvider(static metrics => metrics.AddMeter(ConversationTelemetryDefinitions.MeterName));
        return services;
    }
}
