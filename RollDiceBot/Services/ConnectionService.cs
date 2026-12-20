using Newtonsoft.Json;
using System.Net.WebSockets;

namespace RollDiceBot.Services;

internal class ConnectionService : IResponseHandler
{
    private List<int> _doNotResumeCodes = new() { 4004, 4010, 4011, 4012, 4013, 4014 };

    private int? _websocketCloseCode = null;

    private string? _websocketCloseReason = string.Empty;

    private readonly string _wssConnectionString = string.Empty;

    private readonly BotStateService _botState;

    public bool CanResume { get; private set; } = false;

    public bool IsConnected { get; private set; } = false;

    public ClientWebSocket DiscordConnection { get; private set; } = new();

    public CancellationToken CancellationToken { get; private set; } = new CancellationTokenSource().Token;

    private readonly LoggingService _loggingService;

    public ConnectionService(
        string wssConnectionString,
        BotStateService botState,
        LoggingService loggingService)
    {
        _wssConnectionString = wssConnectionString;
        _botState = botState;
        _loggingService = loggingService;
    }

    public List<int> HandledOpCodes()
    {
        return new List<int>() { 7, 9 };
    }

    public int? CloseStatus()
    {
        return _websocketCloseCode;
    }

    public string? CloseReason()
    {
        return _websocketCloseReason;
    }

    public void Disconnect(string reason)
    {
        IsConnected = false;
        CanResume = false;
        _loggingService.LogMessage($"Disconnecting because {reason}");
        DiscordConnection.CloseAsync(WebSocketCloseStatus.NormalClosure, reason, CancellationToken).Wait();
    }

    public async Task Connect()
    {
        await Connect(_wssConnectionString);
    }

    internal async Task Connect(string wssLocation)
    {
        CanResume = false;
        IsConnected = false;

        await DiscordConnection.ConnectAsync(new Uri(wssLocation), CancellationToken);

        int interationsToWait = 10;
        int timesWaited = 0;
        while (DiscordConnection.State == WebSocketState.Closed)
        {
            Thread.Sleep(200);
            timesWaited++;
        }

        if (timesWaited >= interationsToWait)
        {
            _loggingService.LogException("Unable to connect to server");
            return;
        }

        IsConnected = true;
    }

    public async Task TryResume()
    {
        Connect(_botState.ResumeGatewayUrl).Wait();
    }

    public void ConnectionClosed(WebSocketReceiveResult receiveResult)
    {
        _websocketCloseCode = receiveResult.CloseStatus.HasValue ? (int)receiveResult.CloseStatus : null;
        _websocketCloseReason = receiveResult.CloseStatusDescription;

        // Can resume if either the code is empty or the code allows resuming.
        // codes: https://docs.discord.com/developers/topics/opcodes-and-status-codes#gateway-gateway-close-event-codes
        if (_websocketCloseCode == null || !_doNotResumeCodes.Contains(_websocketCloseCode.Value))
        {
            CanResume = true;
        }
        else
        {
            CanResume = false;
        }

        // Technically the socket could still be open and receive a Reconnect request.
        // While that does leave the websocket open, better to say it is closed since
        // all actions need to stop for the resume.
        IsConnected = false;
    }

    public void HandleMessage(int opcode, string message)
    {
        switch (opcode)
        {
            case 7:
                HandleReconnectRequest(message);
                break;
            case 9:
                HandleInvalidSessionRequest(message);
                break;
            default:
                _loggingService.LogException($"{nameof(HandleMessage)} does not know how to handle opcode {opcode}");
                break;
        }
    }

    private void HandleReconnectRequest(string message)
    {
        _loggingService.LogMessage("Got a request to reconnect.");
        CanResume = true;
        _websocketCloseCode = 1000;
        _websocketCloseReason = $"Discord asked for a reconnection.";
        DiscordConnection.CloseAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken);
        IsConnected = false;
    }

    private void HandleInvalidSessionRequest(string message)
    {
        _loggingService.LogMessage("Got an invalid session.");
        var invalidSessionRequest = JsonConvert.DeserializeObject<ReconnectObjects.InvalidSession>(message);

        if(invalidSessionRequest is null)
        {
            _loggingService.LogException($"{nameof(ConnectionService)} can not deserialize the invalid session message");
            return;
        }

        CanResume = invalidSessionRequest.CanReconnect;
        _websocketCloseCode = 1000;
        _websocketCloseReason = $"Discord asked for a reconnection.";
        IsConnected = false;
    }
}
