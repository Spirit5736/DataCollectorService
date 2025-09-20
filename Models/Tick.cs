using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace DataCollectorService.Models
{
    [Table("ticks")]
    [Index(nameof(Symbol), nameof(ExecutionTime), IsUnique = true)]
    public class Tick
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(20)]
        public string Symbol { get; set; } = null!;

        [Required]
        public DateTime ExecutionTime { get; set; }

        [Column(TypeName = "numeric(18,8)")]
        public decimal Price { get; set; }

        [Column(TypeName = "numeric(18,8)")]
        public decimal Size { get; set; }

        [Required]
        [MaxLength(4)]
        public string Side { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string ExecId { get; set; } = null!;

        public bool IsBlockTrade { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
