namespace DataCollectorService.Dtos.Responses
{
    public class PaginationInfo
    {
        public int Limit { get; set; }
        public int Offset { get; set; }
        public int TotalCount { get; set; }
        public bool HasMore { get; set; }
    }
}
