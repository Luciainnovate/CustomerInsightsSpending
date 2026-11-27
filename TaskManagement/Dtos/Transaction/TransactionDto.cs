namespace TaskManagement.Dtos.Transaction
{
    public class TransactionDto
    {
        public decimal Amount { get; set; }
        public string Type { get; set; } = "expense";
        public string Category { get; set; } = "";
        public string Merchant { get; set; } = "";
        public string? Description { get; set; }
        public DateTime Date { get; set; }
    }
}
