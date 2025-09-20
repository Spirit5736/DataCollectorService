namespace DataCollectorService.Dtos.Requests
{
    public class CloseTradeRequest
    {
        public string OrderId { get; set; } = null!;
        public decimal Result { get; set; }
        public DateTime CloseDate { get; set; }
    }
}
