using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DataCollectorService.Models
{
    [Table("trades")]
    public class Trade
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public DateTime OpenDate { get; set; }

        public DateTime? CloseDate { get; set; }

        [Required]
        [MaxLength(20)]
        public string Symbol { get; set; } = null!;

        [Required]
        [MaxLength(10)]
        public string Position { get; set; } = null!;

        [Column(TypeName = "numeric(18,8)")]
        public decimal EntryPrice { get; set; }

        [Column(TypeName = "numeric(18,8)")]
        public decimal Quantity { get; set; }

        [Column(TypeName = "numeric(18,8)")]
        public decimal TakeProfit { get; set; }

        [Column(TypeName = "numeric(18,8)")]
        public decimal StopLoss { get; set; }

        [Column(TypeName = "numeric(18,8)")]
        public decimal? Result { get; set; }

        [Required]
        [MaxLength(10)]
        public string Status { get; set; } = "Open";

        [MaxLength(50)]
        public string? OrderId { get; set; }

        [MaxLength(2000)]
        public string? Notes { get; set; }

        [MaxLength(100)]
        public string? Strategy { get; set; }
    }
} 