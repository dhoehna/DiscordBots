using Newtonsoft.Json;

namespace RollDiceBot.GatewayObjects;

internal class ReadyResponse
{
    [JsonProperty("s")]
    public int SequenceNumber { get; set; } = 0;

    [JsonProperty("d")]
    public ReadyResponseData ReadyData { get; set; } = new();
}
