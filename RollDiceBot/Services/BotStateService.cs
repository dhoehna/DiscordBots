using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RollDiceBot.GatewayObjects;
using RollDiceBot.RollDiceObjects;
using System.Net.Http.Headers;
using System.Text;

namespace RollDiceBot.Services;

internal class BotStateService : IResponseHandler
{
    private int _sequenceNumber = 0;

    private readonly Object _sequenceLock = new();

    private readonly string _botToken;

    public string SessionId { get; set; } = string.Empty;

    public string ResumeGatewayUrl { get; set; } = string.Empty;

    public int GetSequenceNumber()
    {
        lock (_sequenceLock)
        {
            return _sequenceNumber;
        }
    }

    public void SetSequenceNumber(int sequenceNumber)
    {
        lock (_sequenceLock)
        {
            _sequenceNumber = sequenceNumber;
        }
    }

    public BotStateService(string botToken)
    {
        _botToken = botToken;
    }

    public List<int> HandledOpCodes()
    {
        return new List<int>() { 0 };
    }

    public void HandleMessage(int opcode, string message)
    {
        switch (opcode)
        {
            case 0:
                HandleGatewayEvent(message);
                break;
            default:
                throw new Exception($"{nameof(BotStateService)} does not know how to handle opcode {opcode}");
        }
    }

    private void HandleGatewayEvent(string message)
    {
        var eventType = JObject.Parse(message)?["t"]?.Value<string>()
            ?? throw new Exception($"Unable to get the event type");

        switch (eventType)
        {
            case ("READY"):
                HandleReadyEvent(message);
                break;
            case ("RESUMED"):
                Console.WriteLine("Got a RESUMED event");
                break;
            case ("INTERACTION_CREATE"):
                HandleRollDiceEvent(message);
                break;
            default:
                throw new Exception($"{nameof(BotStateService)} does not know how to handle event {eventType}");
        }
    }

    private void HandleReadyEvent(string message)
    {
        Console.WriteLine("Got a READY event");
        var readyResponse = JsonConvert.DeserializeObject<ReadyResponse>(message)
            ?? throw new Exception($"{nameof(ReadyResponse)} is unable to parse this gateway message");
        SetSequenceNumber(readyResponse.SequenceNumber);
        SessionId = readyResponse.ReadyData.SessionId;
        ResumeGatewayUrl = readyResponse.ReadyData.ResumeGatewayUrl + "/?v=10&encoding=json";
    }

    private void HandleRollDiceEvent(string message)
    {
        Console.WriteLine("Got a roll dice interaction!");
        var rollDice = JsonConvert.DeserializeObject<RollDice>(message)
            ?? throw new Exception($"unable to deserialize the message into a {nameof(RollDice)}");

        if(rollDice.NumberOfDice < 1)
        {
            var errorMessage = $"Number of dice can not be less than 1.";
            RespondToInteraction(errorMessage, rollDice.InteractionId, rollDice.InteractionToken);
            return;
        }

        if (rollDice.NumberOfDice > 100)
        {
            var errorMessage = $"Number of dice can not be greater than 100.";
            RespondToInteraction(errorMessage, rollDice.InteractionId, rollDice.InteractionToken);
            return;
        }

        if (rollDice.NumberOfSides < 1)
        {
            var errorMessage = $"Number of sides can not be less than 1.";
            RespondToInteraction(errorMessage, rollDice.InteractionId, rollDice.InteractionToken);
            return;
        }

        if (rollDice.NumberOfSides > 100)
        {
            var errorMessage = $"Number of sides can not be greater than 100.";
            RespondToInteraction(errorMessage, rollDice.InteractionId, rollDice.InteractionToken);
            return;
        }

        var rollingResults = rollDice.RollTheDice();
        var rollResultMessage = $"You rolled {string.Join(", ", rollingResults)}.\nSum: {rollingResults.Sum()}";
        RespondToInteraction(rollResultMessage, rollDice.InteractionId, rollDice.InteractionToken);
    }

    private void RespondToInteraction(string message, string interactionId, string interactionToken)
    {
        var rollDiceReply = new RollDiceReply();
        rollDiceReply.SetMessage(message);

        var client = new HttpClient();
        var commandString = $"https://discord.com/api/v10/interactions/{interactionId}/{interactionToken}/callback";
        var content = JsonConvert.SerializeObject(rollDiceReply)
            ?? throw new Exception($"Unable to serialize {nameof(RollDiceReply)}");

        var request = new HttpRequestMessage(HttpMethod.Post, commandString);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bot", _botToken);
        request.Content = new StringContent(content, Encoding.UTF8, "application/json");
        var interactionResponse = client.SendAsync(request).Result;
        var responseBody = interactionResponse.Content.ReadAsStringAsync().Result;
        Console.WriteLine($"Interaction response: {responseBody}");
    }
}
