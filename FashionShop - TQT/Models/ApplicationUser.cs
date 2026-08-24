using Microsoft.AspNetCore.Identity;

namespace FashionShop___TQT.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
    }
}