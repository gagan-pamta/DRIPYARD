using Dripyard.DataAccess.Repository.IRepository;
using Dripyard.Models;
using Dripyard.Models.ViewModels;
using Dripyard.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Stripe;
using System.Security.Claims;
using System.Text.Json;

namespace Dripyard.Areas.Customer.Controllers
{
    [Area("Customer")]
    [Authorize]
    public class CartController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmailSender _emailSender;
        private readonly NotificationService _notificationService;

        public CartController(
            IUnitOfWork unitOfWork,
            IEmailSender emailSender,
            NotificationService notificationService)
        {
            _unitOfWork = unitOfWork;
            _emailSender = emailSender;
            _notificationService = notificationService;
        }

        [BindProperty]
        public ShoppingCartVM ShoppingCartVM { get; set; }

        // ========================= INDEX =========================

        public IActionResult Index()
        {
            var claimsIdentity = (ClaimsIdentity)User.Identity;
            var claims = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier);

            if (claims == null)
            {
                ShoppingCartVM = new ShoppingCartVM()
                {
                    ListCart = new List<ShoppingCart>()
                };

                return View(ShoppingCartVM);
            }

            var count = _unitOfWork.ShoppingCart
                .GetAll(sc => sc.ApplicationUserId == claims.Value)
                .ToList()
                .Count();

            HttpContext.Session.SetInt32(
                SD.Ss_cartSessionCount,
                count);

            ShoppingCartVM = new ShoppingCartVM()
            {
                ListCart = _unitOfWork.ShoppingCart.GetAll(
                    sc => sc.ApplicationUserId == claims.Value,
                    includeProperties: "Product"),

                OrderHeader = new OrderHeader()
            };

            ShoppingCartVM.OrderHeader.OrderTotal = 0;

            ShoppingCartVM.OrderHeader.ApplicationUser =
                _unitOfWork.ApplicationUser.FirstOrDefault(
                    au => au.Id == claims.Value);

            foreach (var list in ShoppingCartVM.ListCart)
            {
                list.Price = SD.GetPriceBasedOnQuantity(
                    list.Count,
                    list.Product.Price,
                    list.Product.Price50,
                    list.Product.Price100);

                ShoppingCartVM.OrderHeader.OrderTotal +=
                    (list.Price * list.Count);

                if (list.Product.Description.Length > 100)
                {
                    list.Product.Description =
                        list.Product.Description.Substring(0, 99) + "...";
                }
            }

            return View(ShoppingCartVM);
        }

        // ========================= PLUS =========================

        public IActionResult Plus(int id)
        {
            var cart = _unitOfWork.ShoppingCart.Get(id);

            cart.Count += 1;

            _unitOfWork.Save();

            return RedirectToAction(nameof(Index));
        }

        // ========================= MINUS =========================

        public IActionResult Minus(int id)
        {
            var cart = _unitOfWork.ShoppingCart.Get(id);

            if (cart.Count == 1)
                cart.Count = 1;
            else
                cart.Count -= 1;

            _unitOfWork.Save();

            return RedirectToAction(nameof(Index));
        }

        // ========================= DELETE =========================

        [HttpDelete]
        public IActionResult Delete(int id)
        {
            var cart = _unitOfWork.ShoppingCart.Get(id);

            if (cart == null)
            {
                return Json(new
                {
                    success = false,
                    message = "Unable to delete item."
                });
            }

            _unitOfWork.ShoppingCart.Remove(cart);

            _unitOfWork.Save();

            var claimsIdentity = (ClaimsIdentity)User.Identity;
            var claims = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier);

            if (claims != null)
            {
                var count = _unitOfWork.ShoppingCart
                    .GetAll(sc => sc.ApplicationUserId == claims.Value)
                    .ToList()
                    .Count();

                HttpContext.Session.SetInt32(
                    SD.Ss_cartSessionCount,
                    count);
            }

            return Json(new
            {
                success = true,
                message = "Item deleted successfully."
            });
        }

        // ========================= SAVE SELECTED PRODUCTS =========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SummarySelectedProducts(
            List<int> selectedProducts)
        {
            if (selectedProducts == null || !selectedProducts.Any())
            {
                TempData["error"] =
                    "Please select at least one product!";

                return RedirectToAction(nameof(Index));
            }

            HttpContext.Session.SetString(
                "SelectedProducts",
                JsonSerializer.Serialize(selectedProducts));

            return RedirectToAction("Summary","Order");
        }

        
    }
}