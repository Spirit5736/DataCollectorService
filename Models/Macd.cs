using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DataCollectorService.Models
{
    [Table("macd")]
    public class Macd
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
        public DateTime Timestamp { get; set; }

        [Required]
        public decimal Diff { get; set; }

        [Required]
        public decimal Dea { get; set; }

        [Required]
        public decimal MacdValue { get; set; }
    }
} 