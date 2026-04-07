using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using SV22T1020301.Models.Cart;

namespace SV22T1020301.Shop.AppCodes
{
    public static class ShopCartService
    {
        private const string CARTKEY = "SHOPPING_CART";

        public static List<CartItem> GetCart(IServiceProvider serviceProvider)
        {
            var contextAccessor = serviceProvider.GetRequiredService<IHttpContextAccessor>();
            var session = contextAccessor.HttpContext?.Session;

            if (session == null)
                return new List<CartItem>();

            var data = session.GetString(CARTKEY);
            if (string.IsNullOrEmpty(data))
                return new List<CartItem>();

            try
            {
                return JsonSerializer.Deserialize<List<CartItem>>(data) ?? new List<CartItem>();
            }
            catch
            {
                return new List<CartItem>();
            }
        }

        private static void SaveCart(IServiceProvider serviceProvider, List<CartItem> cart)
        {
            var contextAccessor = serviceProvider.GetRequiredService<IHttpContextAccessor>();
            var session = contextAccessor.HttpContext?.Session;

            if (session == null) return;

            var data = JsonSerializer.Serialize(cart);
            session.SetString(CARTKEY, data);
        }

        public static void AddToCart(IServiceProvider serviceProvider, CartItem item)
        {
            var cart = GetCart(serviceProvider);

            var existingItem = cart.FirstOrDefault(x => x.ProductID == item.ProductID);
            if (existingItem == null)
            {
                cart.Add(item);
            }
            else
            {
                existingItem.Quantity += item.Quantity;
            }

            SaveCart(serviceProvider, cart);
        }

        public static void UpdateQuantity(IServiceProvider serviceProvider, int productId, int quantity)
        {
            var cart = GetCart(serviceProvider);
            var item = cart.FirstOrDefault(x => x.ProductID == productId);

            if (item == null) return;

            if (quantity <= 0)
                cart.Remove(item);
            else
                item.Quantity = quantity;

            SaveCart(serviceProvider, cart);
        }

        public static void RemoveFromCart(IServiceProvider serviceProvider, int productId)
        {
            var cart = GetCart(serviceProvider);
            var item = cart.FirstOrDefault(x => x.ProductID == productId);

            if (item != null)
            {
                cart.Remove(item);
                SaveCart(serviceProvider, cart);
            }
        }

        public static void ClearCart(IServiceProvider serviceProvider)
        {
            SaveCart(serviceProvider, new List<CartItem>());
        }

        public static int GetCartCount(IServiceProvider serviceProvider)
        {
            return GetCart(serviceProvider).Sum(x => x.Quantity);
        }
    }
}