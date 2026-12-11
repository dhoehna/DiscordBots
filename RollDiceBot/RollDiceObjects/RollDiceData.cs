using Newtonsoft.Json;

namespace RollDiceBot.RollDiceObjects;

internal class RollDiceData
{
    [JsonProperty("channel_id")]
    public string ChannelId { get; set; } = string.Empty;

    [JsonProperty("data")]
    public RollDiceCommand Command { get; set; } = new();

    [JsonProperty("token")]
    public string InteractionToken { get; set; } = string.Empty;

    [JsonProperty("id")]
    public string InteractionId { get; set; } = string.Empty;

    public int NumberOfDice => Command.GetNumberOfDice();

    public int NumberOfSides => Command.GetNumberOfSides();
}
