namespace ChessServer.Controllers
{
    using ChessServer.Models;
    using ChessServer.Models.DB;
    using ChessServer.Services;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.EntityFrameworkCore;

    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly TokenService _tokenService;

        public AuthController(TokenService tokenService)
        {
            _tokenService = tokenService;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            using var db = new AppDBContext();

            UserDB user = await db.Users
                .FirstOrDefaultAsync(u => u.UserId == request.UserId);

            if (user == null)
            {
                return Ok(new LoginResponse
                {
                    Result = LoginResult.UserNotFound
                });
            }

            if (user.Password != request.Password)
            {
                return Ok(new LoginResponse
                {
                    Result = LoginResult.InvalidPassword
                });
            }

            string token = _tokenService.IssueToken(user.UserId);
            DateTime? expiry = _tokenService.GetExpiryFromToken(token);

            return Ok(new LoginResponse
            {
                Result = LoginResult.Success,
                TokenInfo = new TokenInfo
                {
                    Token = token,
                    ExpireTime = expiry
                },
                ClientInfo = new UserClientInfo
                {
                    UserId = user.UserId,
                    UserName = user.Name
                }
            });
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            if (string.IsNullOrEmpty(request.UserId) ||
                string.IsNullOrEmpty(request.Password) ||
                string.IsNullOrEmpty(request.Name))
            {
                return Ok(new RegisterResponse
                {
                    Success = false,
                    Result = AccountCreateResult.AllDataFieldsShouldBeFilled,
                    Message = "All fields are required"
                });
            }

            using var db = new AppDBContext();

            UserDB existing = await db.Users
                .FirstOrDefaultAsync(u => u.UserId == request.UserId);

            if (existing != null)
            {
                return Ok(new RegisterResponse
                {
                    Success = false,
                    Result = AccountCreateResult.AlreadyExists,
                    Message = "User already exists"
                });
            }

            db.Users.Add(new UserDB
            {
                UserId = request.UserId,
                Name = request.Name,
                Password = request.Password
            });

            await db.SaveChangesAsync();

            return Ok(new RegisterResponse
            {
                Success = true,
                Message = "Account created"
            });
        }
    }
}