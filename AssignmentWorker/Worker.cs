
using System.Text;
using System.Text.Json;
using AssignmentWorker.Data;
using AssignmentWorker.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace AssignmentWorker;

public class Worker(
    ILogger<Worker> logger,
    IConfiguration configuration,
    IServiceScopeFactory scopeFactory) : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var host = configuration["RabbitMQ:Host"] ?? "localhost";
        var port = int.Parse(configuration["RabbitMQ:Port"] ?? "5672");
        var username = configuration["RabbitMQ:Username"] ?? "supportuser";
        var password = configuration["RabbitMQ:Password"] ?? "supportpass123";

        var queueName = configuration["RabbitMQ:Queue"]
                        ?? "ticket_assignment_queue";

        // Queue nhận thông báo
        var notificationQueue = configuration["RabbitMQ:NotificationQueue"]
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

            // Queue phân công ticket
            await channel.QueueDeclareAsync(
                queue: queueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken: stoppingToken);

            // Queue gửi thông báo
            await channel.QueueDeclareAsync(
                queue: notificationQueue,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken: stoppingToken);

            // Mỗi lần chỉ xử lý một message
            await channel.BasicQosAsync(
                prefetchSize: 0,
                prefetchCount: 1,
                global: false,
                cancellationToken: stoppingToken);

            var consumer = new AsyncEventingBasicConsumer(channel);

            consumer.ReceivedAsync += async (sender, args) =>
            {
                try
                {
                    var body = args.Body.ToArray();
                    var json = Encoding.UTF8.GetString(body);

                    var message = JsonSerializer.Deserialize<TicketMessage>(
                        json,
                        new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });

                    if (message == null)
                    {
                        logger.LogWarning("Invalid Ticket message.");

                        await channel.BasicAckAsync(
                            args.DeliveryTag,
                            false,
                            stoppingToken);

                        return;
                    }

                    logger.LogInformation(
                        "Received TicketId: {TicketId}",
                        message.TicketId);

                    // Tạo scope để sử dụng DbContext
                    using var scope = scopeFactory.CreateScope();

                    var db = scope.ServiceProvider
                        .GetRequiredService<WorkerDbContext>();

                    var ticket = await db.Tickets
                        .FirstOrDefaultAsync(
                            t => t.Id == message.TicketId,
                            stoppingToken);

                    if (ticket == null)
                    {
                        logger.LogWarning(
                            "Ticket {TicketId} not found in database.",
                            message.TicketId);

                        await channel.BasicAckAsync(
                            args.DeliveryTag,
                            false,
                            stoppingToken);

                        return;
                    }

                    // Tránh phân công lại nếu message bị gửi trùng
                    if (!string.IsNullOrWhiteSpace(ticket.AssignedGroup))
                    {
                        logger.LogInformation(
                            "Ticket {TicketId} already assigned.",
                            ticket.Id);

                        await channel.BasicAckAsync(
                            args.DeliveryTag,
                            false,
                            stoppingToken);

                        return;
                    }

                    // Quy tắc phân công mẫu
                    if (ticket.Priority.Equals(
                        "High",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        ticket.AssignedGroup = "TechnicalSupport";
                        ticket.AssignedTo = "SupportAgent2";
                    }
                    else if (ticket.Priority.Equals(
                        "Medium",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        ticket.AssignedGroup = "CustomerSupport";
                        ticket.AssignedTo = "SupportAgent1";
                    }
                    else
                    {
                        ticket.AssignedGroup = "CustomerService";
                        ticket.AssignedTo = "SupportAgent1";
                    }

                    ticket.Status = "Assigned";

                    // Cập nhật Database trước
                    await db.SaveChangesAsync(stoppingToken);

                    logger.LogInformation(
                        "Ticket {TicketId} assigned to {AssignedTo}, group {AssignedGroup}",
                        ticket.Id,
                        ticket.AssignedTo,
                        ticket.AssignedGroup);

                    // Tạo nội dung thông báo
                    var notification = new
                    {
                        TicketId = ticket.Id,
                        UserId = ticket.UserId,
                        Content = ticket.Content,
                        Priority = ticket.Priority,
                        Status = ticket.Status,
                        AssignedTo = ticket.AssignedTo,
                        AssignedGroup = ticket.AssignedGroup,
                        Message = $"Ticket #{ticket.Id} đã được phân công cho {ticket.AssignedTo}"
                    };

                    var notificationJson =
                        JsonSerializer.Serialize(notification);

                    var notificationBody =
                        Encoding.UTF8.GetBytes(notificationJson);

                    // Gửi thông báo sang NotificationService
                    await channel.BasicPublishAsync(
                        exchange: string.Empty,
                        routingKey: notificationQueue,
                        mandatory: false,
                        basicProperties: new BasicProperties
                        {
                            Persistent = true
                        },
                        body: notificationBody,
                        cancellationToken: stoppingToken);

                    logger.LogInformation(
                        "Notification sent for TicketId: {TicketId}",
                        ticket.Id);

                    // ACK message sau khi phân công và gửi thông báo
                    await channel.BasicAckAsync(
                        args.DeliveryTag,
                        false,
                        stoppingToken);
                }
                catch (Exception ex)
                {
                    logger.LogError(
                        ex,
                        "Failed to process Ticket message.");

                    // Đưa message trở lại hàng đợi nếu xử lý lỗi
                    await channel.BasicNackAsync(
                        args.DeliveryTag,
                        false,
                        true,
                        stoppingToken);
                }
            };

            await channel.BasicConsumeAsync(
                queue: queueName,
                autoAck: false,
                consumer: consumer,
                cancellationToken: stoppingToken);

            logger.LogInformation(
                "AssignmentWorker connected. Queue: {Queue}",
                queueName);

            logger.LogInformation(
                "Notification queue: {Queue}",
                notificationQueue);

            await Task.Delay(
                Timeout.Infinite,
                stoppingToken);
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("AssignmentWorker is stopping.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "AssignmentWorker failed.");
            throw;
        }
    }
}
