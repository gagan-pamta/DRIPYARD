using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Dripyard.Utility
{
    public class SD
    {
        //Roles
        public const string Role_Admin = "Admin";
        public const string Role_Company = "Company";
        public const string Role_Individual = "Individual";
        public const string Role_Employee = "Employee";



        //Order Status
        public const string OrderStatusPending = "Pending";
        public const string OrderStatusApproved = "Approved";
        public const string OrderStatusInProgress = "InProgress";
        public const string OrderStatusInShipped = "Shipped";
        public const string OrderStatusInCancelled = "Cancelled";
        public const string OrderStatusInRefunded = "Refunded";




        //Payment Status
        public const string PaymentStatusPending = "Pending";
        public const string PaymentStatusApproved = "Approved";
        public const string PaymentStatusDelayed = "Delayed";
        public const string PaymentStatusRejected = "Rejected";




        //Session Key
        public const string Ss_cartSessionCount = "Cart Count Session";


        //Price Selection
        public static double GetPriceBasedOnQuantity(double quantity, double price, double price50, double price100)
        {
            if (quantity < 50)
                return price;
            else if (price < 100)
                return price50;
            return price100;
        }
    }
}
