using FashionShop___TQT.Data;
using FashionShop___TQT.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FashionShop___TQT.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public UsersController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // GET: Users
        public async Task<IActionResult> Index(string searchTerm = "", string roleFilter = "", string statusFilter = "")
        {
            var users = _context.Users.AsQueryable();

            // Search by FullName, UserName, or Email
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                users = users.Where(u =>
                    u.FullName.Contains(searchTerm) ||
                    u.UserName.Contains(searchTerm) ||
                    u.Email.Contains(searchTerm));
            }

            // Status filter (Active/Locked)
            if (!string.IsNullOrWhiteSpace(statusFilter))
            {
                if (statusFilter == "Locked")
                {
                    users = users.Where(u => u.LockoutEnd != null && u.LockoutEnd > DateTimeOffset.UtcNow);
                }
                else if (statusFilter == "Active")
                {
                    users = users.Where(u => u.LockoutEnd == null || u.LockoutEnd <= DateTimeOffset.UtcNow);
                }
            }

            var userList = await users.OrderByDescending(u => u.Id).ToListAsync();

            // Add role information
            var userWithRoles = new List<UserWithRoleViewModel>();
            foreach (var user in userList)
            {
                var roles = await _userManager.GetRolesAsync(user);
                var isLocked = user.LockoutEnd != null && user.LockoutEnd > DateTimeOffset.UtcNow;

                userWithRoles.Add(new UserWithRoleViewModel
                {
                    UserId = user.Id,
                    FullName = user.FullName ?? user.UserName ?? "N/A",
                    UserName = user.UserName,
                    Email = user.Email,
                    Role = roles.FirstOrDefault() ?? "User",
                    IsLocked = isLocked,
                    CreatedDate = user.Id // Since we don't have explicit created date, use Id
                });
            }

            // Role filter (if needed)
            if (!string.IsNullOrWhiteSpace(roleFilter) && roleFilter != "All")
            {
                userWithRoles = userWithRoles.Where(u => u.Role == roleFilter).ToList();
            }

            ViewBag.SearchTerm = searchTerm;
            ViewBag.RoleFilter = roleFilter;
            ViewBag.StatusFilter = statusFilter;
            ViewBag.TotalUsers = userList.Count;
            ViewBag.ActiveUsers = userWithRoles.Count(u => !u.IsLocked);
            ViewBag.LockedUsers = userWithRoles.Count(u => u.IsLocked);

            return View(userWithRoles);
        }

        // POST: Users/ChangeRole
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeRole(string userId, string newRole)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                TempData["Error"] = "Không tìm thấy người dùng.";
                return RedirectToAction(nameof(Index));
            }

            // Prevent self-modification
            if (user.Id == _userManager.GetUserId(User))
            {
                TempData["Error"] = "Bạn không thể thay đổi quyền của chính tài khoản đang đăng nhập.";
                return RedirectToAction(nameof(Index));
            }

            // Validate new role
            if (newRole != "Admin" && newRole != "User")
            {
                TempData["Error"] = "Quyền hạn không hợp lệ.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                // Get current roles
                var currentRoles = await _userManager.GetRolesAsync(user);

                // Remove from all roles
                if (currentRoles.Count > 0)
                {
                    var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
                    if (!removeResult.Succeeded)
                    {
                        TempData["Error"] = "Lỗi khi xóa quyền cũ.";
                        return RedirectToAction(nameof(Index));
                    }
                }

                // Add to new role
                var addResult = await _userManager.AddToRoleAsync(user, newRole);
                if (!addResult.Succeeded)
                {
                    TempData["Error"] = "Lỗi khi thêm quyền mới.";
                    return RedirectToAction(nameof(Index));
                }

                TempData["Success"] = $"Cập nhật quyền người dùng thành công. Quyền mới: {newRole}";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Lỗi: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Users/LockAccount
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LockAccount(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return Json(new { success = false, message = "Không tìm thấy người dùng." });
            }

            // Prevent self-lock
            if (user.Id == _userManager.GetUserId(User))
            {
                return Json(new { success = false, message = "Bạn không thể khóa tài khoản của chính mình." });
            }

            try
            {
                user.LockoutEnd = DateTimeOffset.UtcNow.AddYears(100);
                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    return Json(new { success = true, message = "Khóa tài khoản thành công." });
                }
                else
                {
                    return Json(new { success = false, message = "Lỗi khi khóa tài khoản." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }

        // POST: Users/UnlockAccount
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnlockAccount(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return Json(new { success = false, message = "Không tìm thấy người dùng." });
            }

            try
            {
                user.LockoutEnd = null;
                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    return Json(new { success = true, message = "Mở khóa tài khoản thành công." });
                }
                else
                {
                    return Json(new { success = false, message = "Lỗi khi mở khóa tài khoản." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }
    }

    // ViewModel for Users with Role
    public class UserWithRoleViewModel
    {
        public string UserId { get; set; } = "";
        public string FullName { get; set; } = "";
        public string? UserName { get; set; }
        public string? Email { get; set; }
        public string Role { get; set; } = "User";
        public bool IsLocked { get; set; }
        public string CreatedDate { get; set; } = "";
    }
}
