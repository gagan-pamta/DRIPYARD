using Dripyard.DataAccess.Repository.IRepository;
using Dripyard.Models;
using Dripyard.Models.ViewModels;
using Dripyard.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Dripyard.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.Role_Admin + "," + SD.Role_Employee)]
    public class ProductController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWebHostEnvironment _webHostEnvironment;

        // Category names that require a clothing size dropdown
        private static readonly HashSet<string> ClothesCategories = new(StringComparer.OrdinalIgnoreCase)
        {
            "Clothes", "Clothing", "Tops", "Shirts", "Pants", "Jackets", "Outerwear"
        };

        // Category names that require a shoe size dropdown
        private static readonly HashSet<string> ShoesCategories = new(StringComparer.OrdinalIgnoreCase)
        {
            "Shoes", "Footwear", "Sneakers", "Boots", "Sandals"
        };

        public ProductController(IUnitOfWork unitOfWork, IWebHostEnvironment webHostEnvironment)
        {
            _unitOfWork = unitOfWork;
            _webHostEnvironment = webHostEnvironment;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Upsert(int? id)
        {
            ProductVM productVM = BuildProductVM();

            if (id == null) return View(productVM);

            productVM.Product = _unitOfWork.Product.Get(id.GetValueOrDefault());
            if (productVM.Product == null) return NotFound();
            return View(productVM);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Upsert(ProductVM productVM)
        {
            if (ModelState.IsValid)
            {
                var webRootPath = _webHostEnvironment.WebRootPath;
                var files = HttpContext.Request.Form.Files;
                if (files.Count() > 0)
                {
                    var fileName = Guid.NewGuid().ToString();
                    var extension = Path.GetExtension(files[0].FileName);
                    var uploads = Path.Combine(webRootPath, @"images\products");
                    if (productVM.Product.Id != 0)
                    {
                        var imageExists = _unitOfWork.Product.Get(productVM.Product.Id).ImageUrl;
                        productVM.Product.ImageUrl = imageExists;
                    }
                    if (productVM.Product.ImageUrl != null)
                    {
                        var imagePath = Path.Combine(webRootPath, productVM.Product.ImageUrl.Trim('\\'));
                        if (System.IO.File.Exists(imagePath))
                        {
                            System.IO.File.Delete(imagePath);
                        }
                    }
                    using (var fileStream = new FileStream(Path.Combine(uploads, fileName + extension), FileMode.Create))
                    {
                        files[0].CopyTo(fileStream);
                    }
                    productVM.Product.ImageUrl = @"\images\products\" + fileName + extension;
                }
                else
                {
                    if (productVM.Product.Id != 0)
                    {
                        var imageExists = _unitOfWork.Product.Get(productVM.Product.Id).ImageUrl;
                        productVM.Product.ImageUrl = imageExists;
                    }
                }

                // Clear size when the selected category does not use sizes
                var category = _unitOfWork.Category.Get(productVM.Product.CategoryId);
                if (category != null)
                {
                    bool needsSize = ClothesCategories.Contains(category.Name) || ShoesCategories.Contains(category.Name);
                    if (!needsSize)
                        productVM.Product.Size = null;
                }

                if (productVM.Product.Id == 0)
                    _unitOfWork.Product.Add(productVM.Product);
                else
                    _unitOfWork.Product.Update(productVM.Product);

                _unitOfWork.Save();
                return RedirectToAction(nameof(Index));
            }
            else
            {
                // Rebuild dropdowns on validation failure
                var rebuilt = BuildProductVM();
                productVM.CategoryList = rebuilt.CategoryList;
                productVM.BrandList = rebuilt.BrandList;
                productVM.CategorySizeTypeMap = rebuilt.CategorySizeTypeMap;

                if (productVM.Product.Id != 0)
                    productVM.Product = _unitOfWork.Product.Get(productVM.Product.Id);

                return View(productVM);
            }
        }

        #region APIs
        [HttpGet]
        public IActionResult GetAll()
        {
            return Json(new { data = _unitOfWork.Product.GetAll() });
        }

        [HttpDelete]
        public IActionResult Delete(int id)
        {
            var webRootPath = _webHostEnvironment.WebRootPath;
            var productInDb = _unitOfWork.Product.Get(id);
            if (productInDb == null)
            {
                return Json(new { success = false, message = "Something Went Wrong!" });
            }
            _unitOfWork.Product.Remove(productInDb);
            _unitOfWork.Save();
            var imagePath = Path.Combine(webRootPath, productInDb.ImageUrl.Trim('\\'));
            if (System.IO.File.Exists(imagePath))
            {
                System.IO.File.Delete(imagePath);
            }
            return Json(new { success = true, message = "Product Successfully Deleted!!" });
        }
        #endregion

        #region Helpers
        /// <summary>
        /// Builds a fresh ProductVM with all dropdowns and the category→size-type map
        /// populated from the database.
        /// </summary>
        private ProductVM BuildProductVM()
        {
            var allCategories = _unitOfWork.Category.GetAll().ToList();

            // Build a map: CategoryId → "clothes" | "shoes" | null
            // Only categories whose names match the known sets get an entry.
            var sizeTypeMap = new Dictionary<int, string>();
            foreach (var cat in allCategories)
            {
                if (ClothesCategories.Contains(cat.Name))
                    sizeTypeMap[cat.Id] = "clothes";
                else if (ShoesCategories.Contains(cat.Name))
                    sizeTypeMap[cat.Id] = "shoes";
            }

            return new ProductVM
            {
                Product = new Product(),
                CategoryList = allCategories.Select(cl => new SelectListItem
                {
                    Text = cl.Name,
                    Value = cl.Id.ToString()
                }),
                BrandList = _unitOfWork.Brand.GetAll().Select(bl => new SelectListItem
                {
                    Text = bl.Name,
                    Value = bl.Id.ToString()
                }),
                CategorySizeTypeMap = sizeTypeMap
            };
        }
        #endregion
    }
}
