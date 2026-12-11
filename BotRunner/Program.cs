using Newtonsoft.Json.Linq;
using RollDiceBot;
using System.Net.Http.Headers;
using System.Text;

namespace BotRunner;

internal class Program
{
    private const int MaxConnectionAttempts = 3;

    private const string ApplicationIdName = "PolyBotApplicationId";

    private static string ApplicationId;

    private const string BotTokenName = "PolyBotToken";

    private static string BotToken = string.Empty;

    static void Main(string[] args)
    {        
        BotToken = Environment.GetEnvironmentVariable(BotTokenName, EnvironmentVariableTarget.User)
            ?? throw new Exception($"Unable to get the token.  EV searched for {BotTokenName}");

        ApplicationId = Environment.GetEnvironmentVariable(ApplicationIdName, EnvironmentVariableTarget.User)
            ?? throw new Exception($"Unable to get the application id.  EV searched for {ApplicationIdName}");

        var wssConnectionString = GetWssUrl();
        var rollDiceBot = new Bot(wssConnectionString, BotToken)
            ?? throw new Exception("Could not make the bot");

        var connectAttempts = 0;
        while (!rollDiceBot.IsConnected() || connectAttempts > MaxConnectionAttempts)
        {
            Console.WriteLine($"Connection attempt {connectAttempts + 1}");
            rollDiceBot.Connect().Wait();
            connectAttempts++;
        }

        if (connectAttempts > MaxConnectionAttempts)
        {
            throw new Exception($"Unable to connect to discord after ${MaxConnectionAttempts} attempts.");
        }

        // Reset back to zero for reconnecting when running.
        connectAttempts = 0;

        Console.WriteLine("Connected!");
        
        rollDiceBot.StartListening();

        CreateRollCommand();

        bool canContinue = true;
        while (canContinue || connectAttempts > 3)
        {
            CheckinWithTheBot(rollDiceBot);

            // Code gets here only if the connection is not working.
            rollDiceBot.StopListening();

            var closeCode = rollDiceBot.GetExitCode();
            var closeReason = rollDiceBot.GetExitReason() ?? "no reason given";

            if (closeCode.HasValue)
            {
                Console.WriteLine($"Connection closed because: {closeReason}. Status: {closeCode}");
            }
            else
            {
                Console.WriteLine($"Connection closed because: {closeReason}. Status: none given.");
            }

            if (rollDiceBot.CanResume())
            {
                Console.WriteLine("Resuming allowed.");
                rollDiceBot.Resume();
                rollDiceBot.StartListening();
                connectAttempts = 0;
            }
            else
            {
                Console.WriteLine("Resume not allowed.  Disconnecting and trying again");
                rollDiceBot.StopListening();

                rollDiceBot.Disconnect("Can not resume session.  Disconnect and try again.");

                rollDiceBot = new Bot(wssConnectionString, BotToken);
                rollDiceBot.Connect().Wait();

                rollDiceBot.StartListening();
            }
        }
    }

    private static void CheckinWithTheBot(Bot rollDiceBot)
    {
        bool isHealthy = true;
        while (isHealthy)
        {
            isHealthy = rollDiceBot!.IsConnected();
            if(rollDiceBot?.ReadingTask?.Exception != null)
            {
                throw rollDiceBot.ReadingTask.Exception;
            }

            if (rollDiceBot?.SendingTask?.Exception != null)
            {
                throw rollDiceBot.SendingTask.Exception;
            }

            Thread.Sleep(1000);
        }
    }

    private static string GetWssUrl()
    {
        var gatewayConnectionString = @"https://discord.com/api/gateway";
        var httpClient = new HttpClient();
        var wssUrl = JObject.Parse(httpClient.GetStringAsync(gatewayConnectionString).Result)
            ?.GetValue("url")
            ?.ToString()
            ?? throw new Exception("Unable to get the wss address");
        return wssUrl + "/?v=10&encoding=json";
    }

    private static void CreateRollCommand()
    {
        var client = new HttpClient();
        var commandString = $"https://discord.com/api/v10/applications/{ApplicationId}/commands";
        var commandDescription = File.ReadAllText("RollDiceCommand.json");

        var request = new HttpRequestMessage(HttpMethod.Post, commandString);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bot", BotToken);
        request.Content = new StringContent(commandDescription, Encoding.UTF8, "application/json");
        var something = client.SendAsync(request).Result;
        var responseBosy = something.Content.ReadAsStringAsync().Result;
    }
}
