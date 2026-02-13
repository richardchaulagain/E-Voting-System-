namespace E_Voting.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public bool HasVoted { get; set; } = false;
        public string Role { get; set; } = "Voter"; // "Voter" or "Admin"
        
        // New profile fields
        public string? UniqueId { get; set; }
        public int? ProvinceId { get; set; }
        public int? DistrictId { get; set; }
        public string FatherName { get; set; } = string.Empty;
        public string MotherName { get; set; } = string.Empty;
        public string PermanentAddress { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string? PhotoPath { get; set; }
        public string? IdCardPath { get; set; }
        public string? PhotoHash { get; set; }

        public Province? Province { get; set; }
        public District? District { get; set; }
    }
}
