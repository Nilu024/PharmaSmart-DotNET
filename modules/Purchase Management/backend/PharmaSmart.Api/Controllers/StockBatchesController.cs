using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaSmart.Api.Data;

namespace PharmaSmart.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StockBatchesController(PurchaseDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await db.StockBatches.Include(x => x.Supplier)
            .OrderBy(x => x.ExpiryDate).ToListAsync());
}
