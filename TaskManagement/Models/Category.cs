namespace TaskManagement.Models
{
    public class Category
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string Icon { get; set; } = "shopping_cart";
        public string Color { get; set; } = "groceries";
        public decimal BudgetLimit { get; set; }
    }
}