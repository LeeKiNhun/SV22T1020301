using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SV22T1020301.BusinessLayers;
using SV22T1020301.Models.Catalog;
using SV22T1020301.Models.Common;
using SV22T1020301.Models.Partner;

namespace SV22T1020301.Admin.Controllers
{
    public class ProductController : Controller
    {
        private const string PRODUCT_SEARCH = "ProductSearchInput";

        #region Load dropdown
        private async Task<SelectList> GetCategoriesAsync()
        {
            var input = new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 1000,
                SearchValue = ""
            };

            var data = await CatalogDataService.ListCategoriesAsync(input);
            var list = data.DataItems.ToList();
            list.Insert(0, new Category { CategoryID = 0, CategoryName = "-- Chọn loại hàng --" });

            return new SelectList(list, "CategoryID", "CategoryName");
        }

        private async Task<SelectList> GetSuppliersAsync()
        {
            var input = new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 1000,
                SearchValue = ""
            };

            var data = await PartnerDataService.ListSuppliersAsync(input);
            var list = data.DataItems.ToList();
            list.Insert(0, new Supplier { SupplierID = 0, SupplierName = "-- Chọn nhà cung cấp --" });

            return new SelectList(list, "SupplierID", "SupplierName");
        }
        #endregion

        public async Task<IActionResult> Index(ProductSearchInput? input)
        {
            ViewBag.Title = "Mặt hàng";

            input ??= ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);
            input ??= new ProductSearchInput()
            {
                Page = 1,
                PageSize = 20,
                SearchValue = "",
                CategoryID = 0,
                SupplierID = 0,
                MinPrice = 0,
                MaxPrice = 0,
                SortBy = ""
            };

            var searchAll = new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 100,
                SearchValue = ""
            };

            ViewBag.Categories = new SelectList(
                (await CatalogDataService.ListCategoriesAsync(searchAll)).DataItems,
                "CategoryID",
                "CategoryName",
                input.CategoryID
            );

            ViewBag.Suppliers = new SelectList(
                (await PartnerDataService.ListSuppliersAsync(searchAll)).DataItems,
                "SupplierID",
                "SupplierName",
                input.SupplierID
            );

            return View(input);
        }

        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            if (input.Page <= 0) input.Page = 1;
            if (input.PageSize <= 0) input.PageSize = 20;

            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);

            var result = await CatalogDataService.ListProductsAsync(input);
            return PartialView(result);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Bổ sung mặt hàng";
            ViewBag.Categories = await GetCategoriesAsync();
            ViewBag.Suppliers = await GetSuppliersAsync();

            return View("Edit", new Product()
            {
                ProductID = 0,
                IsSelling = true
            });
        }

        public async Task<IActionResult> Edit(int id = 0)
        {
            ViewBag.Categories = await GetCategoriesAsync();
            ViewBag.Suppliers = await GetSuppliersAsync();
            ViewBag.ProductID = id;

            if (id == 0)
            {
                ViewBag.Photos = new List<ProductPhoto>();
                ViewBag.Attributes = new List<ProductAttribute>();

                return View(new Product()
                {
                    IsSelling = true
                });
            }

            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.Photos = await CatalogDataService.ListPhotosAsync(id);
            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveData(Product data, IFormFile? uploadPhoto)
        {
            ViewBag.Categories = await GetCategoriesAsync();
            ViewBag.Suppliers = await GetSuppliersAsync();
            ViewBag.Photos = data.ProductID > 0
                ? await CatalogDataService.ListPhotosAsync(data.ProductID)
                : new List<ProductPhoto>();
            ViewBag.Attributes = data.ProductID > 0
                ? await CatalogDataService.ListAttributesAsync(data.ProductID)
                : new List<ProductAttribute>();

            if (string.IsNullOrWhiteSpace(data.ProductName))
                ModelState.AddModelError(nameof(data.ProductName), "Nhập tên mặt hàng");

            if (!data.CategoryID.HasValue || data.CategoryID == 0)
                ModelState.AddModelError(nameof(data.CategoryID), "Chọn loại hàng");

            if (!data.SupplierID.HasValue || data.SupplierID == 0)
                ModelState.AddModelError(nameof(data.SupplierID), "Chọn nhà cung cấp");

            if (string.IsNullOrWhiteSpace(data.Unit))
                ModelState.AddModelError(nameof(data.Unit), "Nhập đơn vị tính");

            if (data.Price <= 0)
                ModelState.AddModelError(nameof(data.Price), "Giá phải lớn hơn 0");

            if (!ModelState.IsValid)
                return View("Edit", data);

            if (uploadPhoto != null && uploadPhoto.Length > 0)
            {
                string folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/products");
                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                string fileName = Guid.NewGuid().ToString() + Path.GetExtension(uploadPhoto.FileName);
                string filePath = Path.Combine(folder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await uploadPhoto.CopyToAsync(stream);
                }

                data.Photo = fileName;
            }

            if (data.ProductID == 0)
                await CatalogDataService.AddProductAsync(data);
            else
                await CatalogDataService.UpdateProductAsync(data);

            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Delete(int id)
        {
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.CanDelete = !await CatalogDataService.IsUsedProductAsync(id);
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(Product data)
        {
            if (await CatalogDataService.IsUsedProductAsync(data.ProductID))
            {
                ViewBag.CanDelete = false;
                ModelState.AddModelError("", "Mặt hàng đang phát sinh dữ liệu liên quan, không thể xóa");
                var model = await CatalogDataService.GetProductAsync(data.ProductID);
                return View(model ?? data);
            }

            await CatalogDataService.DeleteProductAsync(data.ProductID);
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> ListAttributes(int id)
        {
            ViewBag.ProductID = id;
            ViewBag.Product = await CatalogDataService.GetProductAsync(id);
            var model = await CatalogDataService.ListAttributesAsync(id);
            return View(model);
        }

        public IActionResult CreateAttribute(int id)
        {
            var model = new ProductAttribute()
            {
                ProductID = id,
                DisplayOrder = 1
            };
            return View("EditAttribute", model);
        }

        public async Task<IActionResult> EditAttribute(long id)
        {
            var model = await CatalogDataService.GetAttributeAsync(id);
            if (model == null) return NotFound();
            return View("EditAttribute", model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveAttribute(ProductAttribute model)
        {
            if (model.AttributeID == 0)
                await CatalogDataService.AddAttributeAsync(model);
            else
                await CatalogDataService.UpdateAttributeAsync(model);

            return RedirectToAction("Edit", new { id = model.ProductID });
        }

        public async Task<IActionResult> DeleteAttribute(long id)
        {
            var model = await CatalogDataService.GetAttributeAsync(id);
            if (model == null) return NotFound();
            return View("DeleteAttribute", model);  
        }
        [HttpPost]
        public async Task<IActionResult> DeleteAttributeConfirm(long attributeID, int productID)
        {
            bool result = await CatalogDataService.DeleteAttributeAsync(attributeID);

            if (!result)
                return Content($"Không xóa được thuộc tính. attributeID={attributeID}, productID={productID}");

            return RedirectToAction("Edit", new { id = productID });
        }

        public IActionResult CreatePhoto(int id)
        {
            var model = new ProductPhoto()
            {
                ProductID = id,
                DisplayOrder = 1,
                IsHidden = false
            };
            return View("EditPhoto", model);
        }

        public async Task<IActionResult> EditPhoto(long id)
        {
            var model = await CatalogDataService.GetPhotoAsync(id);
            if (model == null) return NotFound();
            return View("EditPhoto", model);
        }

        [HttpPost]
        public async Task<IActionResult> SavePhoto(ProductPhoto model, IFormFile? uploadPhoto)
        {
            if (uploadPhoto != null && uploadPhoto.Length > 0)
            {
                string folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/products");
                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                string fileName = Guid.NewGuid().ToString() + Path.GetExtension(uploadPhoto.FileName);
                string path = Path.Combine(folder, fileName);

                using (var stream = new FileStream(path, FileMode.Create))
                {
                    await uploadPhoto.CopyToAsync(stream);
                }

                model.Photo = fileName;
            }

            if (model.PhotoID == 0)
                await CatalogDataService.AddPhotoAsync(model);
            else
                await CatalogDataService.UpdatePhotoAsync(model);

            return RedirectToAction("Edit", new { id = model.ProductID });
        }

        public async Task<IActionResult> DeletePhoto(long id)
        {
            var model = await CatalogDataService.GetPhotoAsync(id);
            if (model == null) return NotFound();
            return View("DeletePhoto", model);
        }

        [HttpPost]
        public async Task<IActionResult> DeletePhotoConfirm(long photoID, int productID)
        {
            bool result = await CatalogDataService.DeletePhotoAsync(photoID);

            if (!result)
            {
                return Content($"Không xóa được ảnh. photoID={photoID}, productID={productID}");
            }

            return RedirectToAction("Edit", new { id = productID });
        }
    }
}