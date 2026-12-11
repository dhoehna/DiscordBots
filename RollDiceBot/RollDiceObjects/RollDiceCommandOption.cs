using Newtonsoft.Json;

namespace RollDiceBot.RollDiceObjects;

internal class RollDiceCommandOption
{
    [JsonProperty("name")]
    public string Name { get; set; } = string.Empty;

    // circus of values!
    [JsonProperty("value")]
    public int Value { get; set; } = 0;
}
