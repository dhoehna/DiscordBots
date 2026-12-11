using Newtonsoft.Json;

namespace RollDiceBot.HeartbeatObjects;

internal class HeartbeatIntervalData
{
    [JsonProperty("heartbeat_interval")]
    public int HeartbeatIntervalInMilliseconds { get; set; }
}
