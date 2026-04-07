using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020301.Models.Catalog;
using SV22T1020301.Models.Common;
using SV22T1020301.DataLayers.Interfaces;

namespace SV22T1020301.DataLayers.SQLServer
{
    /// <summary>
    /// Thực hiện các thao tác dữ liệu liên quan đến bảng Products
    /// </summary>
    public class ProductRepository : IProductRepository
    {
        private readonly string _connectionString;

        public ProductRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<PagedResult<Product>> ListAsync(ProductSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            string searchValue = $"%{input.SearchValue?.Trim() ?? ""}%";
            string orderBy = input.SortBy switch
            {
                "price_asc" => "p.Price ASC",
                "price_desc" => "p.Price DESC",
                "name_asc" => "p.ProductName ASC",
                "name_desc" => "p.ProductName DESC",
                _ => "p.ProductID DESC"
            };

            string whereClause = @"WHERE p.ProductName LIKE @searchValue
                           AND (@categoryID = 0 OR p.CategoryID = @categoryID)
                           AND (@supplierID = 0 OR p.SupplierID = @supplierID)
                           AND (@minPrice = 0 OR p.Price >= @minPrice)
                           AND (@maxPrice = 0 OR p.Price <= @maxPrice)
                           AND p.IsSelling = 1";

            string countSql = $@"SELECT COUNT(*)
                         FROM Products p
                         {whereClause}";

            int rowCount = await connection.ExecuteScalarAsync<int>(countSql, new
            {
                searchValue,
                categoryID = input.CategoryID,
                supplierID = input.SupplierID,
                minPrice = input.MinPrice,
                maxPrice = input.MaxPrice
            });

            string sql = $@"
        SELECT p.*,
               ISNULL(c.CategoryName, '') AS CategoryName,
               ISNULL(s.SupplierName, '') AS SupplierName
        FROM Products p
        LEFT JOIN Categories c ON p.CategoryID = c.CategoryID
        LEFT JOIN Suppliers s ON p.SupplierID = s.SupplierID
        {whereClause}
        ORDER BY {orderBy}
        OFFSET @offset ROWS
        FETCH NEXT @pageSize ROWS ONLY";

            var data = await connection.QueryAsync<Product>(sql, new
            {
                searchValue,
                categoryID = input.CategoryID,
                supplierID = input.SupplierID,
                minPrice = input.MinPrice,
                maxPrice = input.MaxPrice,
                offset = input.Offset,
                pageSize = input.PageSize
            });

            return new PagedResult<Product>()
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = data.ToList()
            };
        }

        public async Task<List<Product>> ListFeaturedProductsAsync(int top = 8)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"
        SELECT TOP (@top) *
        FROM Products
        ORDER BY ProductID DESC";

