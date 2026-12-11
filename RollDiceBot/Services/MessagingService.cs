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

    public bool IsSending { get; private set; } = false;

    public bool IsReceiving { get; private set; } = false;

    public MessagingService(
        ConnectionService connectionState,
        Dictionary<int, IResponseHandler> responseHandlers)
    {
        _connectionState = connectionState;
        _responseHandlers = responseHandlers;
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

            if(_messagesToSend.IsEmpty)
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
            var result = resultAndMessage.Item1
                ?? throw new Exception("Result type is null.");

            if (result.MessageType == WebSocketMessageType.Text)
            {
                var message = resultAndMessage.Item2;
                Console.WriteLine("Got a message!");
                Console.WriteLine(message);
                var messageAsJson = JObject.Parse(message)
                    ?? throw new Exception($"Unable to parse {message} in to Json.");
                var opCode = messageAsJson["op"]?.Value<int>()
                    ?? throw new Exception($"Message {message} does not have an opcode");
                _responseHandlers[opCode].HandleMessage(opCode, message);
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
