
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using SupportAPI.Data;
using SupportAPI.Models;

var builder = WebApplication.CreateBuilder(args);

// Kết nối SQL Server
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

var app = builder.Build();

// API kiểm tra ứng dụng
app.MapGet("/", () => "Customer Support API is running!");

// API kiểm tra Database
app.MapGet("/test-db", async (AppDbContext db) =>
{
    bool connected = await db.Database.CanConnectAsync();

    return connected
        ? Results.Ok("Ket noi SQL Server thanh cong!")
        : Results.Problem("Khong the ket noi SQL Server!");
});

// API thử gửi tin nhắn RabbitMQ
app.MapPost("/test-rabbitmq", async (IConfiguration configuration) =>
{
    var host = configuration["RabbitMQ:Host"] ?? "localhost";
    var port = int.Parse(configuration["RabbitMQ:Port"] ?? "5672");
    var username = configuration["RabbitMQ:Username"] ?? "supportuser";
    var password = configuration["RabbitMQ:Password"] ?? "supportpass123";
    var queueName = configuration["RabbitMQ:Queue"] ?? "ticket_assignment_queue";

    var factory = new ConnectionFactory
    {
        HostName = host,
        Port = port,
        UserName = username,
        Password = password
    };

    try
    {
        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();

        await channel.QueueDeclareAsync(
            queue: queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null
        );

        var message = "Test Ticket message from SupportAPI";
        var body = Encoding.UTF8.GetBytes(message);

        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: queueName,
            body: body
        );

        return Results.Ok(new
        {
            message = "Gui tin nhan RabbitMQ thanh cong!",
            queue = queueName,
            content = message
        });
    }
    catch (Exception ex)
    {
        return Results.Problem(detail: ex.Message);
    }
});

// API lấy danh sách Ticket
// GET: /api/tickets
app.MapGet("/api/tickets", async (AppDbContext db) =>
{
    var tickets = await db.Tickets
        .OrderByDescending(t => t.CreatedAt)
        .ToListAsync();

    return Results.Ok(tickets);
});

// API tạo Ticket thật và gửi Ticket vào RabbitMQ
app.MapPost("/api/tickets", async (
    CreateTicketRequest request,
    AppDbContext db,
    IConfiguration configuration) =>
{
    // Kiểm tra nội dung Ticket
    if (string.IsNullOrWhiteSpace(request.Content))
    {
        return Results.BadRequest("Noi dung Ticket khong duoc de trong!");
    }

    // Kiểm tra UserId
    bool userExists = await db.Users.AnyAsync(
        user => user.Id == request.UserId
    );

    if (!userExists)
    {
        return Results.BadRequest(
            $"UserId {request.UserId} khong ton tai trong Database!"
        );
    }

    // Tạo Ticket
    var ticket = new Ticket
    {
        UserId = request.UserId,
        Content = request.Content,
        Priority = request.Priority,
        Status = "New",
        CreatedAt = DateTime.UtcNow
    };

    // Lưu Ticket vào SQL Server
    db.Tickets.Add(ticket);
    await db.SaveChangesAsync();

    // Cấu hình RabbitMQ
    var host = configuration["RabbitMQ:Host"] ?? "localhost";
    var port = int.Parse(configuration["RabbitMQ:Port"] ?? "5672");
    var username = configuration["RabbitMQ:Username"] ?? "supportuser";
    var password = configuration["RabbitMQ:Password"] ?? "supportpass123";
    var queueName = configuration["RabbitMQ:Queue"] ?? "ticket_assignment_queue";

    var factory = new ConnectionFactory
    {
        HostName = host,
        Port = port,
        UserName = username,
        Password = password
    };

    try
    {
        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();

        // Tạo hàng đợi nếu chưa có
        await channel.QueueDeclareAsync(
            queue: queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null
        );

        // Tạo nội dung tin nhắn Ticket
        var ticketMessage = new
        {
            TicketId = ticket.Id,
            ticket.UserId,
            ticket.Content,
            ticket.Priority,
            ticket.Status,
            ticket.CreatedAt
        };

        var jsonMessage = JsonSerializer.Serialize(ticketMessage);
        var body = Encoding.UTF8.GetBytes(jsonMessage);

        // Gửi Ticket vào RabbitMQ
        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: queueName,
            body: body
        );

        return Results.Created(
            $"/api/tickets/{ticket.Id}",
            new
            {
                message = "Tao Ticket va gui RabbitMQ thanh cong!",
                ticket
            }
        );
    }
    catch (Exception ex)
    {
        return Results.Problem(
            title: "Ticket da duoc luu nhung gui RabbitMQ that bai",
            detail: ex.Message
        );
    }
});

app.Run();
