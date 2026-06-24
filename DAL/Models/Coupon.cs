using System;
using System.ComponentModel.DataAnnotations;

namespace DAL.Models
{
    public class Coupon : BaseEntity
    {
        [Required]
        [MaxLength(50)]
        public string Code { get; set; } = null!;

        [Required]
        [Range(1, 100)]
        public int DiscountPercentage { get; set; }

        public DateTime? ExpiryDate { get; set; }

        public bool IsActive { get; set; } = true;

        // Optional: limit how many times it can be used overall
        public int? MaxUsage { get; set; }

        // Tracks how many times it was used
        public int CurrentUsage { get; set; } = 0;
    }
}
