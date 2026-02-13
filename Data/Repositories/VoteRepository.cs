using E_Voting.Models;
using Microsoft.EntityFrameworkCore;

namespace E_Voting.Data.Repositories
{
    public interface IVoteRepository
    {
        Task<Vote?> GetVoteByIdAsync(int id);
        Task<List<Vote>> GetAllVotesAsync();
        Task<Vote?> GetUserVoteAsync(int userId);
        Task AddVoteAsync(Vote vote);
        Task DeleteVoteAsync(int id);
        Task SaveChangesAsync();
    }

    public class VoteRepository : IVoteRepository
    {
        private readonly ApplicationDbContext _context;

        public VoteRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Vote?> GetVoteByIdAsync(int id)
        {
            return await _context.Votes.FindAsync(id);
        }

        public async Task<List<Vote>> GetAllVotesAsync()
        {
            return await _context.Votes.ToListAsync();
        }

        public async Task<Vote?> GetUserVoteAsync(int userId)
        {
            return await _context.Votes.FirstOrDefaultAsync(v => v.UserId == userId);
        }

        public async Task AddVoteAsync(Vote vote)
        {
            await _context.Votes.AddAsync(vote);
            await SaveChangesAsync();
        }

        public async Task DeleteVoteAsync(int id)
        {
            var vote = await GetVoteByIdAsync(id);
            if (vote != null)
            {
                _context.Votes.Remove(vote);
                await SaveChangesAsync();
            }
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
