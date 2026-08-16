using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Dripyard.Models
{
    public class Product
    {
        public int Id { get; set; }
        [Required]
        public string Name { get; set; }
        [Required]
        public string Description { get; set; }
        [Required]
        public double MRP { get; set; }
        [Required]
        public double Price { get; set; }
        [Required]
        public double Price50 { get; set; }
        [Required]
        public double Price100 { get; set; }
        [Display(Name = "Image Url")]
        public string ImageUrl { get; set; }
        [Required]
        [Display(Name = "Category")]
        public int CategoryId { get; set; }
        public Category Category { get; set; }
        [Required]
        [Display(Name = "Brand")]
        public int BrandId { get; set; }
        public Brand Brand { get; set; }

        /// <summary>
        /// Stores clothing size (XS, S, M, L, XL, XXL) or shoe size (5-12).
        /// Null when the selected category does not require a size.
        /// </summary>
        [Display(Name = "Size")]
        public string Size { get; set; }
    }
}
