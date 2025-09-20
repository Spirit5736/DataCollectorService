using DataCollectorService.DbContexts;
using DataCollectorService.Interfaces;
using DataCollectorService.Models;
using Microsoft.EntityFrameworkCore;

namespace DataCollectorService.Services
{
    public class KlineService : IKlineService
    {
        private readonly KlineDbContext _dbContext;

        public KlineService(KlineDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<KlineDynamic>> GetKlinesByDatesDynamicAsync(string symbol, string interval, DateTime start, DateTime end)
        {
            var tableName = $"{symbol}_{interval}".ToLower();

                    var sql = $@"
                SELECT 
                    ""Id"", ""StartTime"", ""OpenPrice"", ""HighPrice"", 
                    ""LowPrice"", ""ClosePrice"", ""Volume"", ""Turnover""
                FROM ""{tableName}""
                WHERE ""StartTime"" >= @p0 AND ""StartTime"" <= @p1
                ORDER BY ""StartTime""
            ";
            return await _dbContext.Set<KlineDynamic>().FromSqlRaw(sql, start, end).ToListAsync();
        }

        public async Task SaveKlineAsync(Kline kline)
        {
            var exists = await _dbContext.Klines.AnyAsync(c =>
                c.Symbol == kline.Symbol &&
                c.Interval == kline.Interval &&
                c.StartTime == kline.StartTime);

            if (!exists)
            {
                _dbContext.Klines.Add(kline);
                await _dbContext.SaveChangesAsync();
            }
        }

        public async Task SaveKlineDynamicAsync(Kline kline)
        {
            var tableName = $"{kline.Symbol}_{kline.Interval}".ToLower();
            var constraintName = $"unique_{tableName}_starttime";
            var createTableSql = $@"
                CREATE TABLE IF NOT EXISTS ""{tableName}"" (
                    ""Id"" SERIAL PRIMARY KEY,
                    ""StartTime"" TIMESTAMPTZ NOT NULL,
                    ""OpenPrice"" NUMERIC(18,8),
                    ""HighPrice"" NUMERIC(18,8),
                    ""LowPrice"" NUMERIC(18,8),
                    ""ClosePrice"" NUMERIC(18,8),
                    ""Volume"" NUMERIC(18,8),
                    ""Turnover"" NUMERIC(18,8),
                    CONSTRAINT {constraintName} UNIQUE (""StartTime"")
                );
            ";
            await _dbContext.Database.ExecuteSqlRawAsync(createTableSql);

            var insertSql = $@"
                INSERT INTO ""{tableName}"" (""StartTime"", ""OpenPrice"", ""HighPrice"", ""LowPrice"", ""ClosePrice"", ""Volume"", ""Turnover"")
                VALUES (@p0, @p1, @p2, @p3, @p4, @p5, @p6)
                ON CONFLICT (""StartTime"") DO NOTHING;
            ";
            await _dbContext.Database.ExecuteSqlRawAsync(insertSql,
                kline.StartTime, kline.OpenPrice, kline.HighPrice,
                kline.LowPrice, kline.ClosePrice, kline.Volume, kline.Turnover);
        }

        public async Task<List<Kline>> GetKlinesByDatesAsync(string symbol, string interval, DateTime start, DateTime end)
        {
            return await _dbContext.Klines
                .Where(k => k.Symbol == symbol && k.Interval == interval && k.StartTime >= start && k.StartTime <= end)
                .OrderBy(k => k.StartTime)
                .ToListAsync();
        }
    }
}
