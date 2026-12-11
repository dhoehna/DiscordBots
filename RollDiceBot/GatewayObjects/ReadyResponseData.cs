using Newtonsoft.Json;

namespace RollDiceBot.GatewayObjects;

internal class ReadyResponseData
{
    [JsonProperty("session_id")]
    public string SessionId { get; set; } = string.Empty;

    [JsonProperty("resume_gateway_url")]
    public string ResumeGatewayUrl { get; set; } = string.Empty;
}
