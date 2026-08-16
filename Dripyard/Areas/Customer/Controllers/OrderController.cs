using Dripyard.DataAccess.Repository.IRepository;
using Dripyard.Models;
using Dripyard.Models.ViewModels;
using Dripyard.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text.Json;

namespace Dripyard.Areas.Customer.Controllers
{
    [Area("Customer")]
    [Authorize]
    public class OrderController : Controller
    {
        private readonly PaymentController _paymentController;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmailSender _emailSender;
        private readonly NotificationService _notificationService;

        public OrderController(
            IUnitOfWork unitOfWork,
            IEmailSender emailSender,
            NotificationService notificationService,
            PaymentController paymentController)
        {
            _unitOfWork = unitOfWork;
            _emailSender = emailSender;
            _notificationService = notificationService;
            _paymentController = paymentController;
        }

        [BindProperty]
        public ShoppingCartVM ShoppingCartVM { get; set; }

        // ===================== SUMMARY GET =====================

        public IActionResult Summary()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
            {
                return RedirectToAction("Index", "Home");
            }

            // ================= SELECTED PRODUCTS =================

            var selectedProductsJson =
                HttpContext.Session.GetString("SelectedProducts");

            List<int> selectedProducts = new List<int>();

            if (!string.IsNullOrEmpty(selectedProductsJson))
            {
                selectedProducts =
                    System.Text.Json.JsonSerializer
                    .Deserialize<List<int>>(selectedProductsJson);
            }

            // ================= CART ITEMS =================

            var cartItems = _unitOfWork.ShoppingCart
                .GetAll(
                    sc => sc.ApplicationUserId == userId,
                    includeProperties: "Product")
                .Where(c =>
                    selectedProducts.Contains(c.Id))
                .ToList();

            // ================= GET SELECTED ADDRESS =================

            var selectedAddressId =
                HttpContext.Session.GetInt32("SelectedAddressId");

            UserAddress userAddress = null;

            // GET SELECTED ADDRESS
            if (selectedAddressId != null)
            {
                userAddress = _unitOfWork.UserAddress
                    .FirstOrDefault(a =>
                        a.Id == selectedAddressId.Value &&
                        a.ApplicationUserId == userId);
            }

            // FALLBACK TO FIRST ADDRESS
            if (userAddress == null)
            {
                userAddress = _unitOfWork.UserAddress
                    .FirstOrDefault(a =>
                        a.ApplicationUserId == userId);
            }

            // ================= CREATE VIEWMODEL =================

            ShoppingCartVM = new ShoppingCartVM()
            {
                ListCart = cartItems,

                AddressList = _unitOfWork.UserAddress
                    .GetAll(a => a.ApplicationUserId == userId),

                OrderHeader = new OrderHeader()
            };

            // ================= APPLY ADDRESS =================

            if (userAddress != null)
            {
                ShoppingCartVM.OrderHeader.Name =
                    userAddress.Name;

                ShoppingCartVM.OrderHeader.PhoneNumber =
                    userAddress.PhoneNumber;

                ShoppingCartVM.OrderHeader.StreetAddress =
                    userAddress.StreetAddress;

                ShoppingCartVM.OrderHeader.City =
                    userAddress.City;

                ShoppingCartVM.OrderHeader.State =
                    userAddress.State;

                ShoppingCartVM.OrderHeader.PostalCode =
                    userAddress.PostalCode;
            }

            // ================= ORDER TOTAL =================

            ShoppingCartVM.OrderHeader.OrderTotal = 0;

            foreach (var item in ShoppingCartVM.ListCart)
            {
                item.Price = SD.GetPriceBasedOnQuantity(
                    item.Count,
                    item.Product.Price,
                    item.Product.Price50,
                    item.Product.Price100);

                ShoppingCartVM.OrderHeader.OrderTotal +=
                    item.Price * item.Count;
            }

            return View(ShoppingCartVM);
        }

        // ===================== SUMMARY POST =====================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Summary(
     ShoppingCartVM model,
     string stripeToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var selectedProductsJson =
                HttpContext.Session.GetString("SelectedProducts");

            if (selectedProductsJson == null)
                return RedirectToAction("Index", "Cart");

            var selectedProducts =
                JsonSerializer.Deserialize<List<int>>(selectedProductsJson);

            var cartItems = _unitOfWork.ShoppingCart
                .GetAll(
                    sc => sc.ApplicationUserId == userId,
                    includeProperties: "Product")
                .Where(c => selectedProducts.Contains(c.Id))
                .ToList();

