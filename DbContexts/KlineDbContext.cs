using DataCollectorService.Models;
using Microsoft.EntityFrameworkCore;

namespace DataCollectorService.DbContexts
{
    public class KlineDbContext : DbContext
    {
        public KlineDbContext(DbContextOptions<KlineDbContext> options)
            : base(options)
        {
        }

        public DbSet<Kline> Klines => Set<Kline>();
        public DbSet<Rsi> Rsi => Set<Rsi>();
        public DbSet<StochRsi> StochRsi => Set<StochRsi>();
        public DbSet<Ma> Ma => Set<Ma>();
        public DbSet<Boll> Boll => Set<Boll>();
        public DbSet<Macd> Macd => Set<Macd>();
        public DbSet<ParabolicSar> ParabolicSar => Set<ParabolicSar>();
        public DbSet<Trade> Trades => Set<Trade>();
        public DbSet<Tick> Ticks => Set<Tick>();

        

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Kline>()
                .HasIndex(c => new { c.Symbol, c.Interval, c.StartTime })
                .IsUnique();
            modelBuilder.Entity<KlineDynamic>().HasNoKey().ToView(null);
            modelBuilder.Entity<TickDynamic>().HasNoKey().ToView(null);
            
            modelBuilder.Entity<Tick>()
                .HasIndex(t => new { t.Symbol, t.ExecId })
                .IsUnique();
            modelBuilder.Entity<Tick>()
                .HasIndex(t => new { t.Symbol, t.ExecutionTime });
            
            modelBuilder.Entity<Rsi>()
                .HasIndex(r => new { r.Symbol, r.Interval, r.Timestamp })
                .IsUnique();
            modelBuilder.Entity<StochRsi>()
                .HasIndex(s => new { s.Symbol, s.Interval, s.Timestamp })
                .IsUnique();
            modelBuilder.Entity<Ma>()
                .HasIndex(m => new { m.Symbol, m.Interval, m.Timestamp })
                .IsUnique();
            modelBuilder.Entity<Boll>()
                .HasIndex(b => new { b.Symbol, b.Interval, b.Timestamp })
                .IsUnique();
            modelBuilder.Entity<Macd>()
                .HasIndex(m => new { m.Symbol, m.Interval, m.Timestamp })
                .IsUnique();
            modelBuilder.Entity<ParabolicSar>()
                .HasIndex(p => new { p.Symbol, p.Interval, p.Timestamp })
                .IsUnique();
            modelBuilder.Entity<Trade>()
                .HasIndex(t => t.OrderId)
                .IsUnique();
        }
    }
}