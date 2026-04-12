namespace E_Voting.Models
{
    public class Election
    {
        public int Id { get; set; }
        
        // Candidate registration period
        public DateTime? CandidateRegistrationStartDate { get; set; }
        public DateTime? CandidateRegistrationEndDate { get; set; }
        
        // Voting period
        public DateTime? VotingStartDate { get; set; }
        public DateTime? VotingEndDate { get; set; }
        
        // Old field for backward compatibility
        public bool IsOpen { get; set; } = false;
        
        // Control whether voting results are visible to regular users
        public bool ResultsPublished { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        // Helper methods to check if periods are active
        public bool IsCandidateRegistrationOpen()
        {
            var now = DateTime.Now;
            return CandidateRegistrationStartDate.HasValue 
                && CandidateRegistrationEndDate.HasValue
                && now >= CandidateRegistrationStartDate.Value
                && now <= CandidateRegistrationEndDate.Value;
        }
        
        public bool IsVotingOpen()
        {
            var now = DateTime.Now;
            return VotingStartDate.HasValue 
                && VotingEndDate.HasValue
                && now >= VotingStartDate.Value
                && now <= VotingEndDate.Value;
        }

        public bool HasActiveElection()
        {
            return IsOpen
                || CandidateRegistrationStartDate.HasValue
                || CandidateRegistrationEndDate.HasValue
                || VotingStartDate.HasValue
                || VotingEndDate.HasValue
                || ResultsPublished;
        }
    }
}
