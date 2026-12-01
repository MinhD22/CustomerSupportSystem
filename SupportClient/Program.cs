
using Microsoft.AspNetCore.SignalR.Client;

Console.WriteLine("SupportClient dang ket noi SignalR...");

var connection = new HubConnectionBuilder()
    .WithUrl("http://localhost:5038/notificationHub")
    .WithAutomaticReconnect()
    .Build();

// Lang nghe thong bao tu NotificationService
connection.On<string>("ReceiveNotification", message =>
{
    Console.ForegroundColor = ConsoleColor.Green;

    Console.WriteLine();
    Console.WriteLine("===== THONG BAO MOI =====");
    Console.WriteLine(message);
    Console.WriteLine("=========================");

    Console.ResetColor();
});

connection.Reconnecting += error =>
{
    Console.WriteLine("SignalR dang ket noi lai...");
    return Task.CompletedTask;
};

connection.Reconnected += connectionId =>
{
    Console.WriteLine("SignalR da ket noi lai!");
    return Task.CompletedTask;
};

try
{
    await connection.StartAsync();

    Console.WriteLine("SupportClient da ket noi SignalR!");
    Console.WriteLine("Dang cho thong bao...");
    Console.WriteLine("Nhan Ctrl+C de dung.");

    await Task.Delay(Timeout.Infinite);
}
catch (Exception ex)
{
    Console.WriteLine("Khong ket noi duoc SignalR:");
    Console.WriteLine(ex.Message);
}
