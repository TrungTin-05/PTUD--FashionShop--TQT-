using FashionShop___TQT.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FashionShop___TQT.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.ProductCount = await _context.Products.CountAsync();
            ViewBag.CategoryCount = await _context.Categories.CountAsync();
            ViewBag.OrderCount = await _context.Orders.CountAsync();
            ViewBag.UserCount = await _context.Users.CountAsync();
            ViewBag.PendingOrderCount = await _context.Orders.CountAsync(o => o.Status == "Pending");

            // Revenue Statistics
            ViewBag.TotalRevenue = await _context.Orders
                .Where(o => o.Status == "Completed")
                .SumAsync(o => o.TotalAmount);

            ViewBag.CompletedOrderCount = await _context.Orders
                .CountAsync(o => o.Status == "Completed");

            ViewBag.TotalProductsSold = await _context.OrderDetails
                .Where(od => od.Order.Status == "Completed")
                .SumAsync(od => od.Quantity);

            // Revenue This Month
            var now = DateTime.Now;
            var firstDayOfMonth = new DateTime(now.Year, now.Month, 1);
            ViewBag.ThisMonthRevenue = await _context.Orders
                .Where(o => o.Status == "Completed" && o.OrderDate >= firstDayOfMonth)
                .SumAsync(o => o.TotalAmount);

            ViewBag.ThisMonthOrders = await _context.Orders
                .Where(o => o.OrderDate >= firstDayOfMonth)
                .CountAsync();

            return View();
        }

        public async Task<IActionResult> Orders()
        {
            var orders = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        public async Task<IActionResult> OrderDetails(int id)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                .FirstOrDefaultAsync(o => o.OrderId == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus(int orderId, string status)
        {
            var allowedStatuses = new[]
            {
                "Pending",
                "Confirmed",
                "Shipping",
                "Completed",
                "Cancelled"
            };

            if (!allowedStatuses.Contains(status))
            {
                return BadRequest("Trạng thái đơn hàng không hợp lệ.");
            }

            var order = await _context.Orders
                .FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order == null)
            {
                return NotFound();
            }

            order.Status = status;

            await _context.SaveChangesAsync();

            return RedirectToAction("OrderDetails", new { id = orderId });
        }
    }
}