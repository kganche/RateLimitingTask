using Api.Models.Enums;

namespace Api.Models;

public class TokenRequest
{
    public required string TenantId { get; set; }

    public PlanType Plan { get; set; }
}