            if (string.IsNullOrEmpty(model.OrderHeader.City) || string.IsNullOrEmpty(model.OrderHeader.Name))
            {
                TempData["error"] = "Please select or add a valid delivery address before placing the order.";
                return RedirectToAction(nameof(Summary));
            }

            // ===================== ORDER HEADER =====================

            OrderHeader orderHeader = new OrderHeader()
            {
                ApplicationUserId = userId,

                Name = model.OrderHeader.Name,
                PhoneNumber = model.OrderHeader.PhoneNumber,
                StreetAddress = model.OrderHeader.StreetAddress,
                City = model.OrderHeader.City,
                State = model.OrderHeader.State,
                PostalCode = model.OrderHeader.PostalCode,

                OrderDate = DateTime.Now,

                OrderStatus = SD.OrderStatusPending,
                PaymentStatus = SD.PaymentStatusPending,

                OrderTotal = 0
            };

            _unitOfWork.OrderHeader.Add(orderHeader);
            _unitOfWork.Save();

            // ===================== ORDER DETAILS =====================

            foreach (var item in cartItems)
            {
                item.Price = SD.GetPriceBasedOnQuantity(
                    item.Count,
                    item.Product.Price,
                    item.Product.Price50,
                    item.Product.Price100);

                orderHeader.OrderTotal +=
                    (item.Price * item.Count);

                OrderDetail orderDetail = new OrderDetail()
                {
                    OrderHeaderId = orderHeader.Id,
                    ProductId = item.ProductId,
                    Price = item.Price,
                    Count = item.Count
                };

                _unitOfWork.OrderDetail.Add(orderDetail);
            }

            _unitOfWork.Save();

            // ===================== PAYMENT =====================

            orderHeader = await _paymentController.ProcessPayment(
                orderHeader,
                stripeToken);

            _unitOfWork.Save();

            // ===================== SUCCESS =====================

            if (orderHeader.PaymentStatus == SD.PaymentStatusApproved)
            {
                // REMOVE CART ITEMS
                _unitOfWork.ShoppingCart.RemoveRange(cartItems);

                HttpContext.Session.Remove("SelectedProducts");

                _unitOfWork.Save();

                // UPDATE SESSION CART COUNT
                int updatedCount = _unitOfWork.ShoppingCart
                    .GetAll(sc => sc.ApplicationUserId == userId)
                    .Count();

                HttpContext.Session.SetInt32(
                    SD.Ss_cartSessionCount,
                    updatedCount);

                // USER — needed only for the account email
                var user = _unitOfWork.ApplicationUser
                    .FirstOrDefault(u => u.Id == userId);

                // ✅ Use selected address phone; fall back to account phone if empty
                string notificationPhone = !string.IsNullOrEmpty(orderHeader.PhoneNumber)
                    ? orderHeader.PhoneNumber
                    : user.PhoneNumber;

                // EMAIL — always goes to the logged-in account's email
                await _emailSender.SendEmailAsync(
                    user.Email,
                    "Order Confirmed 🎉",
                    $@"
            <div style='font-family: Arial, sans-serif; padding:20px;'>

                <h2 style='color:green;'>
                    Order Confirmed ✅
                </h2>

                <p>
                    Hi <b>{orderHeader.Name}</b>,
                </p>

                <p>
                    Thank you for shopping with us!
                </p>

                <hr/>

                <h3>📦 Order Details</h3>

                <p>
                    <b>Order ID:</b> {orderHeader.Id}<br/>

                    <b>Total Amount:</b>
                    ₹{orderHeader.OrderTotal}<br/>

                    <b>Order Date:</b>
                    {orderHeader.OrderDate}
                </p>

                <hr/>

                <h3>📍 Delivery Address</h3>

                <p>
                    {orderHeader.Name}<br/>

                    {orderHeader.StreetAddress}<br/>

                    {orderHeader.City},
                    {orderHeader.State}
                    - {orderHeader.PostalCode}<br/>

                    📞 {orderHeader.PhoneNumber}
                </p>

                <hr/>

                <p style='color:blue;'>
                    🚚 Your order will be delivered soon.
                </p>

                <br/>

                <p>
                    Thanks & Regards,<br/>
                    <b>Dripyard Team</b>
                </p>

            </div>");

                // ✅ SMS + CALL — now uses selected address phone number
                await _notificationService.SendOrderNotification(
                    "+91" + notificationPhone,
                    orderHeader.Id.ToString(),
                    (decimal)orderHeader.OrderTotal,
                    orderHeader.OrderStatus,
                    orderHeader.OrderDate,
                    orderHeader.TransactionId);
            }

            return RedirectToAction(
                "OrderConfirmation",
                new { id = orderHeader.Id });
        }

