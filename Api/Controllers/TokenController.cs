using Api.Models;
using Api.Services.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/[controller]")]
public class TokenController(ITokenService tokenService) : ControllerBase
{
    [HttpPost]
    public IActionResult GenerateToken([FromBody] TokenRequest tokenRequest)
    {
        var token = tokenService.GenerateToken(tokenRequest);

        return Ok(new
        {
            tokenRequest.TenantId,
            tokenRequest.Plan,
            token
        });
    }
}