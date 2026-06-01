using KULSHI.Models;
using System.Collections.Generic;

namespace KULSHI.ViewModels
{
    public class ProductEditVM
    {
        public Product Product { get; set; }
        public List<ProductVariant> Variants { get; set; }

    }
}