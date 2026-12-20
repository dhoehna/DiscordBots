using Newtonsoft.Json;
using RollDiceBot.GatewayObjects;
using RollDiceBot.IdentityObjects;
using RollDiceBot.Services;

namespace RollDiceBot;

public class Bot
{
    private Dictionary<int, IResponseHandler> _responseHandlers = new();

    private readonly BotStateService _botState;

    private readonly HeartbeatService _heartbeat;

    private readonly ConnectionService _connectionState;

    private readonly MessagingService _messagingService;

    private readonly string _botToken;

    private readonly LoggingService _loggingService;

    public Task? ReadingTask { get; private set; }

    public Task? SendingTask { get; private set; }

    public Bot(string wssConnectionString, string botToken)
    {
        _botToken = botToken;
        _loggingService = new LoggingService();
        _botState = new BotStateService(_botToken, _loggingService);
        _connectionState = new ConnectionService(wssConnectionString, _botState, _loggingService);
        _messagingService = new(_connectionState, _responseHandlers, _loggingService);

        _heartbeat = new HeartbeatService(_botState, _messagingService, _loggingService);
        _heartbeat.HeartbeatEstablished += EstablishIdentity;

        foreach (var handledOpCode in _heartbeat.HandledOpCodes())
        {
            _responseHandlers.Add(handledOpCode, _heartbeat);
        }

        foreach (var handledOpCode in _botState.HandledOpCodes())
        {
            _responseHandlers.Add(handledOpCode, _botState);
        }

        foreach (var handledOpcode in _connectionState.HandledOpCodes())
        {
            _responseHandlers.Add(handledOpcode, _connectionState);
        }
    }

    public async Task Connect()
    {
        await _connectionState.Connect();
    }

    public (Task, Task) StartListening()
    {
        SendingTask = _messagingService.StartSending();
        ReadingTask = _messagingService.StartReading();

        Task.Run(() => SendingTask);
        Task.Run(() => ReadingTask);

        return (SendingTask, ReadingTask);
    }

    public bool IsConnected()
    {
        return _connectionState.IsConnected;
    }

    public int? GetExitCode()
    {
        return _connectionState.CloseStatus();
    }

    public string? GetExitReason()
    {
        return _connectionState.CloseReason();
    }

    public void StopListening()
    {
        _messagingService.StopReading();
        _messagingService.StopSending();
    }

    public bool CanResume()
    {
        return _connectionState.CanResume;
    }

    public void Disconnect(string disconnectionReason)
    {
        _connectionState.Disconnect(disconnectionReason);
    }

    internal void EstablishIdentity()
    {
        _loggingService.LogMessage("Sending identity");
        var identityRequest = new IdentityRequest();
        identityRequest.SetToken(_botToken);
        var identityRequestAsJson = JsonConvert.SerializeObject(identityRequest);

        if(identityRequestAsJson is null)
        {
            _loggingService.LogException($"Unable to serialize {nameof(IdentityRequest)}");
            return;
        }

        _messagingService.SendMessage(identityRequestAsJson);
    }

    public void Resume()
    {
        _connectionState.TryResume().Wait();
        if (_connectionState.IsConnected)
        {
            var gatewayResume = new GatewayResumeRequest(_botState.SessionId, _botState.GetSequenceNumber());
            var gateWayResumeAsJson = JsonConvert.SerializeObject(gatewayResume);

            if(gateWayResumeAsJson is null)
            {
                _loggingService.LogException($"{nameof(ConnectionService)} is unable to serialize a GatewayResumeRequest");
                return;
            }

            _messagingService.SendMessage(gateWayResumeAsJson);
        }
    }
}
