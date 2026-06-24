using DAL.Models;
using DAL.Presistance.Repositories.Generic;
using System.Threading.Tasks;

namespace DAL.Presistance.Repositories.Coupons
{
    public interface ICouponRepository : IGenericRepository<Coupon>
    {
        Task<Coupon?> GetByCodeAsync(string code);
    }
}
