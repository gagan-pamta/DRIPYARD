using Dripyard.Utility;
using System;
using System.Collections.Generic;
using System.Text;

namespace Dripyard.Utility
{
    public class NotificationService
    {
        private readonly SmsService _smsService;
        private readonly CallService _callService;

        public NotificationService(SmsService smsService, CallService callService)
        {
            _smsService = smsService;
            _callService = callService;
        }

        public async Task SendOrderNotification(
      string phone,
      string orderId,
      decimal amount,
      string orderStatus,
      DateTime orderDate,
      string transactionId)
        {
            string formattedDate = orderDate.ToString("dd MMM yyyy, hh:mm tt");

            string smsMessage = $"Order #{orderId} confirmed!\n" +
                      $"Amount: ₹{amount}\n" +
                      $"Payment Status: {orderStatus}\n" +
                      $"Date: {formattedDate}\n" +
                      $"Transaction ID: {transactionId}";

            string callMessage = $"Hello! Your order number {orderId} has been confirmed. " +
                       $"Total amount is {amount} rupees. " +
                       $"Order status is {orderStatus}. " +
                       $"Transaction ID is {transactionId}. " +
                       $"Thank you for shopping with us.";

            await _smsService.SendSmsAsync(phone, smsMessage);

            await Task.Delay(2000);

            await _callService.MakeCallAsync(phone, callMessage);
        }
    }
}