using SV22T1020301.Models.Catalog;
using SV22T1020301.Models.Common;
using SV22T1020301.Models.Partner;

namespace SV22T1020301.Shop.Models.ViewModels
{
    public class ProductSearchViewModel
    {
        public ProductSearchInput SearchInput { get; set; } = new ProductSearchInput();

        public List<Category> Categories { get; set; } = new List<Category>();

        public List<Supplier> Suppliers { get; set; } = new List<Supplier>();

        public PagedResult<Product> SearchResult { get; set; } = new PagedResult<Product>()
        {
            Page = 1,
            PageSize = 12,
            RowCount = 0,
            DataItems = new List<Product>()
        };
    }
}