using Dripyard.DataAccess.Repository.IRepository;
using Dripyard.Models;
using Dripyard.Utility;
using Microsoft.AspNetCore.Mvc;
using Stripe;

namespace Dripyard.Areas.Customer.Controllers
{
    [Area("Customer")]
    public class PaymentController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;

        public PaymentController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        // ===================== PROCESS STRIPE PAYMENT =====================

        public async Task<OrderHeader> ProcessPayment(
            OrderHeader orderHeader,
            string stripeToken)
        {
            if (!string.IsNullOrEmpty(stripeToken))
            {
                var options = new ChargeCreateOptions()
                {
                    Amount = Convert.ToInt32(orderHeader.OrderTotal * 100),

                    Currency = "inr",

                    Description =
                        "Order Id : " + orderHeader.Id,

                    Source = stripeToken
                };

                var service = new ChargeService();

                Charge charge = service.Create(options);

                // FAILED
                if (charge.BalanceTransactionId == null)
                {
                    orderHeader.PaymentStatus =
                        SD.PaymentStatusRejected;

                    orderHeader.OrderStatus =
                        SD.OrderStatusInCancelled;
                }

                // SAVE TRANSACTION ID
                orderHeader.TransactionId =
                    charge.BalanceTransactionId;

                // SUCCESS
                if (charge.Status.ToLower() == "succeeded")
                {
                    orderHeader.PaymentStatus =
                        SD.PaymentStatusApproved;

                    orderHeader.OrderStatus =
                        SD.OrderStatusApproved;

                    orderHeader.PaymentDate =
                        DateTime.Now;
                }
                else
                {
                    orderHeader.PaymentStatus =
                        SD.PaymentStatusRejected;

                    orderHeader.OrderStatus =
                        SD.OrderStatusInCancelled;
                }
            }
            else
            {
                orderHeader.PaymentStatus =
                    SD.PaymentStatusRejected;

                orderHeader.OrderStatus =
                    SD.OrderStatusInCancelled;
            }

            return orderHeader;
        }
    }
}