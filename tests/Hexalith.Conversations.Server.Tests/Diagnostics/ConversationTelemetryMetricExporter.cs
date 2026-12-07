// <copyright file="ConversationTelemetryMetricExporter.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Collections.Concurrent;

using OpenTelemetry;
using OpenTelemetry.Metrics;

namespace Hexalith.Conversations.Server.Tests.Diagnostics;

/// <summary>
/// Captures exported OpenTelemetry metric points for a single meter name at the host exporter boundary.
/// </summary>
/// <param name="meterName">The meter name to capture.</param>
internal sealed class ConversationTelemetryMetricExporter(string meterName) : BaseExporter<Metric>
{
    private readonly string _meterName = meterName ?? throw new ArgumentNullException(nameof(meterName));

    /// <summary>
    /// Gets the exported metric points captured so far.
    /// </summary>
    internal ConcurrentQueue<ConversationTelemetryMetricPoint> Points { get; } = new();

    /// <inheritdoc />
    public override ExportResult Export(in Batch<Metric> batch)
    {
        foreach (Metric metric in batch)
        {
            if (!string.Equals(metric.MeterName, _meterName, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (ref readonly MetricPoint point in metric.GetMetricPoints())
            {
                Dictionary<string, string> tags = new(StringComparer.Ordinal);
                foreach (KeyValuePair<string, object?> tag in point.Tags)
                {
                    tags[tag.Key] = tag.Value?.ToString() ?? string.Empty;
                }

                Points.Enqueue(new ConversationTelemetryMetricPoint(
                    metric.MeterName,
                    metric.Name,
                    point.GetSumLong(),
                    tags));
            }
        }

        return ExportResult.Success;
    }
}
