using E_Voting.Models;
using Microsoft.EntityFrameworkCore;

namespace E_Voting.Data.Repositories
{
    public interface IQuestionAnswerRepository
    {
        Task<List<QuestionAnswer>> GetAllAsync();
        Task<QuestionAnswer?> GetByIdAsync(int id);
        Task<List<QuestionAnswer>> GetActiveScheduledAsync();
        Task<QuestionAnswer?> GetByQuestionAsync(string question);
        Task AddAsync(QuestionAnswer qa);
        Task UpdateAsync(QuestionAnswer qa);
        Task DeleteAsync(int id);
        Task SaveChangesAsync();
    }

    public class QuestionAnswerRepository : IQuestionAnswerRepository
    {
        private readonly ApplicationDbContext _context;

        public QuestionAnswerRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<QuestionAnswer>> GetAllAsync()
        {
            return await _context.QuestionAnswers.ToListAsync();
        }

        public async Task<QuestionAnswer?> GetByIdAsync(int id)
        {
            return await _context.QuestionAnswers.FindAsync(id);
        }

        public async Task<List<QuestionAnswer>> GetActiveScheduledAsync()
        {
            var now = DateTime.Now;
            return await _context.QuestionAnswers
                .Where(qa => qa.IsActive && qa.StartDate <= now && qa.EndDate >= now)
                .ToListAsync();
        }

        public async Task<QuestionAnswer?> GetByQuestionAsync(string question)
        {
            var now = DateTime.Now;
            return await _context.QuestionAnswers
                .FirstOrDefaultAsync(qa => qa.IsActive && qa.StartDate <= now && qa.EndDate >= now &&
                                           qa.Question.Trim().ToLower() == question.Trim().ToLower());
        }

        public async Task AddAsync(QuestionAnswer qa)
        {
            _context.QuestionAnswers.Add(qa);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(QuestionAnswer qa)
        {
            _context.QuestionAnswers.Update(qa);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var qa = await _context.QuestionAnswers.FindAsync(id);
            if (qa != null)
            {
                _context.QuestionAnswers.Remove(qa);
                await _context.SaveChangesAsync();
            }
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}