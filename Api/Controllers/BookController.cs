using Api.Services.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BookController(IBookService bookService) : ControllerBase
{
    [HttpGet]
    public IActionResult GetBooks()
    {
        var tenantId = User.FindFirst("tenant_id")?.Value;
        var plan = User.FindFirst("plan")?.Value;

        var books = bookService.GetBooksForTenant(tenantId);

        return Ok(new
        {
            tenantId,
            plan,
            timestamp = DateTime.UtcNow,
            books
        });
    }
}