        // ===================== ORDER CONFIRMATION =====================

        public IActionResult OrderConfirmation(int id)
        {
            return View(id);
        }

        public IActionResult OrderHistory()
        {
            var claimsIdentity = (ClaimsIdentity)User.Identity;
            var userId = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Index", "Home");
            }

            var orders = _unitOfWork.OrderHeader.GetAll(
                o => o.ApplicationUserId == userId,
                includeProperties: "ApplicationUser",
                orderBy: o => o.OrderByDescending(x => x.OrderDate)
            );

            return View(orders);
        }

        public IActionResult OrderDetails(int orderId)
        {
            var claimsIdentity = (ClaimsIdentity)User.Identity;
            var userId = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Index", "Home");
            }

            var orderHeader = _unitOfWork.OrderHeader.FirstOrDefault(
                o => o.Id == orderId && o.ApplicationUserId == userId,
                includeProperties: "ApplicationUser"
            );

            if (orderHeader == null)
            {
                return NotFound();
            }

            var orderDetails = _unitOfWork.OrderDetail.GetAll(
                od => od.OrderHeaderId == orderId,
                includeProperties: "Product"
            );

            ViewBag.OrderDetails = orderDetails;
            return View(orderHeader);
        }

        public IActionResult DownloadReceipt(int orderId)
        {
            var claimsIdentity = (ClaimsIdentity)User.Identity;
            var userId = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Index", "Home");
            }

            var orderHeader = _unitOfWork.OrderHeader.FirstOrDefault(
                o => o.Id == orderId && o.ApplicationUserId == userId,
                includeProperties: "ApplicationUser"
            );

            if (orderHeader == null)
            {
                return NotFound();
            }

            var orderDetails = _unitOfWork.OrderDetail.GetAll(
                od => od.OrderHeaderId == orderId,
                includeProperties: "Product"
            );

            // Generate PDF receipt (you'll need to implement PDF generation)
            // For now, return a simple text-based receipt
            var receiptContent = GenerateReceiptContent(orderHeader, orderDetails);
            
            var bytes = System.Text.Encoding.UTF8.GetBytes(receiptContent);
            return File(bytes, "text/plain", $"Receipt_Order_{orderId}.txt");
        }

        private string GenerateReceiptContent(OrderHeader orderHeader, IEnumerable<OrderDetail> orderDetails)
        {
            var receipt = new System.Text.StringBuilder();
            receipt.AppendLine("========================================");
            receipt.AppendLine("           PAYMENT RECEIPT");
            receipt.AppendLine("========================================");
            receipt.AppendLine($"Order ID: {orderHeader.Id}");
            receipt.AppendLine($"Order Date: {orderHeader.OrderDate:dd/MM/yyyy}");
            receipt.AppendLine($"Payment Date: {orderHeader.PaymentDate:dd/MM/yyyy}");
            receipt.AppendLine($"Transaction ID: {orderHeader.TransactionId}");
            receipt.AppendLine();
            receipt.AppendLine("CUSTOMER INFORMATION:");
            receipt.AppendLine($"Name: {orderHeader.ApplicationUser.Name}");
            receipt.AppendLine($"Email: {orderHeader.ApplicationUser.Email}");
            receipt.AppendLine($"Phone: {orderHeader.PhoneNumber}");
            receipt.AppendLine($"Address: {orderHeader.StreetAddress}");
            receipt.AppendLine($"         {orderHeader.City}, {orderHeader.State} {orderHeader.PostalCode}");
            receipt.AppendLine();
            receipt.AppendLine("ORDER DETAILS:");
            receipt.AppendLine("----------------------------------------");
            
            foreach (var item in orderDetails)
            {
                receipt.AppendLine($"{item.Product.Name}");
                receipt.AppendLine($"  Quantity: {item.Count} × ${item.Price:F2} = ${(item.Count * item.Price):F2}");
                receipt.AppendLine();
            }
            
            receipt.AppendLine("----------------------------------------");
            receipt.AppendLine($"TOTAL AMOUNT: ${orderHeader.OrderTotal:F2}");
            receipt.AppendLine($"Payment Status: {orderHeader.PaymentStatus}");
            receipt.AppendLine($"Order Status: {orderHeader.OrderStatus}");
            receipt.AppendLine("========================================");
            receipt.AppendLine("Thank you for your purchase!");
            receipt.AppendLine("========================================");

            return receipt.ToString();
        }
    }
}
