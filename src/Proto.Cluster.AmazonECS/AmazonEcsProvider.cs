// -----------------------------------------------------------------------
// <copyright file="AmazonEcsProvider.cs" company="Asynkron AB">
//      Copyright (C) 2015-2025 Asynkron AB All rights reserved
// </copyright>
// -----------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Amazon.ECS;
using JetBrains.Annotations;
using Microsoft.Extensions.Logging;
using Proto.Utils;

namespace Proto.Cluster.AmazonECS;

[PublicAPI]
public class AmazonEcsProvider : BaseClusterProvider
{
    private static readonly ILogger _logger = Log.CreateLogger<AmazonEcsProvider>();
    private readonly IAmazonECS _client;
    private readonly AmazonEcsProviderConfig _config;
    private readonly string _ecsClusterName;
    private readonly string _taskArn;
    private readonly int? _advertisedPort;
    private readonly string _advertisedHost;

    public AmazonEcsProvider(IAmazonECS client, string ecsClusterName, string taskArn, AmazonEcsProviderConfig config, int? advertisedPort, string advertisedHost)
    {
        _ecsClusterName = ecsClusterName;
        _client = client;
        _config = config;
        _taskArn = taskArn;
        _advertisedPort = advertisedPort;
        _advertisedHost = advertisedHost;
    }

    protected override ILogger Logger => _logger;

    public override async Task ShutdownAsync(bool graceful) => await DeregisterMemberAsync().ConfigureAwait(false);

    protected override async Task RegisterMemberInner()
    {
        Logger.RegisteringService(_taskArn, _address);

        var tags = new Dictionary<string, string>
        {
            [ProtoLabels.LabelCluster] = _clusterName,
            [ProtoLabels.LabelPort] = (_advertisedPort ?? _port).ToString(),
            [ProtoLabels.LabelMemberId] = _cluster.System.Id,
        };

        if (!string.IsNullOrEmpty(_advertisedHost))
        {
            tags[ProtoLabels.LabelHost] = _advertisedHost;
        }

        foreach (var kind in _kinds)
        {
            var labelKey = $"{ProtoLabels.LabelKind}-{kind}";
            tags.TryAdd(labelKey, "true");
        }

        try
        {
            await _client.UpdateMetadata(_taskArn, tags).ConfigureAwait(false);
        }
        catch (Exception x)
        {
            Logger.FailedToUpdateMetadata(x);
        }
    }

    protected override void StartClusterMonitor() =>
        _ = SafeTask.Run(async () =>
            {
                while (!_cluster.System.Shutdown.IsCancellationRequested)
                {
                    Logger.CallingEcsApi(_config.DebugLogLevel);

                    try
                    {
                        var members = await _client.GetMembers(_ecsClusterName, _taskArn).ConfigureAwait(false);

                        if (members != null)
                        {
                            Logger.GotMembers(_config.DebugLogLevel, members.Length);
                            _cluster.MemberList.UpdateClusterTopology(members);
                        }
                        else
                        {
                            Logger.NoMembersFromEcs();
                        }
                    }
                    catch (Exception x)
                    {
                        Logger.FailedToGetMembers(x);
                    }

                    // Wait before polling ECS again for cluster membership changes
                    await Task.Delay(TimeSpan.FromSeconds(_config.PollIntervalSeconds)).ConfigureAwait(false);
                }
            }
        );

    private async Task DeregisterMemberAsync()
    {
        var logger = Logger;
        await Retry.Try(DeregisterMemberInner, onError: OnError, onFailed: OnFailed).ConfigureAwait(false);

        void OnError(int attempt, Exception exception) =>
            logger.DeregisterAttemptFailed(exception);

        void OnFailed(Exception exception) => logger.DeregisterFailed(exception);
    }

    private async Task DeregisterMemberInner()
    {
        Logger.UnregisteringService(_taskArn, _address);

        try
        {
            await _client.ClearMetadata(_taskArn).ConfigureAwait(false);
        }
        // ECS refuses to untag a stopped task - and GetMembers already skips it, so it's deregistered regardless
        catch (AmazonECSException x) when (x.Message.Contains("task is stopped", StringComparison.OrdinalIgnoreCase))
        {
            Logger.TaskAlreadyStopped(_taskArn);
        }
    }
}
