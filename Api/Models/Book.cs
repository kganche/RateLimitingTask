namespace Api.Models;

public class Book
{
    public string Title { get; set; } = null!;

    public string Author { get; set; } = null!;

    public decimal Price { get; set; }
}