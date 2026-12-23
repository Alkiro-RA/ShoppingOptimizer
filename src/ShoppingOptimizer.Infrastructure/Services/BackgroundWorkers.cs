using System.Collections.Concurrent;
using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShoppingOptimizer.Application;
using ShoppingOptimizer.Optimization;

namespace ShoppingOptimizer.Infrastructure.Services;

public sealed class SmtpOptions
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public bool UseSsl { get; set; } = true;
    public string From { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public string? Password { get; set; }
}

public interface IEmailSender
{
    Task SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken);
}

public sealed class SmtpEmailSender(IOptions<SmtpOptions> options) : IEmailSender
{
    public async Task SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Host) || string.IsNullOrWhiteSpace(settings.From))
            throw new InvalidOperationException("Konfiguracja poczty SMTP nie zawiera hosta lub adresu nadawcy.");

        using var message = new MailMessage(settings.From, recipient, subject, body);
#pragma warning disable SYSLIB0014
        using var client = new SmtpClient(settings.Host, settings.Port) { EnableSsl = settings.UseSsl };
#pragma warning restore SYSLIB0014
        if (!string.IsNullOrWhiteSpace(settings.UserName))
        {
            client.Credentials = new NetworkCredential(settings.UserName, settings.Password);
        }

        cancellationToken.ThrowIfCancellationRequested();
        await client.SendMailAsync(message, cancellationToken);
    }
}

public sealed class OptimizationWorker(
    OptimizationJobQueue queue,
    InMemoryOptimizationJobs jobs,
    ExactOptimizer optimizer,
    IServiceScopeFactory scopeFactory,
    EmailRetryQueue emailQueue,
    ILogger<OptimizationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in queue.ReadAllAsync(stoppingToken))
        {
            jobs.Set(job.Id, job.UserId, OptimizationJobStatus.Running);
            try
            {
                var result = optimizer.Optimize(job.Snapshot);
                jobs.Set(job.Id, job.UserId, OptimizationJobStatus.Completed, result);

                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var settings = scope.ServiceProvider.GetRequiredService<IAdministrationService>();
                    var threshold = await settings.GetEmailThresholdAsync(stoppingToken);
                    if (result.ElapsedSeconds > threshold)
                    {
                        emailQueue.Enqueue(new EmailMessage(job.Email, "Wynik optymalizacji zakupów", FormatResult(result)));
                    }
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    logger.LogError(exception, "Nie udało się odczytać progu e-mail dla zadania {JobId}.", job.Id);
                }
            }
            catch (NoFeasibleOptimizationException exception)
            {
                jobs.Set(job.Id, job.UserId, OptimizationJobStatus.Failed, error: exception.Message);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Nie udało się wykonać zadania optymalizacji {JobId}.", job.Id);
                jobs.Set(job.Id, job.UserId, OptimizationJobStatus.Failed,
                    error: "Wystąpił błąd podczas obliczania optymalizacji.");
            }
        }
    }

    private static string FormatResult(OptimizationResult result)
    {
        var lines = new List<string>
        {
            "Wynik optymalizacji zakupów",
            string.Empty,
            $"Łączny koszt: {result.TotalCost:0.00} zł",
            $"Produkty: {result.ProductTotal:0.00} zł",
            $"Dostawa: {result.DeliveryTotal:0.00} zł",
            $"Sklepy: {result.StoreCount}",
            $"Czas obliczeń: {result.ElapsedSeconds:0.###} s",
            string.Empty
        };

        foreach (var store in result.Stores)
        {
            lines.Add(store.StoreName);
            foreach (var item in store.Items)
            {
                lines.Add($"- {item.ProductCode}: {item.Quantity} × {item.UnitPrice:0.00} zł = {item.LineTotal:0.00} zł");
            }

            lines.Add($"Reguła dostawy: {store.DeliveryRuleName} ({store.DeliveryCost:0.00} zł)");
            lines.Add(string.Empty);
        }

        return string.Join(Environment.NewLine, lines);
    }
}

public sealed record EmailMessage(string Recipient, string Subject, string Body);

public sealed class EmailRetryQueue
{
    private readonly System.Threading.Channels.Channel<EmailMessage> _channel =
        System.Threading.Channels.Channel.CreateUnbounded<EmailMessage>();

    public void Enqueue(EmailMessage message) => _channel.Writer.TryWrite(message);

    public IAsyncEnumerable<EmailMessage> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}

public sealed class EmailRetryWorker(EmailRetryQueue queue, IEmailSender sender, ILogger<EmailRetryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in queue.ReadAllAsync(stoppingToken))
        {
            for (var attempt = 1; attempt <= 4; attempt++)
            {
                try
                {
                    await sender.SendAsync(message.Recipient, message.Subject, message.Body, stoppingToken);
                    break;
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    if (attempt == 4)
                    {
                        logger.LogError(exception, "E-mail z wynikiem nie został wysłany po czterech próbach.");
                        break;
                    }

                    await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
                }
            }
        }
    }
}
