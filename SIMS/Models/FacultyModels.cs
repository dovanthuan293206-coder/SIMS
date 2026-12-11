using System.ComponentModel.DataAnnotations;
using SIMS.SimsDB.Entities;

namespace SIMS.Models
{
    /// <summary>Form used by the Admin to add or edit a faculty (lecturer) account.</summary>
    public class FacultyFormViewModel
    {
        public int Id { get; set; }

        [Required, StringLength(50, MinimumLength = 3)]
        public string Username { get; set; } = "";

        [Required, EmailAddress, StringLength(150)]
        public string Email { get; set; } = "";

        /// <summary>Required on create; leave empty on edit to keep the old password.</summary>
        [DataType(DataType.Password)]
        public string? Password { get; set; }

        [StringLength(20)]
        public string? Phone { get; set; }

        [StringLength(255)]
        public string? Address { get; set; }

        [Display(Name = "Lock account")]
        public bool Locked { get; set; }
    }

    public class FacultyListViewModel
    {
        public IReadOnlyList<User> Items { get; set; } = Array.Empty<User>();
        public string? Keyword { get; set; }
        /// <summary>"" (all) | "active" | "locked"</summary>
        public string? Status { get; set; }
        public int Total { get; set; }
        public int ActiveCount { get; set; }
        public int LockedCount { get; set; }
    }
}
