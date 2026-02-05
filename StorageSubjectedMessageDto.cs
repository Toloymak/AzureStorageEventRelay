using System.Text.Json.Serialization;

namespace AzureStorageEventRelay;

/// <summary>
///     Minimal DTO to read Subject from queue messages serialized as StorageSubjectedMessage.
/// </summary>
internal sealed class StorageSubjectedMessageDto
{
    [JsonPropertyName("Subject")]
    public string? Subject { get; set; }
}
