using Dripyard.DataAccess.Repository.IRepository;
using Dripyard.Models;
using Dripyard.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;

namespace Dripyard.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles =SD.Role_Admin+","+SD.Role_Employee)]
    public class BrandController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWebHostEnvironment _webHostEnvironment;
        public BrandController(IUnitOfWork unitOfWork, IWebHostEnvironment webHostEnvironment)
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
            Brand brand = new Brand();
            if (id == null) return View(brand);
            brand = _unitOfWork.Brand.Get(id.GetValueOrDefault());
            if (brand == null) return NotFound();
            return View(brand);
        }
        [HttpPost]
        public IActionResult Upsert(Brand brand)
        {
            if (brand == null) return BadRequest();
            if (!ModelState.IsValid) return View(brand);
            var webRootPath = _webHostEnvironment.WebRootPath;
            var files = HttpContext.Request.Form.Files;
            if (files.Count() > 0)
            {
                var fileName = Guid.NewGuid().ToString();
                var extension = Path.GetExtension(files[0].FileName);
                var uploads = Path.Combine(webRootPath, @"images\brands");
                if (brand.Id != 0)
                {
                    var imageExists = _unitOfWork.Brand.Get(brand.Id).ImageUrl;
                    brand.ImageUrl = imageExists;
                }
                if (brand.ImageUrl != null)
                {
                    var imagePath = Path.Combine(webRootPath, brand.ImageUrl.Trim('\\'));
                    if (System.IO.File.Exists(imagePath))
                    {
                        System.IO.File.Delete(imagePath);
                    }
                }
                using (var fileStream = new FileStream(Path.Combine(uploads, fileName + extension), FileMode.Create))
                {
                    files[0].CopyTo(fileStream);
                }
                brand.ImageUrl = @"\images\brands\" + fileName + extension;
            }
            else
            {
                if (brand.Id != 0)
                {
                    var imageExists = _unitOfWork.Brand.Get(brand.Id).ImageUrl;
                    brand.ImageUrl = imageExists;
                }
            }
            if (brand.Id == 0)
                _unitOfWork.Brand.Add(brand);
            else
                _unitOfWork.Brand.Update(brand);
            _unitOfWork.Save();
            return RedirectToAction(nameof(Index));
        }
        #region APIs
        [HttpGet]
        public IActionResult GetAll()
        {
            return Json(new { data = _unitOfWork.Brand.GetAll() });
        }
        [HttpDelete]
        public IActionResult Delete(int id)
        {
            var webRootPath = _webHostEnvironment.WebRootPath;
            var brandInDb = _unitOfWork.Brand.Get(id);
            if (brandInDb == null)
                return Json(new { success = false, message = "Something Went Wrong While Deleting The Data!!" });
            _unitOfWork.Brand.Remove(brandInDb);
            _unitOfWork.Save();
            var imagePath = Path.Combine(webRootPath, brandInDb.ImageUrl.Trim('\\'));
            if (System.IO.File.Exists(imagePath))
            {
                System.IO.File.Delete(imagePath);
            }
            return Json(new { success = true, message = "Brand Successfully Deleted!!" });
        }

        #endregion
    }
}
