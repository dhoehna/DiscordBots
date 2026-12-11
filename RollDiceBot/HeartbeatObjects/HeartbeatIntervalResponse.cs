using Newtonsoft.Json;

namespace RollDiceBot.HeartbeatObjects;

internal class HeartbeatIntervalResponse
{
    [JsonProperty("d")]
    public HeartbeatIntervalData HeartbeatIntervalData { get; set; } = new();

    public TimeSpan HeartbeatInterval => new TimeSpan(0, 0, 0, 0, HeartbeatIntervalData.HeartbeatIntervalInMilliseconds);
}
