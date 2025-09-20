namespace DataCollectorService.Dtos.Responses
{
    public class TicksInfoResponse
    {
        public string Symbol { get; set; } = null!;
        public bool TableExists { get; set; }
        public DateTime? FirstAvailableTick { get; set; }
        public DateTime? LastAvailableTick { get; set; }
        public int TotalTicksCount { get; set; }
        public double DataSpanDays { get; set; }
        public string? Message { get; set; }
    }
}
