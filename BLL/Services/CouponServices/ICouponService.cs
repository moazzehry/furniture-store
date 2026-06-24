using BLL.Models.CouponDtos;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BLL.Services.CouponServices
{
    public interface ICouponService
    {
        Task<IEnumerable<CouponDto>> GetAllAsync();
        Task<CouponDto?> GetByIdAsync(int id);
        Task<CouponDto?> GetByCodeAsync(string code);
        Task<CouponDto> CreateAsync(CouponCreateDto dto);
        Task<bool> UpdateAsync(CouponUpdateDto dto);
        Task<bool> DeleteAsync(int id);
        Task<bool> ValidateCouponAsync(string code);
        Task<bool> IncrementUsageAsync(string code);
    }
}
