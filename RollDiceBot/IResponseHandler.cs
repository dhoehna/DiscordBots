namespace RollDiceBot;

internal interface IResponseHandler
{
    public List<int> HandledOpCodes();

    public void HandleMessage(int opcode, string message);
}
