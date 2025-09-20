namespace DataCollectorService.Dtos.Responses
{
    public class TicksMetadata
    {
        public string Symbol { get; set; } = null!;
        public DateTime RequestedStart { get; set; }
        public DateTime RequestedEnd { get; set; }
        public DateTime? ActualStart { get; set; }
        public DateTime? ActualEnd { get; set; }
        public DateTime? FirstAvailableTick { get; set; }
        public DateTime? LastAvailableTick { get; set; }
        public bool TableExists { get; set; }
    }
}
