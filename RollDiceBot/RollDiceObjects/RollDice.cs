using Newtonsoft.Json;

namespace RollDiceBot.RollDiceObjects;

internal class RollDice
{
    [JsonProperty("d")]
    public RollDiceData RollDiceData { get; set; } = new ();

    public string InteractionToken => RollDiceData.InteractionToken;

    public string InteractionId => RollDiceData.InteractionId;

    public string ChannelId => RollDiceData.ChannelId;

    public int NumberOfDice => RollDiceData.NumberOfDice;

    public int NumberOfSides => RollDiceData.NumberOfSides;

    public List<int> RollTheDice()
    {
        var random = new Random();
        var rolls = new List<int>();
        for(var roll = 0; roll < NumberOfDice; roll++)
        {
            rolls.Add(random.Next(1, NumberOfSides + 1));
        }

        return rolls;
    }
}
