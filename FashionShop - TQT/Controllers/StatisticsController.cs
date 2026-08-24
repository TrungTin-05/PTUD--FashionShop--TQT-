using FashionShop___TQT.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace FashionShop___TQT.Controllers
{
    [Authorize(Roles = "Admin")]
    public class StatisticsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StatisticsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Statistics/Index
        public async Task<IActionResult> Index()
        {
            var statistics = await GetStatisticsAsync();
            ViewBag.DateRange = "30 ngày qua";
            return View(statistics);
        }

        // GET: Statistics/GetByDateRange
        public async Task<IActionResult> GetByDateRange(string range = "30days")
        {
            var (startDate, endDate) = GetDateRange(range);
            var statistics = await GetStatisticsAsync(startDate, endDate);
            statistics.DateRange = GetDateRangeLabel(range);
            return View("Index", statistics);
        }

        // POST: Statistics/GetByCustomDateRange
        [HttpPost]
        public async Task<IActionResult> GetByCustomDateRange(DateTime startDate, DateTime endDate)
        {
            // Ensure endDate includes the entire day
            endDate = endDate.Date.AddDays(1).AddSeconds(-1);

            var statistics = await GetStatisticsAsync(startDate, endDate);
            statistics.DateRange = $"Từ {startDate:dd/MM/yyyy} đến {endDate:dd/MM/yyyy}";
            return View("Index", statistics);
        }

        // GET: Statistics/GetChartData (for AJAX requests)
        [HttpGet]
        public async Task<IActionResult> GetChartData(string range = "30days")
        {
            var (startDate, endDate) = GetDateRange(range);

            // Daily Revenue Data
            var dailyRevenue = await _context.Orders
                .Where(o => o.Status == "Completed" && o.OrderDate >= startDate && o.OrderDate <= endDate)
                .GroupBy(o => o.OrderDate.Date)
                .OrderBy(g => g.Key)
                .Select(g => new
                {
                    date = g.Key.ToString("dd/MM/yyyy"),
                    revenue = g.Sum(o => o.TotalAmount)
                })
                .ToListAsync();

            return Json(new { success = true, data = dailyRevenue });
        }

        // GET: Statistics/GetOrderStatusData
        [HttpGet]
        public async Task<IActionResult> GetOrderStatusData(string range = "30days")
        {
            var (startDate, endDate) = GetDateRange(range);

            var statusData = await _context.Orders
                .Where(o => o.OrderDate >= startDate && o.OrderDate <= endDate)
                .GroupBy(o => o.Status)
                .Select(g => new
                {
                    status = g.Key,
                    count = g.Count()
                })
                .ToListAsync();

            return Json(new { success = true, data = statusData });
        }

        // Private helper methods
        private async Task<StatisticsViewModel> GetStatisticsAsync(DateTime? startDate = null, DateTime? endDate = null)
        {
            if (startDate == null) startDate = DateTime.Now.AddDays(-30);
            if (endDate == null) endDate = DateTime.Now;

            // Ensure endDate includes the entire day
            endDate = endDate.Value.Date.AddDays(1).AddSeconds(-1);

            var statistics = new StatisticsViewModel();

            // Total Revenue (only Completed orders)
            statistics.TotalRevenue = await _context.Orders
                .Where(o => o.Status == "Completed" && o.OrderDate >= startDate && o.OrderDate <= endDate)
                .SumAsync(o => o.TotalAmount);

            // Total Orders
            statistics.TotalOrders = await _context.Orders
                .Where(o => o.OrderDate >= startDate && o.OrderDate <= endDate)
                .CountAsync();

            // Completed Orders
            statistics.CompletedOrders = await _context.Orders
                .Where(o => o.Status == "Completed" && o.OrderDate >= startDate && o.OrderDate <= endDate)
                .CountAsync();

            // Cancelled Orders
            statistics.CancelledOrders = await _context.Orders
                .Where(o => o.Status == "Cancelled" && o.OrderDate >= startDate && o.OrderDate <= endDate)
                .CountAsync();

            // Total Products Sold (only from Completed orders)
            statistics.TotalProductsSold = await _context.OrderDetails
                .Where(od => od.Order.Status == "Completed" && od.Order.OrderDate >= startDate && od.Order.OrderDate <= endDate)
                .SumAsync(od => od.Quantity);

            // Average Revenue per Order
            statistics.AverageRevenuePerOrder = statistics.CompletedOrders > 0
                ? statistics.TotalRevenue / statistics.CompletedOrders
                : 0;

            // Top Products
            statistics.TopProducts = await _context.OrderDetails
                .Where(od => od.Order.Status == "Completed" && od.Order.OrderDate >= startDate && od.Order.OrderDate <= endDate)
                .GroupBy(od => od.Product)
                .Select(g => new TopProductViewModel
                {
                    ProductId = g.Key.ProductId,
                    ProductName = g.Key.Name,
                    TotalQuantity = g.Sum(od => od.Quantity),
                    TotalRevenue = g.Sum(od => od.Quantity * od.Price)
                })
                .OrderByDescending(p => p.TotalQuantity)
                .Take(5)
                .ToListAsync();

            // Daily Revenue (with all dates in range)
            var dailyRevenueData = await _context.Orders
                .Where(o => o.Status == "Completed" && o.OrderDate >= startDate && o.OrderDate <= endDate)
                .GroupBy(o => o.OrderDate.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    Revenue = g.Sum(o => o.TotalAmount),
                    OrderCount = g.Count()
                })
                .ToListAsync();

            // Create a complete list of dates from startDate to endDate
            var allDates = new List<DailyRevenueViewModel>();
            for (var date = startDate.Value.Date; date <= endDate.Value.Date; date = date.AddDays(1))
            {
                var dailyData = dailyRevenueData.FirstOrDefault(d => d.Date == date);
                allDates.Add(new DailyRevenueViewModel
                {
                    Date = date,
                    Revenue = dailyData?.Revenue ?? 0,
                    OrderCount = dailyData?.OrderCount ?? 0
                });
            }

            statistics.DailyRevenue = allDates;

            // Order Status Distribution
            statistics.OrderStatusDistribution = await _context.Orders
                .Where(o => o.OrderDate >= startDate && o.OrderDate <= endDate)
                .GroupBy(o => o.Status)
                .Select(g => new OrderStatusViewModel
                {
                    Status = g.Key,
                    Count = g.Count()
                })
                .ToListAsync();

            statistics.StartDate = startDate.Value;
            statistics.EndDate = endDate.Value;

            return statistics;
        }

        private (DateTime, DateTime) GetDateRange(string range)
        {
            var endDate = DateTime.Now;
            var startDate = range switch
            {
                "today" => DateTime.Now.Date,
                "7days" => DateTime.Now.AddDays(-7),
                "30days" => DateTime.Now.AddDays(-30),
                "3months" => DateTime.Now.AddMonths(-3),
                "6months" => DateTime.Now.AddMonths(-6),
                "thisMonth" => new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1),
                "thisYear" => new DateTime(DateTime.Now.Year, 1, 1),
                _ => DateTime.Now.AddDays(-30)
            };

            return (startDate, endDate);
        }

        private string GetDateRangeLabel(string range)
        {
            return range switch
            {
                "today" => "Hôm nay",
                "7days" => "7 ngày qua",
                "30days" => "30 ngày qua",
                "3months" => "3 tháng qua",
                "6months" => "6 tháng qua",
                "thisMonth" => "Tháng này",
                "thisYear" => "Năm nay",
                _ => "30 ngày qua"
            };
        }
    }

    // ViewModels for Statistics
    public class StatisticsViewModel
    {
        public decimal TotalRevenue { get; set; }
        public int TotalOrders { get; set; }
        public int CompletedOrders { get; set; }
        public int CancelledOrders { get; set; }
        public int TotalProductsSold { get; set; }
        public decimal AverageRevenuePerOrder { get; set; }
        public List<TopProductViewModel> TopProducts { get; set; } = new();
        public List<DailyRevenueViewModel> DailyRevenue { get; set; } = new();
        public List<OrderStatusViewModel> OrderStatusDistribution { get; set; } = new();
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string DateRange { get; set; } = "";
    }

    public class TopProductViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public int TotalQuantity { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    public class DailyRevenueViewModel
    {
        public DateTime Date { get; set; }
        public decimal Revenue { get; set; }
        public int OrderCount { get; set; }
    }

    public class OrderStatusViewModel
    {
        public string Status { get; set; } = "";
        public int Count { get; set; }
    }
}
