namespace DataCollectorService.Dtos.Responses
{
    public class SaveTicksResponse
    {
        public bool Success { get; set; }
        public int SavedCount { get; set; }
        public string Message { get; set; } = null!;
    }
}
