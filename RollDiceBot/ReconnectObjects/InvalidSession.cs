using Newtonsoft.Json;

namespace RollDiceBot.ReconnectObjects;

internal class InvalidSession
{
    [JsonProperty("d")]
    public bool CanReconnect { get; set; } = false;
}
