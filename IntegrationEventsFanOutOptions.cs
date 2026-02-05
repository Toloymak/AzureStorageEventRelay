using System.Collections.Generic;

namespace AzureStorageEventRelay;

public sealed class IntegrationEventsFanOutOptions
{
    public const string SectionName = "IntegrationEventsFanOut";

    public required string ConnectionString { get; set; }

    public required string SourceQueueName { get; set; }

    public required IReadOnlyList<string> TargetQueueNames { get; set; }

    public required int PollIntervalSeconds { get; set; } 
}
