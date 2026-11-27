namespace TaskManagement.Models
{
    public class Transaction
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public decimal Amount { get; set; }
        public string Type { get; set; } = "expense";
        public string Category { get; set; } = null!;
        public string Merchant { get; set; } = null!;
        public string? Description { get; set; }
        public DateTime Date { get; set; } = DateTime.UtcNow;

        public User User { get; set; } = null!;
    }
}