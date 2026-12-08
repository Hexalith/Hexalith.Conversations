// <copyright file="ConversationTelemetryLogEntry.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

namespace Hexalith.Conversations.Server.Tests.Diagnostics;

/// <summary>
/// Represents one log record captured from the host OpenTelemetry logging exporter pipeline.
/// </summary>
/// <param name="CategoryName">The logger category name.</param>
/// <param name="FormattedMessage">The formatted log message.</param>
/// <param name="Body">The raw log body, if present.</param>
/// <param name="ExceptionText">The complete exported exception text, if present.</param>
/// <param name="Attributes">The structured log attributes.</param>
/// <param name="ScopeAttributes">The flattened log scope attributes.</param>
internal sealed record ConversationTelemetryLogEntry(
    string CategoryName,
    string FormattedMessage,
    string? Body,
    string? ExceptionText,
    IReadOnlyDictionary<string, string> Attributes,
    IReadOnlyList<KeyValuePair<string, string>> ScopeAttributes);
