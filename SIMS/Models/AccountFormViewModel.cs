using System.ComponentModel.DataAnnotations;

namespace SIMS.Models
{
    public class AccountFormViewModel
    {
        public int Id { get; set; }

        [Required, StringLength(50, MinimumLength = 3)]
        public string Username { get; set; } = "";

        [Required, EmailAddress, StringLength(150)]
        public string Email { get; set; } = "";

        /// <summary>Required on create; leave empty on edit to keep the old password.</summary>
        [DataType(DataType.Password)]
        public string? Password { get; set; }

        [Required]
        public string Role { get; set; } = "Student";

        public string? StudentId { get; set; }

        [StringLength(20)]
        public string? Phone { get; set; }

        [StringLength(255)]
        public string? Address { get; set; }

        public bool Locked { get; set; }
    }
}
