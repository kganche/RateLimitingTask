using Api.Models;

namespace Api.Services.Contracts;

public interface ITokenService
{
    string GenerateToken(TokenRequest tokenRequest);
}
