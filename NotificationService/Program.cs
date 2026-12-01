
using NotificationService.Hubs;
using NotificationService.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR();

builder.Services.AddHostedService<RabbitMqNotificationWorker>();

var app = builder.Build();

app.MapGet("/", () => "NotificationService is running!");

app.MapHub<NotificationHub>("/notificationHub");

app.Run();
