using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebCompositionService.Server.Models
{
    public class User : IdentityUser<Guid>
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string FullName { get; set; }
        public DateTime CreateAt { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class Role : IdentityRole<Guid>
    {
        public string Description { get; set; } = string.Empty;
    }
    public class UserRefreshToken
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; } 
        public string Token { get; set; } 
        public DateTime ExpiresAt { get; set; }
        public DateTime CreateAt { get; set; }
        public bool IsRevoked { get; set; }
        [ForeignKey(nameof(UserId))]
        public User user {get; set;}
    }
}
