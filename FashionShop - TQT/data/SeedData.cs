using FashionShop___TQT.Models;
using Microsoft.AspNetCore.Identity;

namespace FashionShop___TQT.Data
{
    public static class SeedData
    {
        public static async Task InitializeAsync(
            IServiceProvider serviceProvider)
        {
            var roleManager =
                serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            var userManager =
                serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            // Tạo Role Admin
            if (!await roleManager.RoleExistsAsync("Admin"))
            {
                await roleManager.CreateAsync(
                    new IdentityRole("Admin"));
            }

            // Tạo Role User
            if (!await roleManager.RoleExistsAsync("User"))
            {
                await roleManager.CreateAsync(
                    new IdentityRole("User"));
            }

            // Tài khoản Admin
            string adminEmail = "admin@fashionshop.com";
            string adminPassword = "Admin123";

            var adminUser =
                await userManager.FindByEmailAsync(adminEmail);

            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "Administrator",
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(
                    adminUser,
                    adminPassword);

                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(
                        adminUser,
                        "Admin");
                }
            }
            else
            {
                // Nếu Admin đã tồn tại nhưng chưa có Role
                if (!await userManager.IsInRoleAsync(
                    adminUser,
                    "Admin"))
                {
                    await userManager.AddToRoleAsync(
                        adminUser,
                        "Admin");
                }

                // Cập nhật FullName nếu chưa có
                if (string.IsNullOrEmpty(adminUser.FullName))
                {
                    adminUser.FullName = "Administrator";
                    await userManager.UpdateAsync(adminUser);
                }
            }
        }
    }
}