// <copyright file="ConversationTelemetryLogExporter.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Collections.Concurrent;

using OpenTelemetry;
using OpenTelemetry.Logs;

namespace Hexalith.Conversations.Server.Tests.Diagnostics;

/// <summary>
/// Captures exported OpenTelemetry log records at the host exporter boundary.
/// </summary>
internal sealed class ConversationTelemetryLogExporter : BaseExporter<LogRecord>
{
    /// <summary>
    /// Gets the exported log records captured so far.
    /// </summary>
    internal ConcurrentQueue<ConversationTelemetryLogEntry> Entries { get; } = new();

    /// <inheritdoc />
    public override ExportResult Export(in Batch<LogRecord> batch)
    {
        foreach (LogRecord record in batch)
        {
            Dictionary<string, string> attributes = new(StringComparer.Ordinal);
            foreach (KeyValuePair<string, object?> attribute in record.Attributes ?? [])
            {
                attributes[attribute.Key] = attribute.Value?.ToString() ?? string.Empty;
            }

            List<KeyValuePair<string, string>> scopeAttributes = [];
            record.ForEachScope(static (scope, target) =>
            {
                foreach (KeyValuePair<string, object?> field in scope)
                {
                    target.Add(new KeyValuePair<string, string>(field.Key, field.Value?.ToString() ?? string.Empty));
                }
            }, scopeAttributes);

            Entries.Enqueue(new ConversationTelemetryLogEntry(
                record.CategoryName ?? string.Empty,
                record.FormattedMessage ?? string.Empty,
                record.Body,
                record.Exception?.ToString(),
                attributes,
                scopeAttributes));
        }

        return ExportResult.Success;
    }
}
