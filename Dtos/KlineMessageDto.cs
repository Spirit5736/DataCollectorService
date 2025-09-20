using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DataCollectorService.Dtos
{
    public class KlineMessageDto
    {
        public string Symbol { get; set; } = null!;
        public string Interval { get; set; } = null!;
        public ByBitKlineDto KlineData { get; set; } = null!;
    }
}