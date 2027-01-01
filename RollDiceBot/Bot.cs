using Newtonsoft.Json;
using RollDiceBot.GatewayObjects;
using RollDiceBot.IdentityObjects;
using RollDiceBot.Services;
using Serilog;

namespace RollDiceBot;

public class Bot
{
    private Dictionary<int, IResponseHandler> _responseHandlers = new();

    private readonly BotStateService _botState;

    private readonly HeartbeatService _heartbeat;

    private readonly ConnectionService _connectionState;

    private readonly MessagingService _messagingService;

    private readonly string _botToken;

    private readonly ILogger _logger;

    public Task? ReadingTask { get; private set; }

    public Task? SendingTask { get; private set; }

    public Bot(string wssConnectionString, string botToken, ILogger logger)
    {
        _logger = logger;
        _botToken = botToken;
        _botState = new BotStateService(_botToken, logger);
        _connectionState = new ConnectionService(wssConnectionString, _botState, logger);
        _messagingService = new(_connectionState, _responseHandlers, logger);

        _heartbeat = new HeartbeatService(_botState, _messagingService, logger);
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
        _logger.Information("Connecting from bot");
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
        _logger.Information("Sending identity");
        var identityRequest = new IdentityRequest();
        identityRequest.SetToken(_botToken);
        var identityRequestAsJson = JsonConvert.SerializeObject(identityRequest);

        if(identityRequestAsJson is null)
        {
            _logger.Error($"Unable to serialize {nameof(IdentityRequest)}");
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
                _logger.Error($"{nameof(ConnectionService)} is unable to serialize a GatewayResumeRequest");
                return;
            }

            _messagingService.SendMessage(gateWayResumeAsJson);
        }
    }
}
