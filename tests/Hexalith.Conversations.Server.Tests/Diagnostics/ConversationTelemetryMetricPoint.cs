// <copyright file="ConversationTelemetryMetricPoint.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

namespace Hexalith.Conversations.Server.Tests.Diagnostics;

/// <summary>
/// Represents one metric point captured from the host OpenTelemetry exporter pipeline.
/// </summary>
/// <param name="MeterName">The meter name that emitted the instrument.</param>
/// <param name="InstrumentName">The instrument name.</param>
/// <param name="Value">The exported long sum value.</param>
/// <param name="Tags">The exported attribute key-value pairs.</param>
internal sealed record ConversationTelemetryMetricPoint(
    string MeterName,
    string InstrumentName,
    long Value,
    IReadOnlyDictionary<string, string> Tags);
