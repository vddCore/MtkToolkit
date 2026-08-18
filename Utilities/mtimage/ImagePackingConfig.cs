namespace mtimage;

using System.Text.Json.Serialization;

public class ImagePackingConfig
{
    [JsonPropertyName("filePath")]
    public string FilePath { get; set; } = string.Empty;
    
    [JsonPropertyName("partitionName")]
    public string PartitionName { get; set; } = string.Empty;
    
    [JsonPropertyName("loadAddress")]
    public ulong LoadAddress { get; set; }
    
    [JsonPropertyName("loadMode")]
    public uint LoadMode { get; set; }
    
    [JsonPropertyName("type")]
    public uint Type { get; set; }
}