            var data = await connection.QueryAsync<Product>(sql, new { top });
            return data.ToList();
        }
        public async Task<Product?> GetAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT *
                           FROM Products
                           WHERE ProductID = @productID";

            return await connection.QueryFirstOrDefaultAsync<Product>(sql, new { productID });
        }

        public async Task<ProductDetailData?> GetDetailAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"
        SELECT p.*,
               ISNULL(c.CategoryName, '') AS CategoryName,
               ISNULL(s.SupplierName, '') AS SupplierName
        FROM Products p
        LEFT JOIN Categories c ON p.CategoryID = c.CategoryID
        LEFT JOIN Suppliers s ON p.SupplierID = s.SupplierID
        WHERE p.ProductID = @productID";

            return await connection.QueryFirstOrDefaultAsync<ProductDetailData>(
                sql,
                new { productID }
            );
        }

        public async Task<int> AddAsync(Product data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO Products
                          (ProductName, ProductDescription, SupplierID, CategoryID, Unit, Price, Photo, IsSelling)
                           VALUES
                          (@ProductName,@ProductDescription,@SupplierID,@CategoryID,@Unit,@Price,@Photo,@IsSelling);
                           SELECT CAST(SCOPE_IDENTITY() AS INT)";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> UpdateAsync(Product data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Products
                           SET ProductName=@ProductName,
                               ProductDescription=@ProductDescription,
                               SupplierID=@SupplierID,
                               CategoryID=@CategoryID,
                               Unit=@Unit,
                               Price=@Price,
                               Photo=@Photo,
                               IsSelling=@IsSelling
                           WHERE ProductID=@ProductID";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        public async Task<bool> DeleteAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM Products
                           WHERE ProductID=@productID";

            int rows = await connection.ExecuteAsync(sql, new { productID });
            return rows > 0;
        }

        public async Task<bool> IsUsedAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT COUNT(*)
                           FROM OrderDetails
                           WHERE ProductID=@productID";

            int count = await connection.ExecuteScalarAsync<int>(sql, new { productID });
            return count > 0;
        }

        // ================= ATTRIBUTE =================

        public async Task<List<ProductAttribute>> ListAttributesAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT *
                           FROM ProductAttributes
                           WHERE ProductID=@productID
                           ORDER BY DisplayOrder";

            var data = await connection.QueryAsync<ProductAttribute>(sql, new { productID });
            return data.ToList();
        }

        public async Task<ProductAttribute?> GetAttributeAsync(long attributeID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT *
                           FROM ProductAttributes
                           WHERE AttributeID=@attributeID";

            return await connection.QueryFirstOrDefaultAsync<ProductAttribute>(sql, new { attributeID });
        }

        public async Task<long> AddAttributeAsync(ProductAttribute data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO ProductAttributes
                           (ProductID, AttributeName, AttributeValue, DisplayOrder)
                           VALUES
                           (@ProductID,@AttributeName,@AttributeValue,@DisplayOrder);
                           SELECT CAST(SCOPE_IDENTITY() AS BIGINT)";

            return await connection.ExecuteScalarAsync<long>(sql, data);
        }

        public async Task<bool> UpdateAttributeAsync(ProductAttribute data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE ProductAttributes
                           SET AttributeName=@AttributeName,
                               AttributeValue=@AttributeValue,
                               DisplayOrder=@DisplayOrder
                           WHERE AttributeID=@AttributeID";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        public async Task<bool> DeleteAttributeAsync(long attributeID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM ProductAttributes
                           WHERE AttributeID=@attributeID";

            int rows = await connection.ExecuteAsync(sql, new { attributeID });
            return rows > 0;
        }


        // ================= PHOTO =================

        public async Task<List<ProductPhoto>> ListPhotosAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT *
                           FROM ProductPhotos
                           WHERE ProductID=@productID
                           ORDER BY DisplayOrder";

            var data = await connection.QueryAsync<ProductPhoto>(sql, new { productID });
            return data.ToList();
        }

        public async Task<ProductPhoto?> GetPhotoAsync(long photoID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT *
                           FROM ProductPhotos
                           WHERE PhotoID=@photoID";

            return await connection.QueryFirstOrDefaultAsync<ProductPhoto>(sql, new { photoID });
        }

        public async Task<long> AddPhotoAsync(ProductPhoto data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO ProductPhotos
                           (ProductID, Photo, Description, DisplayOrder, IsHidden)
                           VALUES
                           (@ProductID,@Photo,@Description,@DisplayOrder,@IsHidden);
                           SELECT CAST(SCOPE_IDENTITY() AS BIGINT)";

            return await connection.ExecuteScalarAsync<long>(sql, data);
        }

        public async Task<bool> UpdatePhotoAsync(ProductPhoto data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE ProductPhotos
                           SET Photo=@Photo,
                               Description=@Description,
                               DisplayOrder=@DisplayOrder,
                               IsHidden=@IsHidden
                           WHERE PhotoID=@PhotoID";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        public async Task<bool> DeletePhotoAsync(long photoID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM ProductPhotos
                           WHERE PhotoID=@photoID";

            int rows = await connection.ExecuteAsync(sql, new { photoID });
            return rows > 0;
        }
    }
}