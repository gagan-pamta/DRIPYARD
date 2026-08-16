using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Dripyard.Models.ViewModels
{
    public class ProductVM
    {
        public Product Product { get; set; }
        public IEnumerable<SelectListItem> CategoryList { get; set; }
        public IEnumerable<SelectListItem> BrandList { get; set; }

        /// <summary>
        /// Maps category names (lowercase) to their size type:
        /// "clothes" or "shoes". Categories not in this dict have no size field.
        /// Serialised to JSON and passed to the view for jQuery-driven dynamic dropdowns.
        /// </summary>
        public Dictionary<int, string> CategorySizeTypeMap { get; set; }
    }
}
