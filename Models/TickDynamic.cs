using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace DataCollectorService.Models
{
    public class TickDynamic
    {
        public int Id { get; set; }
        public DateTime ExecutionTime { get; set; }
        
        [Column(TypeName = "numeric(18,8)")]
        public decimal Price { get; set; }
        
        [Column(TypeName = "numeric(18,8)")]
        public decimal Size { get; set; }
        
        public string Side { get; set; } = null!;
        public string ExecId { get; set; } = null!;
        public bool IsBlockTrade { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
