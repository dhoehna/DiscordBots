using Newtonsoft.Json;
using System.Runtime.InteropServices;

namespace RollDiceBot.IdentityObjects;

internal class IdentityProperties
{
    [JsonProperty("os")]
    public string OS => RuntimeInformation.OSDescription;

    // Weird.  I know.
    // https://docs.discord.com/developers/events/gateway#identifying says to use my_library
    // https://docs.discord.com/developers/events/gateway-events#identify-identify-connection-properties
    //  also states to use "Your library name".
    [JsonProperty("browser")]
    public string Browser => nameof(Bot);

    // Weird.  I know.
    // https://docs.discord.com/developers/events/gateway#identifying says to use my_library
    // https://docs.discord.com/developers/events/gateway-events#identify-identify-connection-properties
    //  also states to use "Your library name".
    [JsonProperty("device")]
    public string Device => nameof(Bot);
}
