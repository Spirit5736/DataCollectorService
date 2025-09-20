using System.ComponentModel.DataAnnotations;
using DataCollectorService.Models;

namespace DataCollectorService.Dtos.Requests
{
    public class SaveTicksRequest
    {
        [Required]
        public List<Tick> Ticks { get; set; } = new();
    }
}
