using DataCollectorService.Dtos;
using DataCollectorService.Models;

namespace DataCollectorService.Mappers
{
    public class BybitDtoMapper
    {
         public static Kline ToKline(ByBitKlineDto dto, string symbol, string interval)
        {
            return new Kline
            {
                Symbol = symbol,
                Interval = interval,
                StartTime = dto.StartTime,
                OpenPrice = dto.OpenPrice,
                HighPrice = dto.HighPrice,
                LowPrice = dto.LowPrice,
                ClosePrice = dto.ClosePrice,
                Volume = dto.Volume,
                Turnover = dto.Turnover
            };
        }
    }
}