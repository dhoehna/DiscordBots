using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Text;

namespace RollDiceBot.IdentityObjects;

internal class IdentityData
{
    [JsonProperty("token")]
    public string BotToken { get; set; } = string.Empty;

    // Intents: https://docs.discord.com/developers/events/gateway#list-of-intents
    [JsonProperty("intents")]
    public int Intent => 0;

    [JsonProperty("properties")]
    public IdentityProperties Properties { get; set; } = new();
}
