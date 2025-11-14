namespace ABCRetailers2.Models
{
    public class AdminDashboard
    {
        public int TotalUsers { get; set; }
        public int TotalOrders { get; set; }
        public int PendingOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public List<UserOrder> RecentOrders { get; set; } = new List<UserOrder>();
    }


    public class AdminOrder : UserOrder
    {
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
    }
}
