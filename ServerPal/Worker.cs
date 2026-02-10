using System.Diagnostics;
using Microsoft.Extensions.Logging.Console;


namespace ServerPal
{
  public class Worker : BackgroundService
  {
    private readonly ILogger<Worker> _logger;

    private const long MAX_MB = 16000;

    public Worker()
    {
        _logger = LoggerFactory.Create(builder =>
        builder.AddSimpleConsole(options =>
        {
            options.IncludeScopes = false;
            options.SingleLine = true;
            options.TimestampFormat = "HH:mm:ss ";
            options.ColorBehavior = LoggerColorBehavior.Enabled;
        })).CreateLogger<Worker>();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
      _logger.LogInformation("Server Pal initiated");
      while (!stoppingToken.IsCancellationRequested)
      {
        if (_logger.IsEnabled(LogLevel.Information))
        {
          _logger.LogInformation("checking...");
        }

        Process[] found = Process.GetProcessesByName("PalServer-Win64-Test-Cmd");

        // server is running
        if (found.Length == 1)
        {
          Process palProcess = found[0];
          long bytes = palProcess.PrivateMemorySize64;
          long mb = bytes / 1024 / 1024;

          // if memory usage over MAX_MB, run 30sec shutdown warning
          if (mb > MAX_MB)
          {
            _logger.LogWarning("Server memory is over max MB value ({mb}/{maxMB})", mb, MAX_MB);
            _logger.LogInformation("Initiating restart");
            await Shutdown(stoppingToken);
          }

        }

        // no process found, start the server 
        if (found.Length == 0)
        {
          _logger.LogInformation("Startin 'er back up again");
          await Startup(stoppingToken);
        }

        // it's update time baybee
        if((DateTime.Now.Hour == 0 || DateTime.Now.Hour == 12) && DateTime.Now.Minute == 30) {
          _logger.LogCritical("12:30 update");
          await Update(stoppingToken);
        }

        //check every minute?
        await Task.Delay(60000, stoppingToken);
      }
    }
    
    private async Task Shutdown(CancellationToken stoppingToken)
    {
      Process shutdownProc = new Process();
      ProcessStartInfo startInfo = new ProcessStartInfo();
      string dir = @"D:\Games\steamcmd\steamapps\common\PalServer";

      startInfo.WorkingDirectory = dir;
      startInfo.FileName = "cmd.exe";
      startInfo.Arguments = "/C shutdown.bat";

      shutdownProc.StartInfo = startInfo;
      await Task.Delay(3000, stoppingToken);
      shutdownProc.Start();
      shutdownProc.Close();
    }
    private async Task Startup(CancellationToken stoppingToken)
    {
      Process startupProc = new Process();
      ProcessStartInfo startInfo = new ProcessStartInfo();
      string dir = @"D:\Games\steamcmd\steamapps\common\PalServer";

      startInfo.WorkingDirectory = dir;
      startInfo.FileName = "cmd.exe";
      startInfo.Arguments = "/C start.bat";

      startupProc.StartInfo = startInfo;
      startupProc.Start();

      await Task.Delay(3000, stoppingToken);
      startupProc.Close();
      startupProc.Dispose();
    }
    private async Task Update(CancellationToken stoppingToken)
    {
      await Shutdown(stoppingToken);
      await Task.Delay(60000, stoppingToken);

      Process updateProc = new Process();
      ProcessStartInfo startInfo = new ProcessStartInfo();
      string dir = @"D:\Games\steamcmd\steamapps\common\PalServer";

      startInfo.WorkingDirectory = dir;
      startInfo.FileName = "cmd.exe";
      startInfo.Arguments = "/C update.bat";

      updateProc.StartInfo = startInfo;
      updateProc.Start();
      await Task.Delay(60000, stoppingToken);

      updateProc.Close();
      updateProc.Dispose();
    }
  }
}
