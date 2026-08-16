using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Dripyard.Models;
using Dripyard.Models.ViewModels;
using Dripyard.DataAccess.Repository.IRepository;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Dripyard.Utility;

namespace Dripyard.Areas.Customer.Controllers;
[Area("Customer")]
public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly IUnitOfWork _unitOfWork;

    public HomeController(ILogger<HomeController> logger, IUnitOfWork unitOfWork)
    {
        _logger = logger;
        _unitOfWork = unitOfWork;
    }

    //public IActionResult Index()
    //{
    //    var claimsIdentity = (ClaimsIdentity)User.Identity;
    //    var claims = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier);
    //    if (claims != null)
    //    {
    //        var count = _unitOfWork.ShoppingCart.GetAll(sc => sc.ApplicationUserId == claims.Value).ToList().Count();
    //        HttpContext.Session.SetInt32(SD.Ss_cartSessionCount, count);
    //    }
    //    HomeVM homeVM = new HomeVM()
    //    {
    //        Products = _unitOfWork.Product.GetAll(includeProperties: "Category,Brand").ToList(),
    //        Categories=_unitOfWork.Category.GetAll().ToList(),
    //      Brands=_unitOfWork.Brand.GetAll().ToList()
    //    };
    //    return View(homeVM);
    //}
    public IActionResult Index(string? searchTerm)
    {
        var claimsIdentity = (ClaimsIdentity)User.Identity;
        var claims = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier);
        if (claims != null)
        {
            var count = _unitOfWork.ShoppingCart
                .GetAll(sc => sc.ApplicationUserId == claims.Value)
                .Count();
            HttpContext.Session.SetInt32(SD.Ss_cartSessionCount, count);
        }

        var productsQuery = _unitOfWork.Product.GetAll(includeProperties: "Category,Brand");

        
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            productsQuery = productsQuery.Where(p =>
                p.Name.ToLower().Contains(searchTerm.ToLower()) ||
                p.Category.Name.ToLower().Contains(searchTerm.ToLower()) ||
                p.Brand.Name.ToLower().Contains(searchTerm.ToLower()));
        }

        HomeVM homeVM = new HomeVM()
        {
            Products = productsQuery.ToList(),
            Categories = _unitOfWork.Category.GetAll().ToList(),
            Brands = _unitOfWork.Brand.GetAll().ToList()
        };

        return View(homeVM);
    }
    public IActionResult Details(int id)
    {
        var claimsIdentity = (ClaimsIdentity)User.Identity;
        var claims = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier);
        if(claims!=null)
        {
            var count=_unitOfWork.ShoppingCart.GetAll(sc=>sc.ApplicationUserId==claims.Value).ToList().Count();
            HttpContext.Session.SetInt32(SD.Ss_cartSessionCount, count);
        }
        var productInDb = _unitOfWork.Product.FirstOrDefault(p => p.Id == id, includeProperties: "Category,Brand");
        if (productInDb == null) return NotFound();
        var ShoppingCart = new ShoppingCart()
        {
            Product = productInDb,
            ProductId = productInDb.Id
        };
        return View(ShoppingCart);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public IActionResult Details(ShoppingCart shoppingCart)
    {
        shoppingCart.Id = 0;
        if (ModelState.IsValid)
        {
            var clamisIdentity = (ClaimsIdentity)(User.Identity);
            var claims = clamisIdentity.FindFirst(
                ClaimTypes.NameIdentifier);
            if (claims == null) return NotFound();
            shoppingCart.ApplicationUserId = claims.Value;
            var ShoppingCartInDb = _unitOfWork.ShoppingCart.FirstOrDefault(
                sc => sc.ApplicationUserId == claims.Value && sc.ProductId == shoppingCart.ProductId);
            if (ShoppingCartInDb == null)
                _unitOfWork.ShoppingCart.Add(shoppingCart);
            else
                ShoppingCartInDb.Count += shoppingCart.Count;
            _unitOfWork.Save();
            return RedirectToAction(nameof(Index));
        }
        else
        {
            var productInDb=_unitOfWork.Product.FirstOrDefault(
                p=>p.Id==shoppingCart.ProductId,includeProperties:"Category,Brand");
            if (productInDb == null) return NotFound();
            var shoppingCartEdit = new ShoppingCart()
            {
                Product=productInDb,
                ProductId = productInDb.Id
            };
            return View(shoppingCartEdit);
        }
    }

    public IActionResult ByBrand(int id)
    {
        var productByBrand=_unitOfWork.Product.GetAll(pbb => pbb.BrandId==id,includeProperties:"Category,Brand");
        return View(productByBrand);
    }
    public IActionResult ByCategory(int id)
    {
        var productByCategory= _unitOfWork.Product.GetAll(pbc => pbc.CategoryId == id, includeProperties: "Category,Brand");
        return View(productByCategory);
    }
    [HttpGet]
    public IActionResult LoadMoreProducts(int skip)
    {
        int take = 12;

        var products = _unitOfWork.Product.GetAll()
            .Skip(skip)
            .Take(take)
            .ToList();

        return PartialView("_ProductPartial", products);
    }







   

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
