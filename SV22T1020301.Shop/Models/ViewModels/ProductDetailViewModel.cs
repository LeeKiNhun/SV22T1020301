using SV22T1020301.Models.Catalog;

namespace SV22T1020301.Shop.Models.ViewModels
{
    public class ProductDetailViewModel
    {
        public Product? Product { get; set; }

        public string CategoryName { get; set; } = "";
        public string SupplierName { get; set; } = "";

        public List<ProductPhoto> Photos { get; set; } = new();
        public List<ProductAttribute> Attributes { get; set; } = new();
    }
}