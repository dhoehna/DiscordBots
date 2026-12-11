using Newtonsoft.Json;

namespace RollDiceBot.GatewayObjects;

internal class GatewayResumeData
{
    [JsonProperty("token")]
    public string Token { get; set; } = DateTime.Now.Ticks.ToString();

    [JsonProperty("session_id")]
    public string SessionId { get; set; } = string.Empty;

    [JsonProperty("seq")]
    public int SequenceNumber { get; set; } = 0;
}
