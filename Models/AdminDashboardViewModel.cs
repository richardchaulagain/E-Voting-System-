namespace E_Voting.Models
{
    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalCandidates { get; set; }
        public int TotalVotes { get; set; }
        public int PendingRequests { get; set; }
        public List<CandidateRequest> CandidateRequests { get; set; } = new();
    }
}
