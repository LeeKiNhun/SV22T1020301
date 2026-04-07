using Microsoft.AspNetCore.Mvc;
using SV22T1020301.BusinessLayers;
using SV22T1020301.Models.Catalog;
using SV22T1020301.Models.Common;
using SV22T1020301.Shop.Models.ViewModels;

namespace SV22T1020301.Shop.Controllers
{
    public class ProductController : Controller
    {
        public async Task<IActionResult> Index(ProductSearchInput? input)
        {
            input ??= new ProductSearchInput()
            {
                Page = 1,
                PageSize = 12,
                SearchValue = "",
                CategoryID = 0,
                SupplierID = 0,
                MinPrice = 0,
                MaxPrice = 0,
                SortBy = ""
            };
            input.SortBy ??= "";
            if (input.Page <= 0) input.Page = 1;
            if (input.PageSize <= 0) input.PageSize = 12;

            var searchAll = new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 100,
                SearchValue = ""
            };

            var model = new ProductSearchViewModel()
            {
                SearchInput = input,
                Categories = (await CatalogDataService.ListCategoriesAsync(searchAll)).DataItems,
                Suppliers = (await PartnerDataService.ListSuppliersAsync(searchAll)).DataItems,
                SearchResult = await CatalogDataService.ListProductsAsync(input)
            };


            return View(model);
        }
        public async Task<IActionResult> Details(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            var data = await CatalogDataService.GetProductDetailAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            var model = new ProductDetailViewModel()
            {
                Product = data,
                CategoryName = data.CategoryName,
                SupplierName = data.SupplierName,
                Photos = await CatalogDataService.ListPhotosAsync(id),
                Attributes = await CatalogDataService.ListAttributesAsync(id)
            };

            return View(model);
        }
    }
}