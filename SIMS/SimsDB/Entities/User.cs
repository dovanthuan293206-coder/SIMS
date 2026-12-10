namespace SIMS.SimsDB.Entities
{
    public class User
    {
        // dinh nghia cac thuoc tinh cua class chinh la cac cot trong bang "Users"
        // Ten cua cac cot trong bang "Users" viet nhu the nao thi o day viet dung theo nhu vay

        public int Id { get; set; }
        public string Username { get; set; } = null!;

        /// <summary>PBKDF2 hash: PBKDF2$iterations$salt$hash (never the plain password).</summary>
        public string Password { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string? Phone { get; set; }
        public string? Address { get; set; }

        /// <summary>Admin | Faculty | Student</summary>
        public string Role { get; set; } = "Student";

        /// <summary>0 = active, 1 = locked (cannot sign in).</summary>
        public byte Status { get; set; } = 0;
        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        /// <summary>Only for users with role Student: the linked student record.</summary>
        public string? StudentId { get; set; }
        public Student? Student { get; set; }
    }
}
