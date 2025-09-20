using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace DataCollectorService.Models
{
    [Table("klines")]
    [Index(nameof(Symbol), nameof(Interval), nameof(StartTime), IsUnique = true)]
    public class Kline
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(20)]
        public string Symbol { get; set; } = null!;

        [Required]
        [MaxLength(10)]
        public string Interval { get; set; } = null!;

        [Required]
        public DateTime StartTime { get; set; }

        [Column(TypeName = "numeric(18,8)")]
        public decimal OpenPrice { get; set; }

        [Column(TypeName = "numeric(18,8)")]
        public decimal HighPrice { get; set; }

        [Column(TypeName = "numeric(18,8)")]
        public decimal LowPrice { get; set; }

        [Column(TypeName = "numeric(18,8)")]
        public decimal ClosePrice { get; set; }

        [Column(TypeName = "numeric(18,8)")]
        public decimal Volume { get; set; }

        [Column(TypeName = "numeric(18,8)")]
        public decimal Turnover { get; set; }
        public string? CompositeIndexHack => null;
    }
}