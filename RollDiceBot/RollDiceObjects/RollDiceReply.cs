using Newtonsoft.Json;

namespace RollDiceBot.RollDiceObjects;

internal class RollDiceReply
{
    [JsonProperty("type")]
    public int Type => 4;

    [JsonProperty("data")]
    public RollDiceCallbackData CallbackData { get; set; } = new();

    public void SetMessage(string message)
    {
        CallbackData.Message = message;
    }
}
