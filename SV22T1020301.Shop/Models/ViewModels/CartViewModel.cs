using SV22T1020301.Models.Cart;

namespace SV22T1020301.Shop.Models.ViewModels
{
    public class CartViewModel
    {
        public List<CartItem> Items { get; set; } = new List<CartItem>();

        public int TotalQuantity => Items.Sum(x => x.Quantity);

        public decimal TotalAmount => Items.Sum(x => x.TotalPrice);
    }
}