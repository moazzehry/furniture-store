using System;
using System.ComponentModel.DataAnnotations;

namespace BLL.Models.CouponDtos
{
    public class CouponDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = null!;
        public int DiscountPercentage { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public bool IsActive { get; set; }
        public int? MaxUsage { get; set; }
        public int CurrentUsage { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CouponCreateDto
    {
        [Required(ErrorMessage = "رمز الكوبون مطلوب")]
        public string Code { get; set; } = null!;

        [Required(ErrorMessage = "نسبة الخصم مطلوبة")]
        [Range(1, 100, ErrorMessage = "نسبة الخصم يجب أن تكون بين 1 و 100")]
        public int DiscountPercentage { get; set; }

        public DateTime? ExpiryDate { get; set; }

        public bool IsActive { get; set; } = true;

        public int? MaxUsage { get; set; }
    }

    public class CouponUpdateDto : CouponCreateDto
    {
        public int Id { get; set; }
    }
}
