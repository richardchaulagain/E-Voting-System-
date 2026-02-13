using E_Voting.Models;
using Microsoft.EntityFrameworkCore;

namespace E_Voting.Data.Repositories
{
    public interface ICandidateRequestRepository
    {
        Task<CandidateRequest?> GetByIdAsync(int id);
        Task<List<CandidateRequest>> GetAllAsync();
        Task<List<CandidateRequest>> GetPendingAsync();
        Task<List<CandidateRequest>> GetByUserIdAsync(int userId);
        Task AddAsync(CandidateRequest request);
        Task UpdateAsync(CandidateRequest request);
        Task DeleteAsync(int id);
        Task SaveChangesAsync();
    }

    public class CandidateRequestRepository : ICandidateRequestRepository
    {
        private readonly ApplicationDbContext _context;

        public CandidateRequestRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<CandidateRequest?> GetByIdAsync(int id)
        {
            return await _context.CandidateRequests.FindAsync(id);
        }

        public async Task<List<CandidateRequest>> GetAllAsync()
        {
            return await _context.CandidateRequests.OrderByDescending(r => r.CreatedAt).ToListAsync();
        }

        public async Task<List<CandidateRequest>> GetPendingAsync()
        {
            return await _context.CandidateRequests
                .Where(r => r.Status == "Pending")
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<CandidateRequest>> GetByUserIdAsync(int userId)
        {
            return await _context.CandidateRequests
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        public async Task AddAsync(CandidateRequest request)
        {
            await _context.CandidateRequests.AddAsync(request);
            await SaveChangesAsync();
        }

        public async Task UpdateAsync(CandidateRequest request)
        {
            _context.CandidateRequests.Update(request);
            await SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var request = await GetByIdAsync(id);
            if (request != null)
            {
                _context.CandidateRequests.Remove(request);
                await SaveChangesAsync();
            }
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
