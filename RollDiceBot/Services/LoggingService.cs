using Serilog;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;

namespace RollDiceBot.Services;

internal class LoggingService
{
    private readonly ILogger _logger;
    public LoggingService()
    {
        _logger = new LoggerConfiguration()
            .WriteTo.Console()
            .WriteTo.File("DiscordBotsLog.txt", rollOnFileSizeLimit: true, shared: true)
            .CreateLogger();
    }

    public void LogMessage(string message)
    {
        _logger.Information(message);
    }

    public void LogException(string message)
    {
        _logger.Error(message);
    }
}
