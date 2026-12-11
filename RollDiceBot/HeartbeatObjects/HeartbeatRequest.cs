using Newtonsoft.Json;

namespace RollDiceBot.HeartbeatObjects;

internal class HeartbeatRequest
{
    [JsonProperty("op")]
    public int OpCode => 1;

    [JsonProperty("d")]
    public HeartbeatRequestData SequenceNumberForHeartbeat { get; set; } = new();

    public void SetSequenceNumber(int sequenceNumber)
    {
        SequenceNumberForHeartbeat.SequenceNumber = sequenceNumber;
    }
}
