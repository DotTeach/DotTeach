using DotTeach.Application.Interfaces;

namespace DotTeach.API.BackgroundServices;

public class EmailBackgroundService : BackgroundService
{
    private readonly IEmailQueue _queue;
    private readonly IEmailSender _sender;
    private readonly ILogger<EmailBackgroundService> _logger;

    public EmailBackgroundService(IEmailQueue queue, IEmailSender sender, ILogger<EmailBackgroundService> logger)
    {
        _queue = queue;
        _sender = sender;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var message in _queue.ReadAllAsync(stoppingToken))
            {
                for (var attempt = 1; attempt <= 2; attempt++)
                {
                    try
                    {
                        await _sender.SendAsync(message, stoppingToken);
                        break;
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        return;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Email \"{Subject}\" failed (attempt {Attempt}/2)", message.Subject, attempt);
                        if (attempt < 2)
                            await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }
}