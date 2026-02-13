namespace E_Voting.Models
{
    public class DashboardViewModel
    {
        public User? CurrentUser { get; set; }
        public List<Candidate> Candidates { get; set; } = new();
        public Vote? UserVote { get; set; }
        public bool HasVoted { get; set; } = false;
    }
}
