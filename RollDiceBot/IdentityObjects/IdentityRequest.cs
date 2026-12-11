using Newtonsoft.Json;

namespace RollDiceBot.IdentityObjects;

internal class IdentityRequest
{
    [JsonProperty("op")]
    public int OpCode => 2;

    [JsonProperty("d")]
    public IdentityData Data { get; set; } = new();

    public void SetToken(string botToken)
    {
        Data.BotToken = botToken;
    }
}
