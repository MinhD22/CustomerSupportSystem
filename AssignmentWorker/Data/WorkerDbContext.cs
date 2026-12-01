
using AssignmentWorker.Models;
using Microsoft.EntityFrameworkCore;

namespace AssignmentWorker.Data;

public class WorkerDbContext : DbContext
{
    public WorkerDbContext(
        DbContextOptions<WorkerDbContext> options)
        : base(options)
    {
    }

    public DbSet<Ticket> Tickets => Set<Ticket>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.ToTable("Tickets");

            entity.HasKey(ticket => ticket.Id);

            entity.Property(ticket => ticket.Id)
                .ValueGeneratedOnAdd();
        });
    }
}
