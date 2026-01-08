using System.ComponentModel.DataAnnotations;

namespace Gateway.DTO
{
    public class UserInfo
    {
        public int Id { get; set; }

        [Required]
        public string? Name { get; set; }

        [Required]
        [EmailAddress]
        public string? Email { get; set; }

        [Required]
        public string? Password { get; set; }

        [Required]
        public string? Username { get; set; }

        public string? Phone { get; set; }
    }
}
