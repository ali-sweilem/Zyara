using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Zyara.Domain.Entities;
using Zyara.Domain.Enums;
using Zyara.Repositories.Data.Repositories;
using Zyara.Services.Features.Payments.Dtos;
using Zyara.Services.Features.Payments.Interface;

namespace Zyara.Services.Features.Payments
{
    public class PaymentService : IPaymentService
    {
        private readonly IRepository<Booking> _bookingRepo;
        private readonly IRepository<Payment> _paymentRepo;
        private readonly IUnitOfWork _unitOfWork;

        public PaymentService(IRepository<Booking> bookingRepo, IRepository<Payment> paymentRepo, IUnitOfWork unitOfWork)
        {
            _bookingRepo = bookingRepo;
            _paymentRepo = paymentRepo;
            _unitOfWork = unitOfWork;
        }

        public async Task<PaymentDto?> GetPaymentDetailsAsync(int bookingId)
        {
            var booking = await _bookingRepo.Query()
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null) return null;

            return new PaymentDto
            {
                BookingId = booking.Id,
                TotalPrice = booking.TotalPrice,
                Method = "Cash on Arrival"
            };
        }

        public async Task<bool> AddPaymentAsync(int bookingId)
        {
            var booking = await _bookingRepo.Query()
                .Include(b => b.Payment)
                .Include(b => b.Service)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null) return false;

            // 1. إنشاء سجل الدفع إن لم يكن موجوداً
            if (booking.Payment == null)
            {
                var payment = new Payment
                {
                    BookingId = booking.Id,
                    Method = PaymentMethod.CashOnArrival, // 0 in SQL
                    Status = PaymentStatus.Pending,       // 0 in SQL
                    Amount = booking.TotalPrice,
                    RefundedAmount = 0m
                };

                _paymentRepo.Add(payment);
            }

            // 2. توليد OTP إذا كانت الخدمة زيارة منزلية
            bool isHomeVisit = booking.Service != null &&
                               booking.Service.Type != ServiceType.RemoteConsultation;

            if (isHomeVisit && string.IsNullOrEmpty(booking.OtpCode))
            {
                booking.OtpCode = Random.Shared.Next(1000, 10000).ToString();
            }

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<string?> GenerateOtpAsync(int bookingId)
        {
            var booking = await _bookingRepo.Query()
                .Include(b => b.Service)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null) return null;

            bool isHomeVisit = booking.Service != null &&
                               booking.Service.Type != ServiceType.RemoteConsultation;

            if (isHomeVisit)
            {
                string otp = Random.Shared.Next(1000, 10000).ToString();
                booking.OtpCode = otp;
                await _unitOfWork.SaveChangesAsync();
                return otp;
            }

            booking.OtpCode = string.Empty;
            await _unitOfWork.SaveChangesAsync();
            return null;
        }

        public async Task<BookingConfirmationDto?> GetBookingConfirmationAsync(int bookingId)
        {
            var booking = await _bookingRepo.Query()
                .Include(b => b.Service)
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null) return null;

            bool isHomeVisit = booking.Service != null &&
                               booking.Service.Type != ServiceType.RemoteConsultation;

            return new BookingConfirmationDto
            {
                BookingId = booking.Id,
                Status = booking.Status,
                TotalPrice = booking.TotalPrice,
                OtpCode = booking.OtpCode,
                IsHomeVisit = isHomeVisit
            };
        }

        public Task<bool> CaptureAsync(int bookingId) => Transition(bookingId, p => p.Capture());

        public Task<bool> ReleaseAsync(int bookingId) => Transition(bookingId, p => p.Release());

        public Task<bool> RefundAsync(int bookingId, decimal amount) => Transition(bookingId, p => p.Refund(amount));

        private async Task<bool> Transition(int bookingId, Action<Payment> change)
        {
            var payment = await _paymentRepo.FirstOrDefaultAsync(p => p.BookingId == bookingId);
            if (payment is null || payment.Method != PaymentMethod.OnlinePayment) return false;

            try
            {
                change(payment);   // the Payment entity validates the transition
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentOutOfRangeException)
            {
                return false;
            }

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
