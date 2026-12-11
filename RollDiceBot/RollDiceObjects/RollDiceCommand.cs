using Newtonsoft.Json;

namespace RollDiceBot.RollDiceObjects;

internal class RollDiceCommand
{
    [JsonProperty("name")]
    public string CommandName { get; set; } = string.Empty;

    [JsonProperty("options")]
    public List<RollDiceCommandOption> Options { get; set; } = new();

    private int? _numberOfDice;

    private int? _numberOfSides;

    public int GetNumberOfDice()
    {
        if(_numberOfDice.HasValue)
        {
            return _numberOfDice.Value;
        }
        else
        {
            _numberOfDice = 1;
            if (Options.Where(x => x.Name.Equals("quantity")).Any())
            {
                _numberOfDice = Options.Where(x => x.Name.Equals("quantity")).First().Value;
            }

            return _numberOfDice.Value;
        }
    }

    public int GetNumberOfSides()
    {
        if (_numberOfSides.HasValue)
        {
            return _numberOfSides.Value;
        }
        else
        {
            _numberOfSides = 6;
            if (Options.Where(x => x.Name.Equals("sides")).Any())
            {
                _numberOfSides = Options.Where(x => x.Name.Equals("sides")).First().Value;
            }

            return _numberOfSides.Value;
        }
    }
}
