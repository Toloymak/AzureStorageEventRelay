using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AzureStorageEventRelay;

public sealed class FanOutWorker : BackgroundService
{
    public FanOutWorker(
        IOptions<IntegrationEventsFanOutOptions> options,
        ILogger<FanOutWorker> logger)
    {
        this.options = options.Value;
        this.logger = logger;
    }

    private readonly IntegrationEventsFanOutOptions options;
    private readonly ILogger<FanOutWorker> logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var connectionString = this.options.ConnectionString;
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            this.logger.LogError("IntegrationEventsFanOut:ConnectionString is not set.");
            return;
        }

        var sourceClient = new QueueClient(connectionString, this.options.SourceQueueName);
        var targetClients = this.options.TargetQueueNames
            .Select(name => new QueueClient(connectionString, name))
            .ToList();

        await this.EnsureQueuesExistAsync(sourceClient, targetClients, stoppingToken).ConfigureAwait(false);

        this.logger.LogInformation(
            "Fan-out worker started: {Source} -> {Targets}",
            this.options.SourceQueueName,
            string.Join(", ", this.options.TargetQueueNames));

        var pollInterval = TimeSpan.FromSeconds(Math.Max(1, this.options.PollIntervalSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                QueueMessage[] messages = await sourceClient.ReceiveMessagesAsync(
                    maxMessages: 1,
                    visibilityTimeout: TimeSpan.FromMinutes(2),
                    cancellationToken: stoppingToken).ConfigureAwait(false);

                if (messages.Length == 0)
                {
                    await Task.Delay(pollInterval, stoppingToken).ConfigureAwait(false);
                    continue;
                }

                foreach (QueueMessage message in messages)
                {
                    await this.FanOutAndDeleteAsync(
                        sourceClient,
                        targetClients,
                        message,
                        stoppingToken).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception exception)
            {
                this.logger.LogError(exception, "Error in fan-out loop.");
                await Task.Delay(pollInterval, stoppingToken).ConfigureAwait(false);
            }
        }
    }

    private async Task EnsureQueuesExistAsync(
        QueueClient sourceClient,
        IReadOnlyList<QueueClient> targetClients,
        CancellationToken cancellationToken)
    {
        await sourceClient.CreateIfNotExistsAsync(cancellationToken: cancellationToken).ConfigureAwait(false);

        foreach (QueueClient target in targetClients)
        {
            await target.CreateIfNotExistsAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task FanOutAndDeleteAsync(
        QueueClient sourceClient,
        IReadOnlyList<QueueClient> targetClients,
        QueueMessage message,
        CancellationToken cancellationToken)
    {
        try
        {
            var body = message.Body;
            var subject = TryGetSubject(body);

            foreach (QueueClient target in targetClients)
            {
                await target.SendMessageAsync(body, cancellationToken: cancellationToken).ConfigureAwait(false);
            }

            await sourceClient.DeleteMessageAsync(
                message.MessageId,
                message.PopReceipt,
                cancellationToken).ConfigureAwait(false);

            this.logger.LogInformation(
                "{Time} | {Subject} | Fanned out message | {MessageId}",
                DateTime.Now.ToString("s"),
                subject ?? "(unknown)",
                message.MessageId);
        }
        catch (Exception exception)
        {
            this.logger.LogError(
                exception,
                "Failed to fan out message {MessageId}. It will become visible again after visibility timeout.",
                message.MessageId);
        }
    }

    private static string? TryGetSubject(BinaryData body)
    {
        try
        {
            var raw = body.ToString();
            if (string.IsNullOrEmpty(raw))
            {
                return null;
            }

            var json = raw;
            if (IsBase64String(raw))
            {
                var bytes = Convert.FromBase64String(raw);
                json = Encoding.UTF8.GetString(bytes);
            }

            var dto = JsonSerializer.Deserialize<StorageSubjectedMessageDto>(json);
            return dto?.Subject;
        }
        catch
        {
            return null;
        }
    }

    private static bool IsBase64String(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length % 4 != 0)
        {
            return false;
        }

        try
        {
            Convert.FromBase64String(value);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
