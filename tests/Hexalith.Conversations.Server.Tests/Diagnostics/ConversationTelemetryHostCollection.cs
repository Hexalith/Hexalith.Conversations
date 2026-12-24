// <copyright file="ConversationTelemetryHostCollection.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using Xunit;

namespace Hexalith.Conversations.Server.Tests.Diagnostics;

/// <summary>
/// Isolates the host's process-wide OpenTelemetry subscription from other tests
/// that publish metrics under the same Conversations meter name.
/// </summary>
[CollectionDefinition(DisableParallelization = true)]
public sealed class ConversationTelemetryHostCollection;
