using Newtonsoft.Json.Linq;
using RollDiceBot;
using Serilog;
using System.Net.Http.Headers;
using System.Text;

namespace BotRunner;

internal class Program
{
    private const int MaxConnectionAttempts = 3;

    private const string ApplicationIdName = "PolyBotApplicationId";

    private const string BotTokenName = "PolyBotToken";

    static void Main(string[] args)
    {
        var logger = new LoggerConfiguration()
            .WriteTo.Console()
            .WriteTo.File("DiscordBotsLog.txt", rollOnFileSizeLimit: true, shared: true)
            .CreateLogger();

        var botToken = Environment.GetEnvironmentVariable(BotTokenName, EnvironmentVariableTarget.User);
        if (string.IsNullOrEmpty(botToken))
        {
            logger.Fatal($"Unable to get the token.  EV searched for {BotTokenName}");
            return;
        }

        var applicationId = Environment.GetEnvironmentVariable(ApplicationIdName, EnvironmentVariableTarget.User);
        if(string.IsNullOrEmpty(applicationId))
        {
            logger.Fatal($"Unable to get the application id.  EV searched for {ApplicationIdName}");
            return;
        }

        var wssConnectionString = GetWssUrl();
        var rollDiceBot = new Bot(wssConnectionString, botToken, logger);
        if(rollDiceBot == null)
        {
            logger.Fatal("Could not make the bot");
            return;
        }

        var connectAttempts = 0;
        while (!rollDiceBot.IsConnected() || connectAttempts > MaxConnectionAttempts)
        {
            logger.Information($"Connection attempt {connectAttempts + 1}");
            rollDiceBot.Connect().Wait();
            connectAttempts++;
        }

        if (connectAttempts > MaxConnectionAttempts)
        {
            logger.Error($"Unable to connect to discord after ${MaxConnectionAttempts} attempts.");
            return;
        }

        // Reset back to zero for reconnecting when running.
        connectAttempts = 0;

        logger.Information("Connected!");
        
        rollDiceBot.StartListening();

        CreateRollCommand(botToken, applicationId);

        bool canContinue = true;
        while (canContinue || connectAttempts > 3)
        {
            while (rollDiceBot!.IsConnected())
            {
                Thread.Sleep(1000);
            }

            rollDiceBot.StopListening();
            rollDiceBot.Disconnect("Bot is not healthy.");

            var closeCode = rollDiceBot.GetExitCode();
            var closeReason = rollDiceBot.GetExitReason() ?? "no reason given";

            if (closeCode.HasValue)
            {
                logger.Information($"Connection closed because: {closeReason}. Status: {closeCode}");
            }
            else
            {
                logger.Information($"Connection closed because: {closeReason}. Status: none given.");
            }

            if (rollDiceBot.CanResume())
            {
                logger.Information("Resuming allowed.");
                rollDiceBot.Resume();
                rollDiceBot.StartListening();
                connectAttempts = 0;
            }
            else
            {
                logger.Information("Resume not allowed.  Disconnecting and trying again");
                rollDiceBot.StopListening();

                rollDiceBot.Disconnect("Can not resume session.  Disconnect and try again.");

                rollDiceBot = new Bot(wssConnectionString, botToken, logger);
                rollDiceBot.Connect().Wait();

                rollDiceBot.StartListening();
            }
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

    private static void CreateRollCommand(string botToken, string applicationId)
    {
        var client = new HttpClient();
        var commandString = $"https://discord.com/api/v10/applications/{applicationId}/commands";
        var commandDescription = File.ReadAllText("RollDiceCommand.json");

        var request = new HttpRequestMessage(HttpMethod.Post, commandString);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bot", botToken);
        request.Content = new StringContent(commandDescription, Encoding.UTF8, "application/json");
        var something = client.SendAsync(request).Result;
        var responseBosy = something.Content.ReadAsStringAsync().Result;
    }
}
