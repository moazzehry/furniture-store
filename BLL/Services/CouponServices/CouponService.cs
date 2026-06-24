using AutoMapper;
using BLL.Models.CouponDtos;
using DAL.Models;
using DAL.Presistance.UnitOfWork;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BLL.Services.CouponServices
{
    public class CouponService : ICouponService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public CouponService(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        public async Task<IEnumerable<CouponDto>> GetAllAsync()
        {
            var coupons = await _unitOfWork.Coupons.GetAllAsync();
            return _mapper.Map<IEnumerable<CouponDto>>(coupons);
        }

        public async Task<CouponDto?> GetByIdAsync(int id)
        {
            var coupon = await _unitOfWork.Coupons.GetByIdAsync(id);
            return coupon == null ? null : _mapper.Map<CouponDto>(coupon);
        }

        public async Task<CouponDto?> GetByCodeAsync(string code)
        {
            var coupon = await _unitOfWork.Coupons.GetByCodeAsync(code);
            return coupon == null ? null : _mapper.Map<CouponDto>(coupon);
        }

        public async Task<CouponDto> CreateAsync(CouponCreateDto dto)
        {
            var coupon = _mapper.Map<Coupon>(dto);
            coupon.Code = coupon.Code.ToUpper();
            _unitOfWork.Coupons.Add(coupon);
            await _unitOfWork.CompleteAsync();
            return _mapper.Map<CouponDto>(coupon);
        }

        public async Task<bool> UpdateAsync(CouponUpdateDto dto)
        {
            var coupon = await _unitOfWork.Coupons.GetByIdAsync(dto.Id);
            if (coupon == null) return false;

            _mapper.Map(dto, coupon);
            coupon.Code = coupon.Code.ToUpper();
            _unitOfWork.Coupons.Update(coupon);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var coupon = await _unitOfWork.Coupons.GetByIdAsync(id);
            if (coupon == null) return false;

            _unitOfWork.Coupons.Delete(coupon);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> ValidateCouponAsync(string code)
        {
            var coupon = await _unitOfWork.Coupons.GetByCodeAsync(code);
            if (coupon == null || !coupon.IsActive) return false;

            if (coupon.ExpiryDate.HasValue && coupon.ExpiryDate.Value < DateTime.Now)
                return false;

            if (coupon.MaxUsage.HasValue && coupon.CurrentUsage >= coupon.MaxUsage.Value)
                return false;

            return true;
        }

        public async Task<bool> IncrementUsageAsync(string code)
        {
            var coupon = await _unitOfWork.Coupons.GetByCodeAsync(code);
            if (coupon == null) return false;

            coupon.CurrentUsage++;
            _unitOfWork.Coupons.Update(coupon);
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
