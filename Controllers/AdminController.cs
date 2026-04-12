using E_Voting.Data.Repositories;
using E_Voting.Models;
using E_Voting.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace E_Voting.Controllers
{
    public class AdminController : Controller
    {
        private readonly IUserRepository _userRepository;
        private readonly ICandidateRepository _candidateRepository;
        private readonly ICandidateRequestRepository _candidateRequestRepository;
        private readonly IVoteRepository _voteRepository;
        private readonly IQuestionAnswerRepository _questionAnswerRepository;
            private readonly E_Voting.Data.ApplicationDbContext _context;

        public AdminController(
            IUserRepository userRepository,
            ICandidateRepository candidateRepository,
            ICandidateRequestRepository candidateRequestRepository,
            IVoteRepository voteRepository,
            IQuestionAnswerRepository questionAnswerRepository,
            E_Voting.Data.ApplicationDbContext context)
        {
            _userRepository = userRepository;
            _candidateRepository = candidateRepository;
            _candidateRequestRepository = candidateRequestRepository;
            _voteRepository = voteRepository;
            _questionAnswerRepository = questionAnswerRepository;
            _context = context;
        }

        // Check if user is admin
        private async Task<bool> IsAdminAsync()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return false;

            var user = await _userRepository.GetUserByIdAsync(userId.Value);
            return user != null && user.Role == "Admin";
        }

        // Redirect to login if not admin
        private async Task<IActionResult?> CheckAdminAccessAsync()
        {
            if (!await IsAdminAsync())
            {
                TempData["ErrorMessage"] = "Access Denied. Admin privileges required.";
                return RedirectToAction("Index", "Home");
            }
            return null;
        }

        // GET: Admin Dashboard
        public async Task<IActionResult> Dashboard()
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            try
            {
                var totalUsers = (await _userRepository.GetAllUsersAsync()).Count;
                var totalCandidates = (await _candidateRepository.GetAllCandidatesAsync()).Count;
                var totalVotes = (await _voteRepository.GetAllVotesAsync()).Count;
                var pendingRequests = await _candidateRequestRepository.GetPendingAsync();
                var allRequests = await _candidateRequestRepository.GetAllAsync();

                var model = new AdminDashboardViewModel
                {
                    TotalUsers = totalUsers,
                    TotalCandidates = totalCandidates,
                    TotalVotes = totalVotes,
                    PendingRequests = pendingRequests.Count,
                    CandidateRequests = allRequests
                };

                return View(model);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("Index", "Home");
            }
        }

        // GET: Candidate Requests
        public async Task<IActionResult> CandidateRequests(string status = "All")
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            try
            {
                var requests = await _candidateRequestRepository.GetAllAsync();

                if (status != "All")
                {
                    requests = requests.Where(r => r.Status == status).ToList();
                }

                return View(requests);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("Dashboard");
            }
        }

        // POST: Approve Candidate Request
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveRequest(int id)
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            try
            {
                var request = await _candidateRequestRepository.GetByIdAsync(id);
                if (request == null)
                {
                    TempData["ErrorMessage"] = "Request not found.";
                    return RedirectToAction("CandidateRequests");
                }

                if (request.Status != "Pending")
                {
                    TempData["ErrorMessage"] = "Can only approve pending requests.";
                    return RedirectToAction("CandidateRequests");
                }

                // Create candidate from approved request
                var candidate = new Candidate
                {
                    Name = request.Name,
                    Bio = request.Bio,
                    // Extract only the photo URL part (remove symbol if present)
                    PhotoUrl = request.PhotoUrl?.Split('|').FirstOrDefault() ?? string.Empty,
                    VoteCount = 0
                };

                await _candidateRepository.AddCandidateAsync(candidate);

                // Update request status
                request.Status = "Approved";
                request.ApprovedAt = DateTime.Now;
                await _candidateRequestRepository.UpdateAsync(request);

                TempData["SuccessMessage"] = $"Candidate request '{request.Name}' has been approved!";
                return RedirectToAction("CandidateRequests");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("CandidateRequests");
            }
        }

        // GET: Reject Request Form
        public async Task<IActionResult> RejectRequest(int id)
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            try
            {
                var request = await _candidateRequestRepository.GetByIdAsync(id);
                if (request == null)
                {
                    TempData["ErrorMessage"] = "Request not found.";
                    return RedirectToAction("CandidateRequests");
                }

                return View(request);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("CandidateRequests");
            }
        }

        // POST: Reject Request
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectRequest(int id, string rejectionReason)
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            try
            {
                if (string.IsNullOrWhiteSpace(rejectionReason))
                {
                    TempData["ErrorMessage"] = "Rejection reason is required.";
                    return RedirectToAction("RejectRequest", new { id });
                }

                var request = await _candidateRequestRepository.GetByIdAsync(id);
                if (request == null)
                {
                    TempData["ErrorMessage"] = "Request not found.";
                    return RedirectToAction("CandidateRequests");
                }

                if (request.Status != "Pending")
                {
                    TempData["ErrorMessage"] = "Can only reject pending requests.";
                    return RedirectToAction("CandidateRequests");
                }

                // Update request status
                request.Status = "Rejected";
                request.RejectionReason = rejectionReason;
                await _candidateRequestRepository.UpdateAsync(request);

                TempData["SuccessMessage"] = $"Candidate request '{request.Name}' has been rejected.";
                return RedirectToAction("CandidateRequests");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("CandidateRequests");
            }
        }

        // GET: View All Users
        public async Task<IActionResult> Users()
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            try
            {
                var users = await _userRepository.GetAllUsersAsync();
                return View(users);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("Dashboard");
            }
        }

        // GET: User Edit Requests
        public async Task<IActionResult> UserEditRequests(string status = "All")
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            try
            {
                var requests = await _context.UserEditRequests.ToListAsync();

                if (status != "All")
                {
                    requests = requests.Where(r => r.Status == status).ToList();
                }

                // Build viewmodels that include requester name/email
                var vmList = new List<E_Voting.Models.UserEditRequestViewModel>();
                foreach (var r in requests)
                {
                    var user = await _userRepository.GetUserByIdAsync(r.UserId);
                    vmList.Add(new E_Voting.Models.UserEditRequestViewModel
                    {
                        Request = r,
                        UserId = r.UserId,
                        UserName = user?.FullName,
                        UserEmail = user?.Email
                    });
                }

                return View(vmList);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("Dashboard");
            }
        }

        // POST: Approve User Edit Request
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveUserEdit(int id)
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            try
            {
                var req = await _context.UserEditRequests.FindAsync(id);
                if (req == null)
                {
                    TempData["ErrorMessage"] = "Request not found.";
                    return RedirectToAction("UserEditRequests");
                }

                if (req.Status != "Pending")
                {
                    TempData["ErrorMessage"] = "Can only approve pending requests.";
                    return RedirectToAction("UserEditRequests");
                }

                var user = await _userRepository.GetUserByIdAsync(req.UserId);
                if (user == null)
                {
                    TempData["ErrorMessage"] = "Associated user not found.";
                    return RedirectToAction("UserEditRequests");
                }

                // Apply changes
                user.FullName = req.FullName ?? user.FullName;
                user.PhoneNumber = req.PhoneNumber ?? user.PhoneNumber;
                user.FatherName = req.FatherName ?? user.FatherName;
                user.MotherName = req.MotherName ?? user.MotherName;
                user.PermanentAddress = req.PermanentAddress ?? user.PermanentAddress;
                user.ProvinceId = req.ProvinceId ?? user.ProvinceId;
                user.DistrictId = req.DistrictId ?? user.DistrictId;

                if (!string.IsNullOrEmpty(req.PhotoPath))
                {
                    user.PhotoPath = req.PhotoPath;
                    // Update PhotoHash if file exists
                    var storedPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", user.PhotoPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                    if (System.IO.File.Exists(storedPath))
                    {
                        using var fs = System.IO.File.OpenRead(storedPath);
                        user.PhotoHash = await ImageHelper.ComputeAverageHashAsync(fs);
                    }
                }

                if (!string.IsNullOrEmpty(req.IdCardPath))
                {
                    user.IdCardPath = req.IdCardPath;
                }

                // mark request approved
                req.Status = "Approved";
                req.ApprovedAt = DateTime.Now;

                await _userRepository.UpdateUserAsync(user);
                _context.UserEditRequests.Update(req);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "User edit request approved and applied.";
                return RedirectToAction("UserEditRequests");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("UserEditRequests");
            }
        }

        // POST: Reject User Edit Request
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectUserEdit(int id, string rejectionReason)
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            try
            {
                if (string.IsNullOrWhiteSpace(rejectionReason))
                {
                    TempData["ErrorMessage"] = "Rejection reason is required.";
                    return RedirectToAction("UserEditRequests");
                }

                var req = await _context.UserEditRequests.FindAsync(id);
                if (req == null)
                {
                    TempData["ErrorMessage"] = "Request not found.";
                    return RedirectToAction("UserEditRequests");
                }

                if (req.Status != "Pending")
                {
                    TempData["ErrorMessage"] = "Can only reject pending requests.";
                    return RedirectToAction("UserEditRequests");
                }

                req.Status = "Rejected";
                req.RejectionReason = rejectionReason;
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "User edit request rejected.";
                return RedirectToAction("UserEditRequests");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("UserEditRequests");
            }
        }

        // GET: Edit User
        public async Task<IActionResult> EditUser(int id)
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            try
            {
                var user = await _userRepository.GetUserByIdAsync(id);
                if (user == null)
                {
                    TempData["ErrorMessage"] = "User not found";
                    return RedirectToAction("Users");
                }

                return View(user);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("Users");
            }
        }

        // POST: Edit User
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(int id, User model)
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            try
            {
                var user = await _userRepository.GetUserByIdAsync(id);
                if (user == null)
                {
                    TempData["ErrorMessage"] = "User not found";
                    return RedirectToAction("Users");
                }

                // Update user details
                user.FullName = model.FullName;
                user.Role = model.Role;
                user.HasVoted = model.HasVoted;

                await _userRepository.UpdateUserAsync(user);
                await _userRepository.SaveChangesAsync();

                TempData["SuccessMessage"] = "User updated successfully";
                return RedirectToAction("Users");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
                return View(model);
            }
        }

        // GET: Delete User (Confirmation)
        public async Task<IActionResult> DeleteUser(int id)
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            try
            {
                var user = await _userRepository.GetUserByIdAsync(id);
                if (user == null)
                {
                    TempData["ErrorMessage"] = "User not found";
                    return RedirectToAction("Users");
                }

                return View(user);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("Users");
            }
        }

        // POST: Delete User
        [HttpPost, ActionName("DeleteUser")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUserConfirmed(int id)
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            try
            {
                var user = await _userRepository.GetUserByIdAsync(id);
                if (user == null)
                {
                    TempData["ErrorMessage"] = "User not found";
                    return RedirectToAction("Users");
                }

                // Prevent deleting admin user
                if (user.Role == "Admin")
                {
                    TempData["ErrorMessage"] = "Cannot delete admin users";
                    return RedirectToAction("Users");
                }

                // Delete user's votes first (due to foreign key constraint)
                var votes = await _voteRepository.GetAllVotesAsync();
                var userVotes = votes.Where(v => v.UserId == id).ToList();
                foreach (var vote in userVotes)
                {
                    await _voteRepository.DeleteVoteAsync(vote.Id);
                }

                // Delete user's candidate requests
                var candidateRequests = await _candidateRequestRepository.GetByUserIdAsync(id);
                foreach (var request in candidateRequests)
                {
                    await _candidateRequestRepository.DeleteAsync(request.Id);
                }

                await _userRepository.DeleteUserAsync(user.Id);
                await _userRepository.SaveChangesAsync();

                TempData["SuccessMessage"] = "User deleted successfully";
                return RedirectToAction("Users");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("Users");
            }
        }

        // GET: View All Candidates
        public async Task<IActionResult> Candidates()
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            try
            {
                var election = await _context.Elections.FirstOrDefaultAsync();
                var electionActive = election != null && election.HasActiveElection();
                var candidates = electionActive
                    ? await _candidateRepository.GetAllCandidatesAsync()
                    : new List<Candidate>();

                return View(candidates);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("Dashboard");
            }
        }

        // GET: View Voting Results
        public async Task<IActionResult> VotingResults()
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            try
            {
                var election = await _context.Elections.FirstOrDefaultAsync();
                var electionActive = election != null && election.HasActiveElection();
                var candidates = electionActive
                    ? await _candidateRepository.GetAllCandidatesAsync()
                    : new List<Candidate>();

                var votes = electionActive
                    ? await _voteRepository.GetAllVotesAsync()
                    : new List<Vote>();

                var totalVotes = votes.Count;
                var orderedCandidates = candidates.OrderByDescending(c => c.VoteCount).ToList();
                var model = new
                {
                    Candidates = orderedCandidates,
                    TotalVotes = totalVotes,
                    ResultsPublished = election?.ResultsPublished ?? false,
                    Winner = orderedCandidates.FirstOrDefault()
                };

                return View(model);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("Dashboard");
            }
        }

        // GET: Election control panel
        public async Task<IActionResult> ElectionPanel()
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            var election = await _context.Elections.FirstOrDefaultAsync();
            return View(election);
        }

        // POST: Schedule candidate registration period
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ScheduleCandidateRegistration(DateTime candidateStartDate, DateTime candidateEndDate)
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            try
            {
                if (candidateStartDate >= candidateEndDate)
                {
                    TempData["ErrorMessage"] = "Start date must be before end date.";
                    return RedirectToAction("ElectionPanel");
                }

                var election = await _context.Elections.FirstOrDefaultAsync();
                if (election == null)
                {
                    election = new Election 
                    { 
                        CandidateRegistrationStartDate = candidateStartDate,
                        CandidateRegistrationEndDate = candidateEndDate
                    };
                    _context.Elections.Add(election);
                }
                else
                {
                    election.CandidateRegistrationStartDate = candidateStartDate;
                    election.CandidateRegistrationEndDate = candidateEndDate;
                    _context.Elections.Update(election);
                }
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Candidate registration period scheduled: {candidateStartDate:yyyy-MM-dd HH:mm} to {candidateEndDate:yyyy-MM-dd HH:mm}";
                return RedirectToAction("ElectionPanel");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("ElectionPanel");
            }
        }

        // POST: Schedule voting period
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ScheduleVoting(DateTime votingStartDate, DateTime votingEndDate)
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            try
            {
                if (votingStartDate >= votingEndDate)
                {
                    TempData["ErrorMessage"] = "Start date must be before end date.";
                    return RedirectToAction("ElectionPanel");
                }

                var election = await _context.Elections.FirstOrDefaultAsync();
                if (election == null)
                {
                    election = new Election 
                    { 
                        VotingStartDate = votingStartDate,
                        VotingEndDate = votingEndDate
                    };
                    _context.Elections.Add(election);
                }
                else
                {
                    election.VotingStartDate = votingStartDate;
                    election.VotingEndDate = votingEndDate;
                    _context.Elections.Update(election);
                }
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Voting period scheduled: {votingStartDate:yyyy-MM-dd HH:mm} to {votingEndDate:yyyy-MM-dd HH:mm}";
                return RedirectToAction("ElectionPanel");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("ElectionPanel");
            }
        }

        // POST: Reset election (clear all settings)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetElection()
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            try
            {
                var election = await _context.Elections.FirstOrDefaultAsync();
                if (election != null)
                {
                    election.CandidateRegistrationStartDate = null;
                    election.CandidateRegistrationEndDate = null;
                    election.VotingStartDate = null;
                    election.VotingEndDate = null;
                    election.IsOpen = false;
                    election.ResultsPublished = false;
                    _context.Elections.Update(election);
                    await _context.SaveChangesAsync();
                }
                TempData["SuccessMessage"] = "Election schedule has been reset.";
                return RedirectToAction("ElectionPanel");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("ElectionPanel");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> OpenElection()
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            var election = await _context.Elections.FirstOrDefaultAsync();
            if (election == null)
            {
                election = new Election { IsOpen = true };
                _context.Elections.Add(election);
            }
            else
            {
                election.IsOpen = true;
                _context.Elections.Update(election);
            }
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Election opened. Users can now apply for candidacy.";
            return RedirectToAction("ElectionPanel");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CloseElection()
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            var election = await _context.Elections.FirstOrDefaultAsync();
            if (election != null)
            {
                election.IsOpen = false;
                _context.Elections.Update(election);
                await _context.SaveChangesAsync();
            }
            TempData["SuccessMessage"] = "Election closed. Candidate applications are now disabled.";
            return RedirectToAction("ElectionPanel");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PublishResults()
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            var election = await _context.Elections.FirstOrDefaultAsync();
            if (election == null)
            {
                TempData["ErrorMessage"] = "Election record not found.";
                return RedirectToAction("ElectionPanel");
            }

            election.ResultsPublished = true;
            _context.Elections.Update(election);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Voting results are now published to users.";
            return RedirectToAction("ElectionPanel");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnpublishResults()
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            var election = await _context.Elections.FirstOrDefaultAsync();
            if (election == null)
            {
                TempData["ErrorMessage"] = "Election record not found.";
                return RedirectToAction("ElectionPanel");
            }

            election.ResultsPublished = false;
            _context.Elections.Update(election);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Voting results are no longer visible to users.";
            return RedirectToAction("ElectionPanel");
        }

        // GET: QuestionAnswers
        public async Task<IActionResult> QuestionAnswers()
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            var qas = await _questionAnswerRepository.GetAllAsync();
            return View(qas);
        }

        // GET: Create QuestionAnswer
        public async Task<IActionResult> CreateQuestionAnswer()
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            return View();
        }

        // POST: Create QuestionAnswer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateQuestionAnswer(QuestionAnswer model)
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            if (ModelState.IsValid)
            {
                await _questionAnswerRepository.AddAsync(model);
                TempData["SuccessMessage"] = "Question and Answer added successfully.";
                return RedirectToAction("QuestionAnswers");
            }
            return View(model);
        }

        // GET: Edit QuestionAnswer
        public async Task<IActionResult> EditQuestionAnswer(int id)
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            var qa = await _questionAnswerRepository.GetByIdAsync(id);
            if (qa == null)
                return NotFound();

            return View(qa);
        }

        // POST: Edit QuestionAnswer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditQuestionAnswer(QuestionAnswer model)
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            if (ModelState.IsValid)
            {
                await _questionAnswerRepository.UpdateAsync(model);
                TempData["SuccessMessage"] = "Question and Answer updated successfully.";
                return RedirectToAction("QuestionAnswers");
            }
            return View(model);
        }

        // POST: Delete QuestionAnswer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteQuestionAnswer(int id)
        {
            var accessCheck = await CheckAdminAccessAsync();
            if (accessCheck != null)
                return accessCheck;

            await _questionAnswerRepository.DeleteAsync(id);
            TempData["SuccessMessage"] = "Question and Answer deleted successfully.";
            return RedirectToAction("QuestionAnswers");
        }
    }
}
