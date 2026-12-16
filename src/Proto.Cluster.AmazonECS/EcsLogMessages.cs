// -----------------------------------------------------------------------
// <copyright file="EcsLogMessages.cs" company="Asynkron AB">
//      Copyright (C) 2015-2025 Asynkron AB All rights reserved
// </copyright>
// -----------------------------------------------------------------------

using System;
using System.Net;
using System.Net.Http;
using Microsoft.Extensions.Logging;

namespace Proto.Cluster.AmazonECS;

internal static partial class EcsLogMessages
{
    // EcsUtils
    [LoggerMessage(EventId = 0, Level = LogLevel.Warning, Message = "Own task {Arn} not found in ECS")]
    internal static partial void OwnTaskNotFound(this ILogger logger, string arn);

    [LoggerMessage(EventId = 1, Level = LogLevel.Debug, Message = "Skipping Task {Arn}, in group {Group}")]
    internal static partial void SkippingTaskOtherGroup(this ILogger logger, string arn, string group);

    [LoggerMessage(EventId = 2, Level = LogLevel.Debug, Message = "Skipping Task {Arn}, {Status}")]
    internal static partial void SkippingTaskStopped(this ILogger logger, string arn, string status);

    [LoggerMessage(EventId = 3, Level = LogLevel.Debug, Message = "Skipping Task {Arn}, no Proto Tags found")]
    internal static partial void SkippingTaskNoProtoTags(this ILogger logger, string arn);

    [LoggerMessage(EventId = 4, Level = LogLevel.Warning, Message = "Skipping Task {Arn}, no network information found")]
    internal static partial void SkippingTaskNoNetwork(this ILogger logger, string arn);

    // AmazonEcsProvider
    [LoggerMessage(EventId = 10, Level = LogLevel.Information,
        Message = "[Cluster][AmazonEcsProvider] Registering service {PodName} on {PodIp}")]
    internal static partial void RegisteringService(this ILogger logger, string podName, string podIp);

    [LoggerMessage(EventId = 11, Level = LogLevel.Error, Message = "Failed to update metadata")]
    internal static partial void FailedToUpdateMetadata(this ILogger logger, Exception exception);

    // Level comes from AmazonEcsProviderConfig.DebugLogLevel
    [LoggerMessage(EventId = 12, Message = "Calling ECS API")]
    internal static partial void CallingEcsApi(this ILogger logger, LogLevel level);

    [LoggerMessage(EventId = 13, Message = "Got members {Members}")]
    internal static partial void GotMembers(this ILogger logger, LogLevel level, int members);

    [LoggerMessage(EventId = 14, Level = LogLevel.Warning, Message = "Failed to get members from ECS")]
    internal static partial void NoMembersFromEcs(this ILogger logger);

    [LoggerMessage(EventId = 15, Level = LogLevel.Error, Message = "Failed to get members from ECS")]
    internal static partial void FailedToGetMembers(this ILogger logger, Exception exception);

    [LoggerMessage(EventId = 16, Level = LogLevel.Warning, Message = "Failed to deregister service")]
    internal static partial void DeregisterAttemptFailed(this ILogger logger, Exception exception);

    [LoggerMessage(EventId = 17, Level = LogLevel.Error, Message = "Failed to deregister service")]
    internal static partial void DeregisterFailed(this ILogger logger, Exception exception);

    [LoggerMessage(EventId = 18, Level = LogLevel.Information,
        Message = "[Cluster][AmazonEcsProvider] Unregistering service {PodName} on {PodIp}")]
    internal static partial void UnregisteringService(this ILogger logger, string podName, string podIp);

    [LoggerMessage(EventId = 19, Level = LogLevel.Information,
        Message = "[Cluster][AmazonEcsProvider] Task {PodName} already stopped")]
    internal static partial void TaskAlreadyStopped(this ILogger logger, string podName);

    // AwsEcsContainerMetadataHttpClient
    [LoggerMessage(EventId = 20, Level = LogLevel.Information,
        Message = "[AwsEcsContainerMetadataHttpClient] got metadata for container {Metadata}")]
    internal static partial void GotContainerMetadata(this ILogger logger, string metadata);

    [LoggerMessage(EventId = 21, Level = LogLevel.Information,
        Message = "[AwsEcsContainerMetadataHttpClient] got metadata for task {Metadata}")]
    internal static partial void GotTaskMetadata(this ILogger logger, string metadata);

    [LoggerMessage(EventId = 22, Level = LogLevel.Error,
        Message = "[AwsEcsContainerMetadataHttpClient] failed to get Metadata {Url}")]
    internal static partial void FailedToGetMetadata(this ILogger logger, string url);

    [LoggerMessage(EventId = 23, Level = LogLevel.Error,
        Message = "[AwsEcsContainerMetadataHttpClient] failed to get Metadata {Url}")]
    internal static partial void FailedToGetMetadata(this ILogger logger, Exception exception, string url);

    [LoggerMessage(EventId = 24, Level = LogLevel.Error,
        Message = "[AwsEcsContainerMetadataHttpClient] failed to get Host Private IPv4 Address")]
    internal static partial void FailedToGetHostPrivateIp(this ILogger logger, Exception exception);

    [LoggerMessage(EventId = 25, Level = LogLevel.Error,
        Message = "[AwsEcsContainerMetadataHttpClient] failed to get Host Public IPv4 Address")]
    internal static partial void FailedToGetHostPublicIp(this ILogger logger, Exception exception);

    [LoggerMessage(EventId = 26, Level = LogLevel.Error,
        Message = "Failed to execute HTTP request. Method: {Method}, Request URI: {RequestUri}, Status code: {StatusCode}")]
    internal static partial void HttpRequestFailed(this ILogger logger, HttpMethod method, Uri requestUri,
        HttpStatusCode statusCode);

    [LoggerMessage(EventId = 27, Level = LogLevel.Error, Message = "Failed to get AWS metadata response")]
    internal static partial void FailedToGetMetadataResponse(this ILogger logger, Exception exception);
}
