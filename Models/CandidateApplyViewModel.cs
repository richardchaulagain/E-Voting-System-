using System.ComponentModel.DataAnnotations;

namespace E_Voting.Models
{
    public class CandidateApplyViewModel
    {
        [Required(ErrorMessage = "Full Name is required")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Bio is required")]
        [StringLength(500)]
        public string Bio { get; set; } = string.Empty;

        [Url(ErrorMessage = "Please enter a valid photo URL")]
        public string PhotoUrl { get; set; } = string.Empty;
        public Microsoft.AspNetCore.Http.IFormFile? PhotoFile { get; set; }
        public Microsoft.AspNetCore.Http.IFormFile? SymbolFile { get; set; }
        public string Address { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }
}
