using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DataCollectorService.Models
{
    [Table("rsi")]
    public class Rsi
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
        public decimal Value { get; set; }
    }
} 