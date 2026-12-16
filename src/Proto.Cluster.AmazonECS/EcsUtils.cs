// -----------------------------------------------------------------------
// <copyright file="EcsUtils.cs" company="Asynkron AB">
//      Copyright (C) 2015-2025 Asynkron AB All rights reserved
// </copyright>
// -----------------------------------------------------------------------

#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Amazon.ECS;
using Amazon.ECS.Model;
using Microsoft.Extensions.Logging;
using Task = Amazon.ECS.Model.Task;
using Tag = Amazon.ECS.Model.Tag;

namespace Proto.Cluster.AmazonECS;

public static class EcsUtils
{
    private static readonly ILogger Logger = Log.CreateLogger(typeof(EcsUtils).FullName!);

    /// Only tasks in the same group as ownTaskArn - one ECS service - can be members: stacks share an ECS cluster,
    /// and a grain placed on another stack's task would run against that stack's tables
    public static async Task<Member[]?> GetMembers(this IAmazonECS c, string ecsClusterName, string ownTaskArn)
    {
        // ListTasks only gives tasks desired RUNNING by default - a task being replaced is desired STOPPED while it
        // still runs (and serves), so both are listed. Stopped tasks are filtered on LastStatus below
        var arns = new List<string>();

        foreach (var desired in new[] { DesiredStatus.RUNNING, DesiredStatus.STOPPED })
        {
            string? next = null;

            do
            {
                var page = await c.ListTasksAsync(new ListTasksRequest
                {
                    Cluster = ecsClusterName,
                    DesiredStatus = desired,
                    NextToken = next
                }).ConfigureAwait(false);

                arns.AddRange(page.TaskArns ?? new List<string>());
                next = page.NextToken;
            } while (next != null);
        }

        var tasks = new List<Task>();

        foreach (var chunk in arns.Distinct().Chunk(100))
        {
            var described = await c.DescribeTasksAsync(new DescribeTasksRequest
            {
                Include = new List<string> { "TAGS" },
                Cluster = ecsClusterName,
                Tasks = chunk.ToList()
            }).ConfigureAwait(false);

            tasks.AddRange(described.Tasks ?? new List<Task>());
        }

        var group = tasks.FirstOrDefault(t => t.TaskArn == ownTaskArn)?.Group;

        // Without its own group every stack's tasks would pass as members - keep the topology until it's found
        if (group == null)
        {
            Logger.OwnTaskNotFound(ownTaskArn);
            return null;
        }

        var members = new List<Member>();

        foreach (var task in tasks)
        {
            if (task.Group != group)
            {
                Logger.SkippingTaskOtherGroup(task.TaskArn, task.Group);
                continue;
            }

            // By what the task is doing, not what ECS intends: a task being replaced is desired STOPPED for the whole
            // load balancer drain, while still running. Dropping it then blocks it mid-request - it leaves gracefully
            // (gossiping that it's left) on the SIGTERM that follows the drain
            if (task.LastStatus is "DEPROVISIONING" or "STOPPED" or "DELETED")
            {
                Logger.SkippingTaskStopped(task.TaskArn, task.LastStatus);
                continue;
            }

            var metadata = task.GetMetadata();

            if (!metadata.ContainsKey(ProtoLabels.LabelMemberId))
            {
                Logger.SkippingTaskNoProtoTags(task.TaskArn);

                continue;
            }

            var kinds = metadata
                .Where(kvp => kvp.Key.StartsWith(ProtoLabels.LabelKind))
                .Select(kvp => kvp.Key[(ProtoLabels.LabelKind.Length + 1)..])
                .ToArray();
            var port = int.Parse(metadata[ProtoLabels.LabelPort]);
            metadata.TryGetValue(ProtoLabels.LabelHost, out string? host);

            var container = task.Containers.First();
            var @interface = container.NetworkInterfaces?.FirstOrDefault();

            if (@interface == null && string.IsNullOrEmpty(host))
            {
                Logger.SkippingTaskNoNetwork(task.TaskArn);
                continue;
            }

            var member = new Member
            {
                Id = metadata[ProtoLabels.LabelMemberId],
                Port = port,
                Host = host ?? @interface?.PrivateIpv4Address,
                Kinds = { kinds }
            };

            members.Add(member);
        }

        return members.ToArray();
    }

    public static IDictionary<string, string> GetMetadata(this Task task) =>
        (task.Tags ?? new List<Tag>()).ToDictionary(t => t.Key, t => t.Value);

    public static async System.Threading.Tasks.Task UpdateMetadata(this IAmazonECS c, string resourceArn,
        IDictionary<string, string> metadata)
    {
        var tags = metadata.Select(kvp => new Tag
        {
            Key = kvp.Key,
            Value = kvp.Value
        }
            )
            .ToList();

        await c.TagResourceAsync(new TagResourceRequest
        {
            ResourceArn = resourceArn,
            Tags = tags
        }).ConfigureAwait(false);
    }

    public static async System.Threading.Tasks.Task ClearMetadata(this IAmazonECS c, string resourceArn)
    {
        await c.UntagResourceAsync(new UntagResourceRequest
        {
            ResourceArn = resourceArn,
            TagKeys = new List<string>(ProtoLabels.AllLabels)
        }).ConfigureAwait(false);
    }
}
