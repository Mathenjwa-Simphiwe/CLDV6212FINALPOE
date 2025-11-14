namespace ABCRetailers2.Models
{
    public class CartItem
    {
        public Guid CartId { get; set; } = Guid.NewGuid();
        public Guid UserId { get; set; }
        public string ProductId { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public DateTime AddedDate { get; set; } = DateTime.UtcNow;
    }


    // This bridges your existing Order system with the new authentication
    public class UserOrder
    {
        public Guid UserOrderId { get; set; } = Guid.NewGuid();
        public Guid UserId { get; set; }
        public string OrderId { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; } = DateTime.UtcNow;
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = "Pending";
        public string ShippingAddress { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
    }

    public class CartItemRequest
    {
        public string ProductId { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
    }
}
