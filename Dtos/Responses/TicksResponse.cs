using DataCollectorService.Models;

namespace DataCollectorService.Dtos.Responses
{
    public class TicksResponse
    {
        public List<TickDynamic> Data { get; set; } = new();
        public PaginationInfo Pagination { get; set; } = new();
        public TicksMetadata Metadata { get; set; } = new();
    }
}
