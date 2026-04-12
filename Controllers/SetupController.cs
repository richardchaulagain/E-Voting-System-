using E_Voting.Data;
using E_Voting.Data.Repositories;
using E_Voting.Models;
using E_Voting.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace E_Voting.Controllers
{
    public class SetupController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IUserRepository _userRepository;

        public SetupController(ApplicationDbContext context, IUserRepository userRepository)
        {
            _context = context;
            _userRepository = userRepository;
        }

        public async Task<IActionResult> Index()
        {
            // Check if admin exists
            var adminUser = await _userRepository.GetUserByEmailAsync("admin@evoting.com");
            if (adminUser != null)
            {
                ViewBag.Message = "Admin user already exists!";
                return View();
            }

            // Create admin user
            var admin = new User
            {
                Email = "admin@evoting.com",
                FullName = "Administrator",
                PasswordHash = PasswordHasher.HashPassword("Admin@123"),
                CreatedAt = DateTime.Now,
                HasVoted = false,
                Role = "Admin"
            };

            await _userRepository.AddUserAsync(admin);

            // Check if election exists
            var existingElection = await _context.Elections.FirstOrDefaultAsync();
            if (existingElection == null)
            {
                // Create default election schedule
                var election = new Election
                {
                    CandidateRegistrationStartDate = DateTime.Now.AddDays(-1), // Started yesterday
                    CandidateRegistrationEndDate = DateTime.Now.AddDays(7), // Ends in 7 days
                    VotingStartDate = DateTime.Now.AddDays(8), // Starts after registration
                    VotingEndDate = DateTime.Now.AddDays(15), // Ends 7 days later
                    CreatedAt = DateTime.Now
                };

                _context.Elections.Add(election);
                await _context.SaveChangesAsync();

                ViewBag.Message = "Admin user created successfully! Email: admin@evoting.com, Password: Admin@123<br/>Default election schedule created.";
            }
            else
            {
                ViewBag.Message = "Admin user created successfully! Email: admin@evoting.com, Password: Admin@123<br/>Election already exists.";
            }

            return View();
        }
    }
}
