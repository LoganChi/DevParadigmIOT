using DevParadigm.IOT.Models;
using Microsoft.EntityFrameworkCore;

namespace DevParadigm.IOT.DbContexts;

public class IoTWriteDbContext : DbContext
{
    public IoTWriteDbContext(DbContextOptions<IoTWriteDbContext> options) : base(options) { }

    public DbSet<LoadingTask> LoadingTasks { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<LoadingTask>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Status).IsRequired();
        });
    }
}
