using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DataCollectorService.DbContexts;
using DataCollectorService.Interfaces;
using DataCollectorService.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DataCollectorService.Services
{
    public class TickService : ITickService
    {
        private readonly KlineDbContext _dbContext;
        private readonly ILogger<TickService> _logger;

        public TickService(KlineDbContext dbContext, ILogger<TickService> logger)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task SaveTickAsync(Tick tick)
        {
            if (tick == null)
                throw new ArgumentNullException(nameof(tick));

            try
            {
                var exists = await _dbContext.Ticks.AnyAsync(t =>
                    t.Symbol == tick.Symbol &&
                    t.ExecId == tick.ExecId);

                if (!exists)
                {
                    _dbContext.Ticks.Add(tick);
                    await _dbContext.SaveChangesAsync();
                    _logger.LogDebug("Saved tick {ExecId} for {Symbol} to base table", tick.ExecId, tick.Symbol);
                }
                else
                {
                    _logger.LogDebug("Tick {ExecId} for {Symbol} already exists in base table", tick.ExecId, tick.Symbol);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving tick {ExecId} for {Symbol} to base table", tick.ExecId, tick.Symbol);
                throw;
            }
        }

        public async Task SaveTickDynamicAsync(Tick tick)
        {
            if (tick == null)
                throw new ArgumentNullException(nameof(tick));

            try
            {
                var tableName = GetTickTableName(tick.Symbol);
                var constraintName = $"unique_{tableName}_execid";

                await CreateTickTableIfNotExistsAsync(tableName, constraintName);
                var insertSql = $@"
                    INSERT INTO ""{tableName}"" (""ExecutionTime"", ""Price"", ""Size"", ""Side"", ""ExecId"", ""IsBlockTrade"", ""CreatedAt"")
                    VALUES (@p0, @p1, @p2, @p3, @p4, @p5, @p6)
                    ON CONFLICT (""ExecId"") DO NOTHING;
                ";

                var rowsAffected = await _dbContext.Database.ExecuteSqlRawAsync(insertSql,
                    tick.ExecutionTime, tick.Price, tick.Size, tick.Side, 
                    tick.ExecId, tick.IsBlockTrade, tick.CreatedAt);

                if (rowsAffected > 0)
                {
                    _logger.LogDebug("Saved tick {ExecId} for {Symbol} to dynamic table {TableName}", 
                        tick.ExecId, tick.Symbol, tableName);
                }
                else
                {
                    _logger.LogDebug("Tick {ExecId} for {Symbol} already exists in dynamic table {TableName}", 
                        tick.ExecId, tick.Symbol, tableName);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving tick {ExecId} for {Symbol} to dynamic table", tick.ExecId, tick.Symbol);
                throw;
            }
        }

        public async Task SaveTicksBatchAsync(List<Tick> ticks)
        {
            if (ticks == null || !ticks.Any())
                return;

            var ticksBySymbol = ticks.GroupBy(t => t.Symbol);

            foreach (var group in ticksBySymbol)
            {
                var symbol = group.Key;
                var symbolTicks = group.ToList();
                
                try
                {
                    var tableName = GetTickTableName(symbol);
                    var constraintName = $"unique_{tableName}_execid";

                    await CreateTickTableIfNotExistsAsync(tableName, constraintName);
                    var valuesClauses = new List<string>();
                    var parameters = new List<object>();
                    
                    for (int i = 0; i < symbolTicks.Count; i++)
                    {
                        var tick = symbolTicks[i];
                        var paramOffset = i * 7;
                        
                        valuesClauses.Add($"(@p{paramOffset}, @p{paramOffset + 1}, @p{paramOffset + 2}, @p{paramOffset + 3}, @p{paramOffset + 4}, @p{paramOffset + 5}, @p{paramOffset + 6})");
                        
                        parameters.AddRange(new object[] {
                            tick.ExecutionTime, tick.Price, tick.Size, tick.Side, 
                            tick.ExecId, tick.IsBlockTrade, tick.CreatedAt
                        });
                    }

                    var batchInsertSql = $@"
                        INSERT INTO ""{tableName}"" (""ExecutionTime"", ""Price"", ""Size"", ""Side"", ""ExecId"", ""IsBlockTrade"", ""CreatedAt"")
                        VALUES {string.Join(", ", valuesClauses)}
                        ON CONFLICT (""ExecId"") DO NOTHING;
                    ";

                    var rowsAffected = await _dbContext.Database.ExecuteSqlRawAsync(batchInsertSql, parameters.ToArray());

                    _logger.LogInformation("Batch saved {RowsAffected}/{TotalTicks} ticks for {Symbol} to table {TableName}", 
                        rowsAffected, symbolTicks.Count, symbol, tableName);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error batch saving {Count} ticks for {Symbol}", symbolTicks.Count, symbol);
                    
                    _logger.LogInformation("Falling back to individual tick saves for {Symbol}", symbol);
                    foreach (var tick in symbolTicks)
                    {
                        try
                        {
                            await SaveTickDynamicAsync(tick);
                        }
                        catch (Exception individualEx)
                        {
                            _logger.LogError(individualEx, "Error saving individual tick {ExecId} for {Symbol}", 
                                tick.ExecId, symbol);
                        }
                    }
                }
            }
        }

        public async Task<List<Tick>> GetTicksByDatesAsync(string symbol, DateTime start, DateTime end, int limit = 1000, int offset = 0)
        {
            if (string.IsNullOrWhiteSpace(symbol))
                throw new ArgumentException("Symbol cannot be null or empty", nameof(symbol));

            if (limit <= 0 || limit > 10000)
                throw new ArgumentException("Limit must be between 1 and 10000", nameof(limit));

            try
            {
                return await _dbContext.Ticks
                    .Where(t => t.Symbol == symbol && t.ExecutionTime >= start && t.ExecutionTime <= end)
                    .OrderBy(t => t.ExecutionTime)
                    .Skip(offset)
                    .Take(limit)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving ticks for {Symbol} from base table", symbol);
                throw;
            }
        }

        public async Task<List<TickDynamic>> GetTicksByDatesDynamicAsync(string symbol, DateTime start, DateTime end, int limit = 1000, int offset = 0)
        {
            if (string.IsNullOrWhiteSpace(symbol))
                throw new ArgumentException("Symbol cannot be null or empty", nameof(symbol));

            if (limit <= 0 || limit > 10000)
                throw new ArgumentException("Limit must be between 1 and 10000", nameof(limit));

            try
            {
                var tableName = GetTickTableName(symbol);

                if (!await TickTableExistsAsync(symbol))
                {
                    _logger.LogWarning("Tick table {TableName} does not exist for symbol {Symbol}", tableName, symbol);
                    return new List<TickDynamic>();
                }

                var sql = $@"
                    SELECT 
                        ""Id"", ""ExecutionTime"", ""Price"", ""Size"", 
                        ""Side"", ""ExecId"", ""IsBlockTrade"", ""CreatedAt""
                    FROM ""{tableName}""
                    WHERE ""ExecutionTime"" >= @p0 AND ""ExecutionTime"" <= @p1
                    ORDER BY ""ExecutionTime""
                    LIMIT @p2 OFFSET @p3
                ";

                return await _dbContext.Set<TickDynamic>()
                    .FromSqlRaw(sql, start, end, limit, offset)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving dynamic ticks for {Symbol}", symbol);
                throw;
            }
        }

        public async Task<int> GetTicksCountAsync(string symbol, DateTime start, DateTime end)
        {
            if (string.IsNullOrWhiteSpace(symbol))
                throw new ArgumentException("Symbol cannot be null or empty", nameof(symbol));

            try
            {
                var tableName = GetTickTableName(symbol);

                if (!await TickTableExistsAsync(symbol))
                {
                    return 0;
                }

                var sql = $@"
                    SELECT COUNT(*)
                    FROM ""{tableName}""
                    WHERE ""ExecutionTime"" >= @p0 AND ""ExecutionTime"" <= @p1
                ";

                var result = await _dbContext.Database.SqlQueryRaw<int>(sql, start, end).FirstOrDefaultAsync();
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting ticks count for {Symbol}", symbol);
                return 0;
            }
        }

        public async Task<bool> TickTableExistsAsync(string symbol)
        {
            try
            {
                var tableName = GetTickTableName(symbol);
                var sql = @"
                    SELECT EXISTS (
                        SELECT 1 
                        FROM information_schema.tables 
                        WHERE table_name = @p0
                    )
                ";

                var result = await _dbContext.Database.SqlQueryRaw<bool>(sql, tableName).FirstOrDefaultAsync();
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if tick table exists for {Symbol}", symbol);
                return false;
            }
        }

        public async Task<TickDynamic?> GetLastTickAsync(string symbol)
        {
            if (string.IsNullOrWhiteSpace(symbol))
                throw new ArgumentException("Symbol cannot be null or empty", nameof(symbol));

            try
            {
                var tableName = GetTickTableName(symbol);

                if (!await TickTableExistsAsync(symbol))
                {
                    return null;
                }

                var sql = $@"
                    SELECT 
                        ""Id"", ""ExecutionTime"", ""Price"", ""Size"", 
                        ""Side"", ""ExecId"", ""IsBlockTrade"", ""CreatedAt""
                    FROM ""{tableName}""
                    ORDER BY ""ExecutionTime"" DESC
                    LIMIT 1
                ";

                return await _dbContext.Set<TickDynamic>()
                    .FromSqlRaw(sql)
                    .FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting last tick for {Symbol}", symbol);
                return null;
            }
        }

        public async Task<TickDynamic?> GetFirstTickAsync(string symbol)
        {
            if (string.IsNullOrWhiteSpace(symbol))
                throw new ArgumentException("Symbol cannot be null or empty", nameof(symbol));

            try
            {
                var tableName = GetTickTableName(symbol);

                if (!await TickTableExistsAsync(symbol))
                {
                    return null;
                }

                var sql = $@"
                    SELECT 
                        ""Id"", ""ExecutionTime"", ""Price"", ""Size"", 
                        ""Side"", ""ExecId"", ""IsBlockTrade"", ""CreatedAt""
                    FROM ""{tableName}""
                    ORDER BY ""ExecutionTime"" ASC
                    LIMIT 1
                ";

                return await _dbContext.Set<TickDynamic>()
                    .FromSqlRaw(sql)
                    .FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting first tick for {Symbol}", symbol);
                return null;
            }
        }

        private async Task CreateTickTableIfNotExistsAsync(string tableName, string constraintName)
        {
            var createTableSql = $@"
                CREATE TABLE IF NOT EXISTS ""{tableName}"" (
                    ""Id"" SERIAL PRIMARY KEY,
                    ""ExecutionTime"" TIMESTAMPTZ NOT NULL,
                    ""Price"" NUMERIC(18,8) NOT NULL,
                    ""Size"" NUMERIC(18,8) NOT NULL,
                    ""Side"" VARCHAR(4) NOT NULL,
                    ""ExecId"" VARCHAR(100) NOT NULL,
                    ""IsBlockTrade"" BOOLEAN NOT NULL DEFAULT FALSE,
                    ""CreatedAt"" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                    CONSTRAINT {constraintName} UNIQUE (""ExecId"")
                );
                
                CREATE INDEX IF NOT EXISTS ""idx_{tableName}_executiontime"" ON ""{tableName}"" (""ExecutionTime"");
                CREATE INDEX IF NOT EXISTS ""idx_{tableName}_price"" ON ""{tableName}"" (""Price"");
            ";

            await _dbContext.Database.ExecuteSqlRawAsync(createTableSql);
        }

        private static string GetTickTableName(string symbol)
        {
            return $"{symbol.ToLower()}_tick";
        }
    }
}
