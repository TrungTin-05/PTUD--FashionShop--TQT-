namespace FashionShop___TQT.Models
{
    /// <summary>
    /// Biểu diễn giỏ hàng của khách hàng
    /// Được lưu trong Session
    /// </summary>
    public class Cart
    {
        public List<CartItem> Items { get; set; } = new List<CartItem>();

        // Tính số lượng mục trong giỏ
        public int GetTotalItems()
        {
            return Items.Count;
        }

        // Tính tổng số lượng sản phẩm (có thể >1 cùng loại sản phẩm)
        public int GetTotalQuantity()
        {
            return Items.Sum(item => item.Quantity);
        }

        // Thêm hoặc cập nhật sản phẩm vào giỏ
        public void AddItem(int productId, int quantity)
        {
            var existingItem = Items.FirstOrDefault(i => i.ProductId == productId);
            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
            }
            else
            {
                Items.Add(new CartItem { ProductId = productId, Quantity = quantity });
            }
        }

        // Xóa sản phẩm khỏi giỏ
        public void RemoveItem(int productId)
        {
            Items.RemoveAll(i => i.ProductId == productId);
        }

        // Cập nhật số lượng sản phẩm
        public void UpdateQuantity(int productId, int quantity)
        {
            var item = Items.FirstOrDefault(i => i.ProductId == productId);
            if (item != null)
            {
                if (quantity <= 0)
                {
                    RemoveItem(productId);
                }
                else
                {
                    item.Quantity = quantity;
                }
            }
        }

        // Xóa tất cả
        public void Clear()
        {
            Items.Clear();
        }

        // Kiểm tra giỏ có trống không
        public bool IsEmpty()
        {
            return Items.Count == 0;
        }
    }
}
