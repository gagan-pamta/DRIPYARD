using Dripyard.DataAccess.Repository.IRepository;
using Dripyard.Models;
using Dripyard.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Dripyard.Areas.Customer.Controllers
{
    [Area("Customer")]
    [Authorize]
    public class AddressController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;

        public AddressController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        // ===================== ADDRESS LIST =====================

        public IActionResult Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
                return RedirectToAction("Index", "Home");

            ShoppingCartVM model = new ShoppingCartVM()
            {
                AddressList = _unitOfWork.UserAddress
                    .GetAll(a => a.ApplicationUserId == userId),

                OrderHeader = new OrderHeader()
            };

            return View(model);
        }

        // ===================== SELECT ADDRESS =====================

        [HttpPost]
        public IActionResult SetAddress([FromBody] int addressId)
        {
            HttpContext.Session.SetInt32(
                "SelectedAddressId",
                addressId);

            return RedirectToAction(
                "Summary",
                "Order");
        }

        // ===================== UPSERT GET =====================

        [HttpGet]
        public IActionResult Upsert(int? id)
        {
            var userId =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            UserAddress obj = new UserAddress()
            {
                ApplicationUserId = userId
            };

            if (id != null)
            {
                obj = _unitOfWork.UserAddress.Get(id.Value);
            }

            return View(obj);
        }

        // ===================== UPSERT POST =====================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Upsert(UserAddress obj)
        {
            var userId =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (obj.Id == 0)
            {
                // ADD NEW ADDRESS

                obj.ApplicationUserId = userId;

                _unitOfWork.UserAddress.Add(obj);
            }
            else
            {
                // UPDATE ADDRESS

                var dbObj =
                    _unitOfWork.UserAddress.Get(obj.Id);

                if (dbObj == null)
                    return NotFound();

                dbObj.Name = obj.Name;
                dbObj.PhoneNumber = obj.PhoneNumber;
                dbObj.StreetAddress = obj.StreetAddress;
                dbObj.City = obj.City;
                dbObj.State = obj.State;
                dbObj.PostalCode = obj.PostalCode;

                _unitOfWork.UserAddress.Update(dbObj);
            }

            _unitOfWork.Save();

            return RedirectToAction(nameof(Index));
        }

        // ===================== DELETE ADDRESS =====================

        public IActionResult DeleteAddress(int id)
        {
            var address =
                _unitOfWork.UserAddress.Get(id);

            if (address == null)
                return NotFound();

            _unitOfWork.UserAddress.Remove(address);

            _unitOfWork.Save();

            return RedirectToAction(nameof(Index));
        }
    }
}