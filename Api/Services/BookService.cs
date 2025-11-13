using Api.Models;
using Api.Services.Contracts;
using System.Text.Json;

public class BookService(IWebHostEnvironment env) : IBookService
{
    private static readonly Dictionary<string, List<Book>> TenantBooks = [];

    public IReadOnlyCollection<Book> GetBooksForTenant(string tenantId)
    {
        if (TenantBooks.ContainsKey(tenantId))
        {
            return TenantBooks[tenantId];
        }

        var filePath = Path.Combine(env.ContentRootPath, "Data", "books.json");
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("books.json not found");
        }

        var json = File.ReadAllText(filePath);
        var books = JsonSerializer.Deserialize<List<Book>>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? new List<Book>();

        TenantBooks[tenantId] = new List<Book>(books);

        return TenantBooks[tenantId];
    }
}
