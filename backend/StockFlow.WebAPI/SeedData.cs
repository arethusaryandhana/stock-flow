using Microsoft.EntityFrameworkCore;
using StockFlow.Application.Abstractions.Services;
using StockFlow.Core;
using StockFlow.Infrastructure;
using StockFlow.WebAPI;
public static class SeedData
{
    public static async Task Run(
        StockFlowDbContext db,
        IPasswordService passwords,
        bool seedDemo)
    {
        var roles = await db.Roles.ToDictionaryAsync(role => role.Name);
        foreach (var roleName in new[] { "Admin", "Manager", "Staff" })
        {
            if (roles.ContainsKey(roleName))
                continue;

            var role = new Role { Name = roleName, IsSystem = true };
            roles.Add(roleName, role);
            db.Roles.Add(role);
        }

        await db.SaveChangesAsync();

        if (seedDemo)
            await DemoSeedData.RunAsync(db, passwords, roles, DateTime.UtcNow);
    }
}
