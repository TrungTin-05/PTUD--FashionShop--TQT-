using System.ComponentModel.DataAnnotations;

namespace FashionShop___TQT.Models
{
    /// <summary>
    /// ViewModel cho trang Checkout - chứa thông tin khách hàng + đơn hàng
    /// </summary>
    public class CheckoutViewModel
    {
        // ========== THÔNG TIN KHÁCH HÀNG ==========
        [Required(ErrorMessage = "Họ và tên không được để trống")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Họ và tên phải từ 3-100 ký tự")]
        [Display(Name = "Họ và tên")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email không được để trống")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Số điện thoại không được để trống")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        [StringLength(20, MinimumLength = 10, ErrorMessage = "Số điện thoại phải từ 10-20 ký tự")]
        [Display(Name = "Số điện thoại")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Địa chỉ không được để trống")]
        [StringLength(500, MinimumLength = 5, ErrorMessage = "Địa chỉ phải từ 5-500 ký tự")]
        [Display(Name = "Địa chỉ giao hàng")]
        public string Address { get; set; } = string.Empty;

        // ========== THÔNG TIN ĐƠN HÀNG ==========
        /// <summary>
        /// Danh sách sản phẩm trong giỏ (ghi chú: sử dụng dynamic hoặc object để tránh vòng lặp reference)
        /// </summary>
        public List<dynamic> CartItems { get; set; } = new List<dynamic>();

        /// <summary>
        /// Tổng tiền đơn hàng
        /// </summary>
        public decimal TotalPrice { get; set; }

        /// <summary>
        /// Số lượng mục trong giỏ
        /// </summary>
        public int TotalItems { get; set; }
    }
}
