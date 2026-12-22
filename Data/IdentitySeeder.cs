using Microsoft.AspNetCore.Identity;
using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Data;

public static class IdentitySeeder
{
    public const string AdminRole = "Admin";
    public const string CustomerRole = "Customer";

    /// <summary>
    /// Crée les rôles Admin et Customer et le compte administrateur s'ils sont absents.
    /// Le mot de passe est lu dans la configuration (clé AdminAccount:Password), alimentée par
    /// User Secrets en développement ou par la variable d'environnement AdminAccount__Password.
    /// </summary>
    public static async Task SeedAsync(IServiceProvider services)
    {
        using IServiceScope scope = services.CreateScope();
        IServiceProvider provider = scope.ServiceProvider;

        RoleManager<IdentityRole> roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        UserManager<ApplicationUser> userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        IConfiguration configuration = provider.GetRequiredService<IConfiguration>();
        ILogger logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(IdentitySeeder));

        foreach (string role in new[] { AdminRole, CustomerRole })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        string? email = configuration["AdminAccount:Email"];
        string? password = configuration["AdminAccount:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "Compte administrateur non créé : définissez AdminAccount:Email et AdminAccount:Password (User Secrets ou variables d'environnement).");
            return;
        }

        ApplicationUser? admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                City = configuration["AdminAccount:City"],
            };

            IdentityResult result = await userManager.CreateAsync(admin, password);
            if (!result.Succeeded)
            {
                logger.LogError("Création de l'administrateur impossible : {Errors}",
                    string.Join(", ", result.Errors.Select(e => e.Description)));
                return;
            }
        }

        if (!await userManager.IsInRoleAsync(admin, AdminRole))
        {
            await userManager.AddToRoleAsync(admin, AdminRole);
        }
    }
}
