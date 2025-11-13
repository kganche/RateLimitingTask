namespace Api.Models;

public class TenantRequestCounter
{
    public string TenantId { get; set; } = null!;

    public int RequestCount { get; set; }

    public DateTime WindowStart { get; set; }
}
