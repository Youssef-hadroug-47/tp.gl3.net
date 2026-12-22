using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.ViewModels;

namespace ASPCoreFirstApp.Controllers;

[Route("[controller]")]
[Authorize(Roles = "Admin")]
public class UserManagementController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UserManagementController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index()
    {
        List<ApplicationUser> users = await _userManager.Users
            .OrderBy(u => u.Email)
            .ToListAsync();

        List<UserListItemViewModel> model = new();
        foreach (ApplicationUser user in users)
        {
            model.Add(new UserListItemViewModel
            {
                Id = user.Id,
                Email = user.Email ?? user.UserName ?? string.Empty,
                City = user.City,
                CustomerId = user.CustomerId,
                Roles = await _userManager.GetRolesAsync(user),
            });
        }

        return View(model);
    }
}
