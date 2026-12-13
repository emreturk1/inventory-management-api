using Microsoft.AspNetCore.Identity;

namespace InventoryApi.Models;

public class ApplicationUser : IdentityUser
{
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
