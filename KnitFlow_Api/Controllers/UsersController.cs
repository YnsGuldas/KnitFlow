using KnitFlow_Api.Dtos.UserDto;
using KnitFlow_Api.Services.UserServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KnitFlow_Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _usersService;

        public UsersController(IUserService usersService)
        {
            _usersService = usersService;
        }


        [HttpGet]
        public async Task<IActionResult> GetAllUsers([FromQuery] string? search, [FromQuery] string? role, [FromQuery] bool? isActive)
        {
            var users = await _usersService.GetAllUserAsync(search, role, isActive);
            return Ok(users);
        }


        [HttpGet("{id}")]
        public async Task<IActionResult> GetUserById(long id)
        {
            var user = await _usersService.GetUserByIdAsync(id);
            if (user == null)
            {
                return NotFound("Kullanıcı bulunamadı.");
            }
            return Ok(user);
        }

        [HttpPost]
        public async Task<IActionResult> CreateUser(CreateUserDto dto)
        {
            var(success,message) = await _usersService.CreateUserAsync(dto);
            if (success)
            {
                return Ok(message);
            }
            return BadRequest(message);
        }

        [HttpPut]
        public async Task<IActionResult> UpdateUser(UpdateUserDto dto)
        {
            var (success, message) = await _usersService.UpdateUserAsync(dto);
            if (success)
            {
                return Ok(message);
            }
            return BadRequest(message);
        }

        [HttpPatch("{id}/toggle-status")]
        public async Task<IActionResult> ToggleUserStatus(long id)
        {
            var success = await _usersService.ToggleUserStatusAsync(id);
            if (success)
            {
                return Ok("Kullanıcı durumu başarıyla değiştirildi.");
            }
            return NotFound("Kullanıcı bulunamadı.");
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(long id)
        {
            var (success, message) = await _usersService.DeleteUserAsync(id);
            if (success)
            {
                return Ok(message);
            }
            return BadRequest(message);
        }
    }
}
