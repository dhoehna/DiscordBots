using Newtonsoft.Json;

namespace RollDiceBot.RollDiceObjects;

internal class RollDiceCallbackData
{
    [JsonProperty("content")]
    public string Message { get; set; } = string.Empty;
}
