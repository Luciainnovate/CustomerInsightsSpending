using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TaskManagement.Data;
using TaskManagement.Dtos.Transaction;
using TaskManagement.Models;
namespace TaskManagement.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class DashboardController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        public DashboardController(ApplicationDbContext context) => _context = context;

        private int GetUserId() => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        // ===================== SUMMARY =====================
        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary([FromQuery] int year, [FromQuery] int month)
        {
            var userId = GetUserId();
            if (year == 0) year = DateTime.Now.Year;
            if (month == 0) month = DateTime.Now.Month;

            var currentDate = new DateTime(year, month, 1);
            var prevDate = currentDate.AddMonths(-1);

            // Current month
            var current = await _context.Transactions
               .Where(t => t.UserId == userId && t.Date.Year == year && t.Date.Month == month)
               .ToListAsync();

            // Previous month
            var prev = await _context.Transactions
               .Where(t => t.UserId == userId && t.Date.Year == prevDate.Year && t.Date.Month == prevDate.Month)
               .ToListAsync();

            // ALL transactions up to selected month for Available Balance
            var allUpToNow = await _context.Transactions
               .Where(t => t.UserId == userId && t.Date <= new DateTime(year, month, DateTime.DaysInMonth(year, month), 23, 59, 59))
               .ToListAsync();

            var allUpToPrev = await _context.Transactions
               .Where(t => t.UserId == userId && t.Date < currentDate)
               .ToListAsync();

            decimal currIncome = current.Where(t => t.Type == "income").Sum(t => t.Amount);
            decimal currSpend = current.Where(t => t.Type == "expense").Sum(t => Math.Abs(t.Amount));

            decimal prevIncome = prev.Where(t => t.Type == "income").Sum(t => t.Amount);
            decimal prevSpend = prev.Where(t => t.Type == "expense").Sum(t => Math.Abs(t.Amount));

            // CUMULATIVE BALANCE
            decimal totalIncomeUpToNow = allUpToNow.Where(t => t.Type == "income").Sum(t => t.Amount);
            decimal totalSpendUpToNow = allUpToNow.Where(t => t.Type == "expense").Sum(t => Math.Abs(t.Amount));
            decimal availableBalance = totalIncomeUpToNow - totalSpendUpToNow;

            decimal totalIncomeUpToPrev = allUpToPrev.Where(t => t.Type == "income").Sum(t => t.Amount);
            decimal totalSpendUpToPrev = allUpToPrev.Where(t => t.Type == "expense").Sum(t => Math.Abs(t.Amount));
            decimal prevBalance = totalIncomeUpToPrev - totalSpendUpToPrev;

            decimal CalcChange(decimal curr, decimal prevVal) => prevVal == 0 ? (curr > 0 ? 100 : 0) : Math.Round((curr - prevVal) / prevVal * 100, 1);

            return Ok(new
            {
                income = currIncome,
                incomeChange = CalcChange(currIncome, prevIncome),
                spending = currSpend,
                spendingChange = CalcChange(currSpend, prevSpend),
                // THIS IS THE FIX:
                balance = availableBalance,
                balanceChange = CalcChange(availableBalance, prevBalance),
                savings = currIncome - currSpend, // monthly savings
                savingsChange = CalcChange(currIncome - currSpend, prevIncome - prevSpend),
                totalBalance = availableBalance // new field for clarity
            });
        }

        [HttpGet("overview")]
        public async Task<IActionResult> GetOverview([FromQuery] int year, [FromQuery] int month)
        {
            var userId = GetUserId();
            if (year == 0) year = DateTime.Now.Year;
            if (month == 0) month = DateTime.Now.Month;
            var endDate = new DateTime(year, month, 1);
            var data = new List<object>();
            for (int i = 5; i >= 0; i--)
            {
                var d = endDate.AddMonths(-i);
                var tx = await _context.Transactions.Where(t => t.UserId == userId && t.Date.Year == d.Year && t.Date.Month == d.Month).ToListAsync();
                data.Add(new { month = d.ToString("MMM"), income = tx.Where(t => t.Type == "income").Sum(t => t.Amount), spending = tx.Where(t => t.Type == "expense").Sum(t => Math.Abs(t.Amount)) });
            }
            return Ok(data);
        }

        [HttpGet("categories")]
        public async Task<IActionResult> GetCategories([FromQuery] int year, [FromQuery] int month)
        {
            var userId = GetUserId();
            if (year == 0) year = DateTime.Now.Year;
            if (month == 0) month = DateTime.Now.Month;
            var tx = await _context.Transactions.Where(t => t.UserId == userId && t.Type == "expense" && t.Date.Year == year && t.Date.Month == month).ToListAsync();
            var total = tx.Sum(t => Math.Abs(t.Amount));
            var grouped = tx.GroupBy(t => t.Category).Select(g => new { name = g.Key, amount = g.Sum(x => Math.Abs(x.Amount)), percent = total == 0 ? 0 : Math.Round(g.Sum(x => Math.Abs(x.Amount)) / total * 100, 0), icon = g.Key == "Groceries" ? "shopping_cart" : g.Key == "Transport" ? "directions_car" : g.Key == "Entertainment" ? "movie" : "payments" }).OrderByDescending(x => x.amount);
            return Ok(grouped);
        }

        // ===================== TRANSACTIONS CRUD - NEW =====================

        // GET: api/Dashboard/transactions?year=2026&month=1&all=true
        [HttpGet("transactions")]
        public async Task<IActionResult> GetTransactions([FromQuery] int year, [FromQuery] int month, [FromQuery] bool all = false)
        {
            var userId = GetUserId();
            if (year == 0) year = DateTime.Now.Year;
            if (month == 0) month = DateTime.Now.Month;

            var query = _context.Transactions.Where(t => t.UserId == userId && t.Date.Year == year && t.Date.Month == month).OrderByDescending(t => t.Date);

            if (all) return Ok(await query.ToListAsync());
            return Ok(await query.Take(10).ToListAsync());
        }

        // GET: api/Dashboard/transactions/5
        [HttpGet("transactions/{id}")]
        public async Task<IActionResult> GetTransaction(int id)
        {
            var userId = GetUserId();
            var tx = await _context.Transactions.FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
            if (tx == null) return NotFound();
            return Ok(tx);
        }

        // POST: api/Dashboard/transactions/add
        [HttpPost("transactions/add")]
        public async Task<IActionResult> AddTransaction([FromBody] TransactionDto dto)
        {
            var userId = GetUserId();
            var transaction = new Transaction
            {
                UserId = userId,
                Amount = Math.Abs(dto.Amount),
                Type = dto.Type.ToLower(), // income / expense
                Category = dto.Category,
                Merchant = dto.Merchant,
                Description = dto.Description,
                Date = dto.Date == default ? DateTime.UtcNow : dto.Date.ToUniversalTime()
            };

            _context.Transactions.Add(transaction);
            await _context.SaveChangesAsync();
            return Ok(transaction);
        }

        // PUT: api/Dashboard/transactions/update/5
        [HttpPut("transactions/update/{id}")]
        public async Task<IActionResult> UpdateTransaction(int id, [FromBody] TransactionDto dto)
        {
            var userId = GetUserId();
            var transaction = await _context.Transactions.FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
            if (transaction == null) return NotFound("Transaction not found");

            transaction.Amount = Math.Abs(dto.Amount);
            transaction.Type = dto.Type.ToLower();
            transaction.Category = dto.Category;
            transaction.Merchant = dto.Merchant;
            transaction.Description = dto.Description;
            transaction.Date = dto.Date.ToUniversalTime();

            await _context.SaveChangesAsync();
            return Ok(transaction);
        }

        // DELETE: api/Dashboard/transactions/delete/5
        [HttpDelete("transactions/delete/{id}")]
        public async Task<IActionResult> DeleteTransaction(int id)
        {
            var userId = GetUserId();
            var transaction = await _context.Transactions.FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
            if (transaction == null) return NotFound();

            _context.Transactions.Remove(transaction);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Deleted successfully" });
        }

        [HttpGet("insights")]
        public async Task<IActionResult> GetInsights([FromQuery] int year, [FromQuery] int month)
        {
            var userId = GetUserId();
            if (year == 0) year = DateTime.Now.Year;
            if (month == 0) month = DateTime.Now.Month;
            var currentDate = new DateTime(year, month, 1);
            var prevDate = currentDate.AddMonths(-1);
            var currTrans = await _context.Transactions.Where(t => t.UserId == userId && t.Category == "Transport" && t.Date.Year == currentDate.Year && t.Date.Month == currentDate.Month).SumAsync(t => (decimal?)Math.Abs(t.Amount)) ?? 0;
            var prevTrans = await _context.Transactions.Where(t => t.UserId == userId && t.Category == "Transport" && t.Date.Year == prevDate.Year && t.Date.Month == prevDate.Month).SumAsync(t => (decimal?)Math.Abs(t.Amount)) ?? 0;
            var change = prevTrans == 0 ? 0 : Math.Round((currTrans - prevTrans) / prevTrans * 100, 0);
            if (change > 10) return Ok(new { title = "Your transport spending is trending higher", message = $"You've spent {change}% more on transport in {currentDate:MMMM} compared with {prevDate:MMMM}.", type = "warning" });
            return Ok(new { title = "Spending is on track", message = $"Your spending in {currentDate:MMMM} is stable compared to last month.", type = "info" });
        }
    }

}