using Newtonsoft.Json;
using RollDiceBot.HeartbeatObjects;
using Serilog;

namespace RollDiceBot.Services;

internal delegate void OnHeartbeatEstablished();

internal class HeartbeatService : IResponseHandler
{
    private System.Timers.Timer _heartbeatTimer = new();

    private int _acksToWaitFor = 0;

    private static Object _ackLock = new();

    public event OnHeartbeatEstablished? HeartbeatEstablished;

    private readonly BotStateService _botState;

    private readonly MessagingService _messagingService;

    private readonly ILogger _logger;

    public HeartbeatService(
        BotStateService botState,
        MessagingService messagingService,
        ILogger logger)
    {
        _heartbeatTimer.AutoReset = true;
        _botState = botState;
        _messagingService = messagingService;
        _logger = logger;
    }

    private void SendHeartbeatMessage()
    {
        lock(_ackLock)
        {
            _acksToWaitFor++;
        }

        _logger.Information("Sending heartbeat");
        var heartbeatRequest = new HeartbeatRequest();
        heartbeatRequest.SetSequenceNumber(_botState.GetSequenceNumber());

        var heartbeatRequestAsJson = JsonConvert.SerializeObject(heartbeatRequest);

        if(heartbeatRequestAsJson is null)
        {
            _logger.Error($"{nameof(HeartbeatService)} can not serialize {nameof(HeartbeatRequest)}");
            return;
        }

        _messagingService.SendMessage(heartbeatRequestAsJson);
    }

    public void HandleMessage(int opCode, string message)
    {
        switch(opCode)
        {
            case 1:
                SendHeartbeatMessage();
                break;
            case 10:
                // This assumes only one opcode 10 is sent
                // and is sent only when connecting.
                // However, I do not think sending a second identity request would hurt anything.
                HandleHeartbeatInterval(message);
                SendHeartbeatMessage();
                HeartbeatEstablished?.Invoke();
                break;
            case 11:
                HandleHeartbeatAck(message);
                break;
            default:
                _logger.Error($"{nameof(HeartbeatService)} does not know how to handle opcode {opCode}");
                break;
        }
    }

    private void HandleHeartbeatInterval(string message)
    {
        _logger.Information("Got the heartbeat interval");
        var heartbeat = JsonConvert.DeserializeObject<HeartbeatIntervalResponse>(message);

        if(heartbeat is null)
        {
            _logger.Error($"Unable to deserialize {message} into {nameof(HeartbeatIntervalResponse)}");
            return;
        }

        _heartbeatTimer.Interval = heartbeat.HeartbeatInterval.TotalMilliseconds;
        _heartbeatTimer.Start();
    }

    private void HandleHeartbeatAck(string message)
    {
        lock(_ackLock)
        {
            if(_acksToWaitFor <= 0)
            {
                _logger.Error("Recived a heartbeat ack when one was not expected");
            }

            _acksToWaitFor--;
        }

        _logger.Information($"Got heartbeat ack.  Waiting for {_acksToWaitFor} more ack.");
    }

    public List<int> HandledOpCodes()
    {
        return new List<int>() { 1, 10, 11 };
    }
}
