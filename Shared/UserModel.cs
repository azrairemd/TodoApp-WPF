using System;
using System.Collections.Generic;
using System.Text;

namespace Shared
{
    public class UserModel
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string Email { get; set; } = "";
        public string PasswordHash { get; set; } = "";
        public string PasswordSalt { get; set; }
        public string DisplayName { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
