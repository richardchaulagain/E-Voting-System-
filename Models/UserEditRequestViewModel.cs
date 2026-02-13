using System;

namespace E_Voting.Models
{
    public class UserEditRequestViewModel
    {
        public UserEditRequest Request { get; set; } = null!;
        public int UserId { get; set; }
        public string? UserName { get; set; }
        public string? UserEmail { get; set; }
    }
}
