using Newtonsoft.Json;

namespace RollDiceBot.GatewayObjects;

internal class GatewayResumeRequest
{
    [JsonProperty("op")]
    public int OpCode => 6;

    [JsonProperty("d")]
    public GatewayResumeData GatewayData { get; set; } = new();

    public GatewayResumeRequest(string sessionId, int sequenceNumber)
    {
        GatewayData.SessionId = sessionId;
        GatewayData.SequenceNumber = sequenceNumber;
    }
}
