
using AssignmentWorker;
using AssignmentWorker.Data;
using Microsoft.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);

// Kết nối SQL Server
builder.Services.AddDbContext<WorkerDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

// Đăng ký AssignmentWorker
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
