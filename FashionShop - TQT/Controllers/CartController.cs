using FashionShop___TQT.Data;
using FashionShop___TQT.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace FashionShop___TQT.Controllers
{
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _context;
        private const string CART_SESSION_KEY = "Cart";

        public CartController(ApplicationDbContext context)
        {
            _context = context;
        }

        private Cart GetCartFromSession()
        {
            var cartJson = HttpContext.Session.GetString(CART_SESSION_KEY);

            if (string.IsNullOrEmpty(cartJson))
            {
                return new Cart();
            }

            try
            {
                return JsonSerializer.Deserialize<Cart>(cartJson) ?? new Cart();
            }
            catch
            {
                return new Cart();
            }
        }

        private void SaveCartToSession(Cart cart)
        {
            var cartJson = JsonSerializer.Serialize(cart);
            HttpContext.Session.SetString(CART_SESSION_KEY, cartJson);
        }

        public async Task<IActionResult> Index()
        {
            var cart = GetCartFromSession();

            var productIds = cart.Items.Select(i => i.ProductId).ToList();

            var products = await _context.Products
                .Include(p => p.Category)
                .Where(p => productIds.Contains(p.ProductId))
                .ToListAsync();

            var cartItemsDetails = new List<CartItemDetail>();

            foreach (var item in cart.Items)
            {
                var product = products.FirstOrDefault(p => p.ProductId == item.ProductId);

                if (product != null)
                {
                    cartItemsDetails.Add(new CartItemDetail
                    {
                        ProductId = product.ProductId,
                        Name = product.Name,
                        Price = product.Price,
                        Quantity = item.Quantity,
                        ImageUrl = product.ImageUrl,
                        CategoryName = product.Category?.Name,
                        AvailableQuantity = product.Quantity,
                        ThanhTien = product.Price * item.Quantity
                    });
                }
            }

            ViewBag.CartItems = cartItemsDetails;
            ViewBag.TotalPrice = cartItemsDetails.Sum(x => x.ThanhTien);

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(int productId, int quantity = 1)
        {
            try
            {
                if (User.Identity == null || !User.Identity.IsAuthenticated)
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "Vui lòng đăng nhập để thêm sản phẩm vào giỏ"
                    });
                }

                var product = await _context.Products
                    .FirstOrDefaultAsync(p => p.ProductId == productId);

                if (product == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Sản phẩm không tồn tại"
                    });
                }

                if (quantity <= 0)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Số lượng phải >= 1"
                    });
                }

                var cart = GetCartFromSession();

                var cartItem = cart.Items
                    .FirstOrDefault(i => i.ProductId == productId);

                int existingQuantity = cartItem?.Quantity ?? 0;

                if (existingQuantity + quantity > product.Quantity)
                {
                    return Json(new
                    {
                        success = false,
                        message = $"Không đủ hàng. Tồn kho: {product.Quantity}, hiện có: {existingQuantity}"
                    });
                }

                cart.AddItem(productId, quantity);
                SaveCartToSession(cart);

                return Json(new
                {
                    success = true,
                    message = "Thêm vào giỏ hàng thành công",
                    cartCount = cart.GetTotalQuantity()
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Lỗi: " + ex.Message
                });
            }
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCart(int productId, int quantity)
        {
            try
            {
                if (User.Identity == null || !User.Identity.IsAuthenticated)
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "Vui lòng đăng nhập"
                    });
                }

                var product = await _context.Products
                    .FirstOrDefaultAsync(p => p.ProductId == productId);

                if (product == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Sản phẩm không tồn tại"
                    });
                }

                if (quantity < 0)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Số lượng không hợp lệ"
                    });
                }

                if (quantity > 0 && quantity > product.Quantity)
                {
                    return Json(new
                    {
                        success = false,
                        message = $"Không đủ hàng. Tồn kho: {product.Quantity}"
                    });
                }

                var cart = GetCartFromSession();

                cart.UpdateQuantity(productId, quantity);
                SaveCartToSession(cart);

                var thanhTien = product.Price * quantity;

                return Json(new
                {
                    success = true,
                    message = "Cập nhật thành công",
                    thanhTien = thanhTien,
                    cartCount = cart.GetTotalQuantity(),
                    totalPrice = await CalculateTotalPrice(cart)
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Lỗi: " + ex.Message
                });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveFromCart(int productId)
        {
            try
            {
                if (User.Identity == null || !User.Identity.IsAuthenticated)
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "Vui lòng đăng nhập"
                    });
                }

                var cart = GetCartFromSession();

                cart.RemoveItem(productId);
                SaveCartToSession(cart);

                return Json(new
                {
                    success = true,
                    message = "Xóa thành công",
                    cartCount = cart.GetTotalQuantity(),
                    totalPrice = await CalculateTotalPrice(cart)
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Lỗi: " + ex.Message
                });
            }
        }

        [HttpGet]
        public IActionResult GetCartCount()
        {
            var cart = GetCartFromSession();

            return Json(new
            {
                cartCount = cart.GetTotalQuantity()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ClearCart()
        {
            try
            {
                if (User.Identity == null || !User.Identity.IsAuthenticated)
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "Vui lòng đăng nhập"
                    });
                }

                var cart = GetCartFromSession();

                cart.Clear();
                SaveCartToSession(cart);

                return Json(new
                {
                    success = true,
                    message = "Giỏ hàng đã được xóa",
                    cartCount = 0
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Lỗi: " + ex.Message
                });
            }
        }

        private async Task<decimal> CalculateTotalPrice(Cart cart)
        {
            var productIds = cart.Items
                .Select(i => i.ProductId)
                .ToList();

            var products = await _context.Products
                .Where(p => productIds.Contains(p.ProductId))
                .ToListAsync();

            decimal total = 0;

            foreach (var item in cart.Items)
            {
                var product = products
                    .FirstOrDefault(p => p.ProductId == item.ProductId);

                if (product != null)
                {
                    total += product.Price * item.Quantity;
                }
            }

            return total;
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Checkout()
        {
            var cart = GetCartFromSession();

            if (cart.Items.Count == 0)
            {
                return RedirectToAction(
                    "Index",
                    new
                    {
                        errorMessage = "Giỏ hàng trống. Vui lòng thêm sản phẩm."
                    });
            }

            try
            {
                var productIds = cart.Items
                    .Select(i => i.ProductId)
                    .ToList();

                var products = await _context.Products
                    .Include(p => p.Category)
                    .Where(p => productIds.Contains(p.ProductId))
                    .ToListAsync();

                var cartItemsDetails = new List<CartItemDetail>();

                foreach (var item in cart.Items)
                {
                    var product = products
                        .FirstOrDefault(p => p.ProductId == item.ProductId);

                    if (product != null)
                    {
                        cartItemsDetails.Add(new CartItemDetail
                        {
                            ProductId = product.ProductId,
                            Name = product.Name,
                            Price = product.Price,
                            Quantity = item.Quantity,
                            ImageUrl = product.ImageUrl,
                            CategoryName = product.Category?.Name,
                            AvailableQuantity = product.Quantity,
                            ThanhTien = product.Price * item.Quantity
                        });
                    }
                }

                var userId = User.FindFirst(
                    System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

                var currentUser = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == userId);

                var checkoutViewModel = new CheckoutViewModel
                {
                    FullName = currentUser?.FullName ?? string.Empty,
                    Email = currentUser?.Email ?? string.Empty,
                    PhoneNumber = currentUser?.PhoneNumber ?? string.Empty,
                    Address = string.Empty,
                    CartItems = cartItemsDetails.Cast<dynamic>().ToList(),
                    TotalPrice = cartItemsDetails.Sum(x => x.ThanhTien),
                    TotalItems = cartItemsDetails.Count
                };

                return View(checkoutViewModel);
            }
            catch (Exception ex)
            {
                return RedirectToAction(
                    "Index",
                    new
                    {
                        errorMessage = $"Lỗi: {ex.Message}"
                    });
            }
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var invalidCart = GetCartFromSession();

                if (invalidCart.Items.Count > 0)
                {
                    var invalidProductIds = invalidCart.Items
                        .Select(i => i.ProductId)
                        .ToList();

                    var invalidProducts = await _context.Products
                        .Include(p => p.Category)
                        .Where(p => invalidProductIds.Contains(p.ProductId))
                        .ToListAsync();

                    var cartItemsDetails = new List<CartItemDetail>();

                    foreach (var item in invalidCart.Items)
                    {
                        var product = invalidProducts
                            .FirstOrDefault(p => p.ProductId == item.ProductId);

                        if (product != null)
                        {
                            cartItemsDetails.Add(new CartItemDetail
                            {
                                ProductId = product.ProductId,
                                Name = product.Name,
                                Price = product.Price,
                                Quantity = item.Quantity,
                                ImageUrl = product.ImageUrl,
                                CategoryName = product.Category?.Name,
                                AvailableQuantity = product.Quantity,
                                ThanhTien = product.Price * item.Quantity
                            });
                        }
                    }

                    model.CartItems = cartItemsDetails.Cast<dynamic>().ToList();
                    model.TotalPrice = cartItemsDetails.Sum(x => x.ThanhTien);
                    model.TotalItems = cartItemsDetails.Count;
                }

                return View(model);
            }

            var cart = GetCartFromSession();

            if (cart == null || cart.Items == null || cart.Items.Count == 0)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Giỏ hàng đang trống. Vui lòng thêm sản phẩm trước khi đặt hàng.");

                return View(model);
            }

            var userId = User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Không tìm thấy thông tin người dùng.");

                return View(model);
            }

            var productIds = cart.Items
                .Select(i => i.ProductId)
                .Distinct()
                .ToList();

            var products = await _context.Products
                .Where(p => productIds.Contains(p.ProductId))
                .ToListAsync();

            foreach (var cartItem in cart.Items)
            {
                var product = products
                    .FirstOrDefault(p => p.ProductId == cartItem.ProductId);

                if (product == null)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        $"Sản phẩm có ID {cartItem.ProductId} không còn tồn tại.");

                    return View(model);
                }

                if (cartItem.Quantity <= 0)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        $"Số lượng sản phẩm '{product.Name}' không hợp lệ.");

                    return View(model);
                }

                if (cartItem.Quantity > product.Quantity)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        $"Sản phẩm '{product.Name}' không đủ tồn kho. " +
                        $"Tồn kho hiện tại: {product.Quantity}, " +
                        $"số lượng yêu cầu: {cartItem.Quantity}.");

                    return View(model);
                }
            }

            decimal totalAmount = 0;

            foreach (var cartItem in cart.Items)
            {
                var product = products
                    .First(p => p.ProductId == cartItem.ProductId);

                totalAmount += product.Price * cartItem.Quantity;
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var order = new Order
                {
                    UserId = userId,
                    OrderDate = DateTime.Now,
                    TotalAmount = totalAmount,
                    Status = "Pending"
                };

                _context.Orders.Add(order);

                foreach (var cartItem in cart.Items)
                {
                    var product = products
                        .First(p => p.ProductId == cartItem.ProductId);

                    var orderDetail = new OrderDetail
                    {
                        Order = order,
                        ProductId = product.ProductId,
                        Quantity = cartItem.Quantity,
                        Price = product.Price
                    };

                    _context.OrderDetails.Add(orderDetail);

                    product.Quantity -= cartItem.Quantity;
                }

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                HttpContext.Session.Remove(CART_SESSION_KEY);

                return RedirectToAction(
                    "CheckoutSuccess",
                    new
                    {
                        orderId = order.OrderId
                    });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError(
                    string.Empty,
                    "Đặt hàng thất bại. Dữ liệu chưa được lưu. " +
                    $"Chi tiết lỗi: {ex.Message}");

                return View(model);
            }
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> CheckoutSuccess(int orderId)
        {
            var order = await _context.Orders
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order == null)
            {
                return RedirectToAction("Index", "Home");
            }

            var userId = User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (order.UserId != userId)
            {
                return Forbid();
            }

            return View(order);
        }
    }

    public class CartItemDetail
    {
        public int ProductId { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public string? ImageUrl { get; set; }
        public string? CategoryName { get; set; }
        public int AvailableQuantity { get; set; }
        public decimal ThanhTien { get; set; }
    }
}