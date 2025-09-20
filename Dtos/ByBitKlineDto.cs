namespace DataCollectorService.Dtos
{
    public class ByBitKlineDto
    {
        public DateTime StartTime { get; set; }
        public decimal OpenPrice { get; set; }
        public decimal HighPrice { get; set; }
        public decimal LowPrice { get; set; }
        public decimal ClosePrice { get; set; }
        public decimal Volume { get; set; }
        public decimal Turnover { get; set; }
    }
}