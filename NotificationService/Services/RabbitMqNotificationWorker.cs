
using System.Text;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using NotificationService.Hubs;

namespace NotificationService.Services;

public class RabbitMqNotificationWorker(
    ILogger<RabbitMqNotificationWorker> logger,
    IConfiguration configuration,
    IHubContext<NotificationHub> hubContext) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var host = configuration["RabbitMQ:Host"] ?? "localhost";
        var port = int.Parse(configuration["RabbitMQ:Port"] ?? "5672");
        var username = configuration["RabbitMQ:Username"] ?? "supportuser";
        var password = configuration["RabbitMQ:Password"] ?? "supportpass123";
        var queueName = configuration["RabbitMQ:NotificationQueue"]
                        ?? "ticket_notification_queue";

        var factory = new ConnectionFactory
        {
            HostName = host,
            Port = port,
            UserName = username,
            Password = password
        };

        try
        {
            await using var connection =
                await factory.CreateConnectionAsync(stoppingToken);

            await using var channel =
                await connection.CreateChannelAsync(
                    cancellationToken: stoppingToken);

            await channel.QueueDeclareAsync(
                queue: queueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken: stoppingToken);

            var consumer = new AsyncEventingBasicConsumer(channel);

            consumer.ReceivedAsync += async (sender, args) =>
            {
                try
                {
                    var body = args.Body.ToArray();
                    var message = Encoding.UTF8.GetString(body);

                    logger.LogInformation(
                        "Received notification: {Message}", message);

                    await hubContext.Clients.All.SendAsync(
                        "ReceiveNotification",
                        message,
                        stoppingToken);

                    await channel.BasicAckAsync(
                        deliveryTag: args.DeliveryTag,
                        multiple: false,
                        cancellationToken: stoppingToken);

                    logger.LogInformation("Notification sent through SignalR.");
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Notification processing failed.");

                    await channel.BasicNackAsync(
                        deliveryTag: args.DeliveryTag,
                        multiple: false,
                        requeue: true,
                        cancellationToken: stoppingToken);
                }
            };

            await channel.BasicConsumeAsync(
                queue: queueName,
                autoAck: false,
                consumer: consumer,
                cancellationToken: stoppingToken);

            logger.LogInformation(
                "NotificationService connected. Queue: {Queue}",
                queueName);

            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("NotificationService is stopping.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "NotificationService failed.");
            throw;
        }
    }
}
