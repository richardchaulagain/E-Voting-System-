using System;

namespace E_Voting.Models
{
    public class UserEditRequest
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string? Status { get; set; } = "Pending"; // Pending, Approved, Rejected
        public DateTime RequestedAt { get; set; } = DateTime.Now;
        public DateTime? ApprovedAt { get; set; }
        public string? RejectionReason { get; set; }

        // Requested fields
        public string? FullName { get; set; }
        public string? PhoneNumber { get; set; }
        public string? FatherName { get; set; }
        public string? MotherName { get; set; }
        public string? PermanentAddress { get; set; }
        public int? ProvinceId { get; set; }
        public int? DistrictId { get; set; }

        // Uploaded files for the request (relative paths)
        public string? PhotoPath { get; set; }
        public string? IdCardPath { get; set; }
    }
}
