using Newtonsoft.Json.Linq;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;

namespace RollDiceBot.Services;

internal class MessagingService
{
    const int MAX_CHARACTERS_IN_MESSAGE = 512;

    const int messageSizeInBytes = (sizeof(char) * MAX_CHARACTERS_IN_MESSAGE);

    private ConcurrentQueue<string> _messagesToSend = new();

    private readonly Dictionary<int, IResponseHandler> _responseHandlers = new();

    private readonly ConnectionService _connectionState;

    private readonly LoggingService _loggingService;

    public bool IsSending { get; private set; } = false;

    public bool IsReceiving { get; private set; } = false;

    public MessagingService(
        ConnectionService connectionState,
        Dictionary<int, IResponseHandler> responseHandlers,
        LoggingService loggingService)
    {
        _connectionState = connectionState;
        _responseHandlers = responseHandlers;
        _loggingService = loggingService;
    }

    public Task StartSending()
    {
        IsSending = true;
        return Send();
    }

    public void StopSending()
    {
        IsSending = false;
    }

    public Task StartReading()
    {
        IsReceiving = true;
        return Receive();
    }

    public void StopReading()
    {
        IsReceiving = false;
    }

    public void SendMessage(string message)
    {
        _messagesToSend.Enqueue(message);
    }

    private async Task Send()
    {
        while (IsSending)
        {
            while (!_messagesToSend.IsEmpty)
            {
                if (_messagesToSend.TryDequeue(out var message))
                {
                    await _connectionState.DiscordConnection.SendAsync(new ArraySegment<byte>(Encoding.ASCII.GetBytes(message)), WebSocketMessageType.Text, true, CancellationToken.None);
                }
            }

            if (_messagesToSend.IsEmpty)
            {
                await Task.Delay(1000);
            }
        }

        // Clear out all messages via disposing the old instance.
        _messagesToSend = new();
    }

    private async Task Receive()
    {
        while (IsReceiving)
        {
            var resultAndMessage = await GetWholeMessage();
            var result = resultAndMessage.Item1;

            if (result is null)
            {
                _loggingService.LogException("Result type is null");
                return;
            }

            if (result.MessageType == WebSocketMessageType.Text)
            {
                var message = resultAndMessage.Item2;
                _loggingService.LogMessage("Got a message!");
                _loggingService.LogMessage(message);
                var messageAsJson = JObject.Parse(message);

                if (messageAsJson is null)
                {
                    _loggingService.LogException($"Unable to parse {message} in to Json.");
                    return;
                }

                var opCode = messageAsJson["op"]?.Value<int>();

                if (opCode is null)
                {
                    _loggingService.LogException($"Message {message} does not have an opcode");
                    return;
                }

                _responseHandlers[opCode.Value].HandleMessage(opCode.Value, message);
            }
            else if (result.MessageType == WebSocketMessageType.Close)
            {
                _connectionState.ConnectionClosed(result);
                StopReading();
                StopSending();
            }
        }
    }

    private async Task<(WebSocketReceiveResult?, string)> GetWholeMessage()
    {
        var messageBytes = new byte[messageSizeInBytes];
        var recivedMessageBuffer = new ArraySegment<byte>(messageBytes);
        var resultTask = _connectionState.DiscordConnection.ReceiveAsync(recivedMessageBuffer, _connectionState.CancellationToken);
        var result = await resultTask;
        var recivedMessageBytes = recivedMessageBuffer.Skip(recivedMessageBuffer.Offset).Take(result.Count).ToArray();
        var recivedMessage = Encoding.UTF8.GetString(recivedMessageBytes);
        while (!result.EndOfMessage)
        {
            result = _connectionState.DiscordConnection.ReceiveAsync(recivedMessageBuffer, _connectionState.CancellationToken).Result;
            messageBytes = recivedMessageBuffer.Skip(recivedMessageBuffer.Offset).Take(result.Count).ToArray();
            recivedMessage += Encoding.UTF8.GetString(messageBytes);
        }

        return (result, recivedMessage);
    }
}
