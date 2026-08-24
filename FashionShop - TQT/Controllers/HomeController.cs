using System.Diagnostics;
using FashionShop___TQT.Data;
using FashionShop___TQT.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FashionShop___TQT.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Load Categories for sidebar/section
            await LoadCategories();

            // Get Featured Products (limit to 6 items)
            var featuredProducts = await _context.Products
                .Include(p => p.Category)
                .OrderBy(p => p.ProductId)
                .Take(6)
                .ToListAsync();

            return View(featuredProducts);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        // DANH SÁCH SẢN PHẨM DÀNH CHO KHÁCH HÀNG (PUBLIC)
        public async Task<IActionResult> Products(string? searchTerm, int? categoryId, string? sortBy)
        {
            // Chuẩn hóa từ khóa tìm kiếm
            searchTerm = searchTerm?.Trim() ?? "";

            // Mặc định sortBy là "default" nếu không chọn
            sortBy = sortBy?.Trim() ?? "default";

            // Lấy danh sách sản phẩm từ database
            var products = await _context.Products
                .Include(p => p.Category)
                .ToListAsync();

            // Lọc sản phẩm theo từ khóa (không phân biệt chữ hoa/thường)
            if (!string.IsNullOrEmpty(searchTerm))
            {
                products = products
                    .Where(p => p.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            // Lọc sản phẩm theo Category (nếu categoryId > 0)
            if (categoryId.HasValue && categoryId > 0)
            {
                products = products
                    .Where(p => p.CategoryId == categoryId)
                    .ToList();
            }

            // Sắp xếp sản phẩm dựa vào sortBy
            products = sortBy switch
            {
                "nameAsc" => products.OrderBy(p => p.Name).ToList(),
                "nameDesc" => products.OrderByDescending(p => p.Name).ToList(),
                "priceAsc" => products.OrderBy(p => p.Price).ToList(),
                "priceDesc" => products.OrderByDescending(p => p.Price).ToList(),
                _ => products  // "default" hoặc giá trị không hợp lệ
            };

            // Load danh sách Category để hiển thị dropdown
            await LoadCategories();

            // Truyền dữ liệu sang View
            ViewBag.SearchTerm = searchTerm;
            ViewBag.CategoryId = categoryId;
            ViewBag.SortBy = sortBy;

            return View(products);
        }

        // GET: PRODUCT DETAILS (PUBLIC - FOR CUSTOMERS)
        public async Task<IActionResult> ProductDetails(int? id)
        {
            if (id == null)
                return NotFound();

            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.ProductId == id);

            if (product == null)
                return NotFound();

            return View(product);
        }

        // GET: PRODUCT DETAILS PARTIAL (FOR MODAL - AJAX)
        [HttpGet]
        public async Task<IActionResult> ProductDetailsPartial(int? id)
        {
            if (id == null)
                return NotFound();

            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.ProductId == id);

            if (product == null)
                return NotFound();

            return PartialView("ProductDetailsPartial", product);
        }

        // LOAD CATEGORY
        private async Task LoadCategories()
        {
            ViewBag.Categories = await _context.Categories
                .OrderBy(c => c.Name)
                .ToListAsync();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
