using Inventory.API.Auth;
using Inventory.API.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(ITokenService tokenService) : ApiControllerBase
{
    public record LoginRequest(string Username, string Password);
    public record LoginResponse(string AccessToken, string TokenType, int ExpiresInMinutes);

    [AllowAnonymous]
    [HttpPost("login")]
    public ActionResult<ApiResponse<LoginResponse>> Login(
        [FromBody] LoginRequest request,
        [FromServices] IConfiguration config)
    {
        var token = tokenService.CreateToken(request.Username, request.Password);
        if (token is null)
            return FailResponse("Invalid credentials", StatusCodes.Status401Unauthorized);

        var expire = config.GetValue("Jwt:ExpireMinutes", 120);
        return OkResponse(new LoginResponse(token, "Bearer", expire), "Login successful");
    }
}
