using Api.Models;

namespace Api.Services.Contracts;

public interface IBookService
{
    IReadOnlyCollection<Book> GetBooksForTenant(string tenantId);
}
