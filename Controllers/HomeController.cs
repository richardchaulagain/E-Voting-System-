using System.Diagnostics;
using E_Voting.Data.Repositories;
using E_Voting.Models;
using E_Voting.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace E_Voting.Controllers
{
    public class HomeController : Controller
    {
        private readonly IUserRepository _userRepository;
        private readonly ICandidateRepository _candidateRepository;
        private readonly IVoteRepository _voteRepository;
        private readonly ICandidateRequestRepository _candidateRequestRepository;
        private readonly E_Voting.Data.ApplicationDbContext _context;

        public HomeController(IUserRepository userRepository, ICandidateRepository candidateRepository, IVoteRepository voteRepository, ICandidateRequestRepository candidateRequestRepository, E_Voting.Data.ApplicationDbContext context)
        {
            _userRepository = userRepository;
            _candidateRepository = candidateRepository;
            _voteRepository = voteRepository;
            _candidateRequestRepository = candidateRequestRepository;
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        // GET: Login
        public IActionResult Login()
        {
            return View();
        }

        // POST: Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var user = await _userRepository.GetUserByEmailAsync(model.Email);

                if (user == null || !PasswordHasher.VerifyPassword(model.Password, user.PasswordHash))
                {
                    ModelState.AddModelError(string.Empty, "Invalid email or password");
                    return View(model);
                }

                // Store user ID in session
                HttpContext.Session.SetInt32("UserId", user.Id);
                HttpContext.Session.SetString("UserEmail", user.Email);
                HttpContext.Session.SetString("UserName", user.FullName);
                HttpContext.Session.SetString("UserRole", user.Role);

                return RedirectToAction("Dashboard");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, $"An error occurred: {ex.Message}");
                return View(model);
            }
        }

        // GET: Signup
        public IActionResult Signup()
        {
            // Load provinces/districts for dropdowns
            var provinces = _context.Provinces.OrderBy(p => p.Number).ToList();
            var districts = _context.Districts.OrderBy(d => d.ProvinceId).ThenBy(d => d.Number).ToList();
            ViewBag.Provinces = provinces;
            ViewBag.Districts = districts;
            return View();
        }

        // POST: Signup
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Signup(SignupViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                // Check if email already exists
                var existingUser = await _userRepository.GetUserByEmailAsync(model.Email);
                if (existingUser != null)
                {
                    ModelState.AddModelError("Email", "This email is already registered");
                    return View(model);
                }

                // Create new user
                var user = new User
                {
                    Email = model.Email,
                    FullName = model.FullName,
                    PasswordHash = PasswordHasher.HashPassword(model.Password),
                    CreatedAt = DateTime.Now,
                    HasVoted = false
                };

                await _userRepository.AddUserAsync(user);

                // After saving user, generate a unique id using province/district numbers if available
                var provinceNumber = 0;
                var districtNumber = 0;
                if (model.DistrictId.HasValue)
                {
                    var district = await _context.Districts.FindAsync(model.DistrictId.Value);
                    if (district != null)
                    {
                        districtNumber = district.Number;
                        var province = await _context.Provinces.FindAsync(district.ProvinceId);
                        if (province != null)
                            provinceNumber = province.Number;
                    }
                }

                user.ProvinceId = model.ProvinceId;
                user.DistrictId = model.DistrictId;
                user.FatherName = model.FatherName;
                user.MotherName = model.MotherName;
                user.PermanentAddress = model.PermanentAddress;
                user.PhoneNumber = model.PhoneNumber;

                user.UniqueId = $"USR{user.Id:00000}-P{provinceNumber}-D{districtNumber}";

                // Save uploaded images (convert to webp) into wwwroot/uploads/{user.UniqueId}
                var uploadsRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                var userFolder = Path.Combine(uploadsRoot, user.UniqueId ?? ($"user_{user.Id}"));

                if (model.PhotoFile != null && model.PhotoFile.Length > 0)
                {
                    var photoPath = await ImageHelper.SaveAsWebPAsync(model.PhotoFile, userFolder, "photo");
                    // store relative path - should be /uploads/USR00000-P0-D0/photo.png
                    user.PhotoPath = $"/uploads/{user.UniqueId}/photo.png";
                    // compute and store photo hash
                    using var fs = System.IO.File.OpenRead(photoPath);
                    user.PhotoHash = await ImageHelper.ComputeAverageHashAsync(fs);
                }

                if (model.IdCardFile != null && model.IdCardFile.Length > 0)
                {
                    var idPath = await ImageHelper.SaveAsWebPAsync(model.IdCardFile, userFolder, "idcard");
                    user.IdCardPath = $"/uploads/{user.UniqueId}/idcard.png";
                }

                await _userRepository.UpdateUserAsync(user);

                TempData["SuccessMessage"] = "Account created successfully! Please login.";
                return RedirectToAction("Login");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, $"An error occurred: {ex.Message}");
                return View(model);
            }
        }

        // GET: Dashboard
        public async Task<IActionResult> Dashboard()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login");

            try
            {
                var user = await _userRepository.GetUserByIdAsync(userId.Value);
                if (user == null)
                    return RedirectToAction("Login");

                // Fix PhotoPath if it's incorrect
                bool needsUpdate = false;
                if (!string.IsNullOrEmpty(user.PhotoPath) && user.PhotoPath.Contains("userroot"))
                {
                    // Replace incorrect path with correct one
                    user.PhotoPath = $"/uploads/{user.UniqueId}/photo.png";
                    needsUpdate = true;
                }
                // Fix missing PhotoPath - if user has UniqueId but no PhotoPath, try to find photo file
                else if (string.IsNullOrEmpty(user.PhotoPath) && !string.IsNullOrEmpty(user.UniqueId))
                {
                    var uploadsRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                    var userFolder = Path.Combine(uploadsRoot, user.UniqueId);
                    var photoFile = Path.Combine(userFolder, "photo.png");
                    
                    if (System.IO.File.Exists(photoFile))
                    {
                        user.PhotoPath = $"/uploads/{user.UniqueId}/photo.png";
                        needsUpdate = true;
                    }
                }

                if (needsUpdate)
                {
                    await _userRepository.UpdateUserAsync(user);
                    // Reload to ensure latest data
                    user = await _userRepository.GetUserByIdAsync(userId.Value);
                    if (user == null)
                        return RedirectToAction("Login");
                }

                // Redirect admins to admin dashboard
                if (user.Role == "Admin")
                    return RedirectToAction("Dashboard", "Admin");

                var election = await _context.Elections.FirstOrDefaultAsync();
                var electionActive = election != null && election.HasActiveElection();

                var candidates = electionActive
                    ? await _candidateRepository.GetAllCandidatesAsync()
                    : new List<Candidate>();

                var userVote = electionActive
                    ? await _voteRepository.GetUserVoteAsync(userId.Value)
                    : null;

                var model = new DashboardViewModel
                {
                    CurrentUser = user,
                    Candidates = candidates,
                    UserVote = userVote,
                    HasVoted = electionActive && user.HasVoted,
                    ResultsPublished = election?.ResultsPublished ?? false,
                    ElectionActive = electionActive
                };

                return View(model);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

        // GET: Results - show public voting results when published
        public async Task<IActionResult> Results()
        {
            var election = await _context.Elections.FirstOrDefaultAsync();
            if (election == null || !election.ResultsPublished)
            {
                TempData["ErrorMessage"] = "Results are not published yet. Please check back later.";
                return RedirectToAction("Dashboard");
            }

            var candidates = await _candidateRepository.GetAllCandidatesAsync();
            var votes = await _voteRepository.GetAllVotesAsync();
            var totalVotes = votes.Count;

            ViewData["TotalVotes"] = totalVotes;
            return View(candidates.OrderByDescending(c => c.VoteCount).ToList());
        }

        // GET: Profile - show current user's profile and uploaded image
        public async Task<IActionResult> Profile()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login");

            var user = await _userRepository.GetUserByIdAsync(userId.Value);
            if (user == null)
                return RedirectToAction("Login");

            // Fix PhotoPath if it's incorrect
            bool needsUpdate = false;
            if (!string.IsNullOrEmpty(user.PhotoPath))
            {
                // Remove /wwwroot/ if present in the path
                if (user.PhotoPath.Contains("/wwwroot/uploads"))
                {
                    user.PhotoPath = user.PhotoPath.Replace("/wwwroot/uploads", "/uploads");
                    needsUpdate = true;
                }
                // Remove userroot if present
                else if (user.PhotoPath.Contains("userroot"))
                {
                    user.PhotoPath = $"/uploads/{user.UniqueId}/photo.png";
                    needsUpdate = true;
                }
            }
            // Fix missing PhotoPath - if user has UniqueId but no PhotoPath, try to find photo file
            else if (string.IsNullOrEmpty(user.PhotoPath) && !string.IsNullOrEmpty(user.UniqueId))
            {
                var uploadsRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                var userFolder = Path.Combine(uploadsRoot, user.UniqueId);
                var photoFile = Path.Combine(userFolder, "photo.png");
                
                if (System.IO.File.Exists(photoFile))
                {
                    user.PhotoPath = $"/uploads/{user.UniqueId}/photo.png";
                    needsUpdate = true;
                }
            }

            // Fix IdCardPath if it's incorrect
            if (!string.IsNullOrEmpty(user.IdCardPath))
            {
                // Remove /wwwroot/ if present in the path
                if (user.IdCardPath.Contains("/wwwroot/uploads"))
                {
                    user.IdCardPath = user.IdCardPath.Replace("/wwwroot/uploads", "/uploads");
                    needsUpdate = true;
                }
                // Remove userroot if present
                else if (user.IdCardPath.Contains("userroot"))
                {
                    user.IdCardPath = $"/uploads/{user.UniqueId}/idcard.png";
                    needsUpdate = true;
                }
            }

            if (needsUpdate)
            {
                await _userRepository.UpdateUserAsync(user);
                // Reload to ensure latest data is displayed
                user = await _userRepository.GetUserByIdAsync(userId.Value);
            }

            return View(user);
        }

        // GET: View ID Card
        public async Task<IActionResult> ViewIdCard()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login");

            var user = await _userRepository.GetUserByIdAsync(userId.Value);
            if (user == null)
                return RedirectToAction("Login");

            // Apply same PhotoPath fixes as Profile
            bool needsUpdate = false;
            if (!string.IsNullOrEmpty(user.PhotoPath))
            {
                if (user.PhotoPath.Contains("/wwwroot/uploads"))
                {
                    user.PhotoPath = user.PhotoPath.Replace("/wwwroot/uploads", "/uploads");
                    needsUpdate = true;
                }
                else if (user.PhotoPath.Contains("userroot"))
                {
                    user.PhotoPath = $"/uploads/{user.UniqueId}/idcard.png";
                    needsUpdate = true;
                }
            }
            else if (string.IsNullOrEmpty(user.PhotoPath) && !string.IsNullOrEmpty(user.UniqueId))
            {
                var uploadsRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                var userFolder = Path.Combine(uploadsRoot, user.UniqueId);
                var photoFile = Path.Combine(userFolder, "idcard.png");
                
                if (System.IO.File.Exists(photoFile))
                {
                    user.PhotoPath = $"/uploads/{user.UniqueId}/idcard.png";
                    needsUpdate = true;
                }
            }

            if (needsUpdate)
            {
                await _userRepository.UpdateUserAsync(user);
                user = await _userRepository.GetUserByIdAsync(userId.Value);
            }

            return View(user);
        }

        // GET: Upload ID Card
        public async Task<IActionResult> UploadIdCard()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login");

            var user = await _userRepository.GetUserByIdAsync(userId.Value);
            if (user == null) return RedirectToAction("Login");

            return View(user);
        }

        // POST: Upload ID Card
        [HttpPost]
        public async Task<IActionResult> UploadIdCard(IFormFile? idCardFile)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login");

            var user = await _userRepository.GetUserByIdAsync(userId.Value);
            if (user == null) return RedirectToAction("Login");

            if (idCardFile != null && idCardFile.Length > 0)
            {
                var userFolder = Path.Combine("wwwroot/uploads", user.UniqueId);
                Directory.CreateDirectory(userFolder);

                var idPath = await ImageHelper.SaveAsWebPAsync(idCardFile, userFolder, "idcard");
                if (!string.IsNullOrEmpty(idPath))
                {
                    user.IdCardPath = $"/uploads/{user.UniqueId}/idcard.png";
                    await _userRepository.UpdateUserAsync(user);
                    TempData["Success"] = "ID Card uploaded successfully!";
                    return RedirectToAction("Profile");
                }
            }

            TempData["Error"] = "Failed to upload ID Card. Please try again.";
            return View(user);
        }

        // GET: Request profile edit
        public async Task<IActionResult> RequestProfileEdit()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login");

            var user = await _userRepository.GetUserByIdAsync(userId.Value);
            if (user == null) return RedirectToAction("Login");

            // Prefill a simple viewmodel (reuse User for convenience in view)
            return View(user);
        }

        // POST: Submit profile edit request
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestProfileEdit(Microsoft.AspNetCore.Http.IFormFile photoFile, Microsoft.AspNetCore.Http.IFormFile idFile, string? fullName, string? phoneNumber, string? fatherName, string? motherName, string? permanentAddress, int? provinceId, int? districtId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login");

            var user = await _userRepository.GetUserByIdAsync(userId.Value);
            if (user == null) return RedirectToAction("Login");

            try
            {
                var uploadsRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                var folderName = user.UniqueId ?? ($"user_{user.Id}");
                var userFolder = Path.Combine(uploadsRoot, folderName);
                var timestamp = DateTime.Now.Ticks;

                string? photoRel = null;
                string? idRel = null;

                if (photoFile != null && photoFile.Length > 0)
                {
                    var photoPath = await ImageHelper.SaveAsWebPAsync(photoFile, userFolder, $"edit_{timestamp}_photo");
                    photoRel = "/" + photoPath.Replace(Directory.GetCurrentDirectory(), "").Replace('\\','/').TrimStart('/');
                }

                if (idFile != null && idFile.Length > 0)
                {
                    var idPath = await ImageHelper.SaveAsWebPAsync(idFile, userFolder, $"edit_{timestamp}_idcard");
                    idRel = "/" + idPath.Replace(Directory.GetCurrentDirectory(), "").Replace('\\','/').TrimStart('/');
                }

                var req = new Models.UserEditRequest
                {
                    UserId = user.Id,
                    FullName = fullName,
                    PhoneNumber = phoneNumber,
                    FatherName = fatherName,
                    MotherName = motherName,
                    PermanentAddress = permanentAddress,
                    ProvinceId = provinceId,
                    DistrictId = districtId,
                    PhotoPath = photoRel,
                    IdCardPath = idRel,
                    RequestedAt = DateTime.Now,
                    Status = "Pending"
                };

                _context.UserEditRequests.Add(req);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Your profile edit request has been submitted and will be reviewed by an admin.";
                return RedirectToAction("Profile");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("Profile");
            }
        }

        // POST: Cast Vote
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CastVote(int candidateId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login");

            try
            {
                var user = await _userRepository.GetUserByIdAsync(userId.Value);
                if (user == null)
                    return RedirectToAction("Login");

                if (user.HasVoted)
                {
                    TempData["ErrorMessage"] = "You have already voted!";
                    return RedirectToAction("Dashboard");
                }

                // Check if voting period is open
                var election = await _context.Elections.FirstOrDefaultAsync();
                if (election == null)
                {
                    TempData["ErrorMessage"] = "Election has not been scheduled yet by the administrator.";
                    return RedirectToAction("Dashboard");
                }

                if (!election.IsVotingOpen())
                {
                    var message = "Voting period is not open. ";
                    if (election.VotingStartDate.HasValue && election.VotingEndDate.HasValue)
                    {
                        message += $"Voting period: {election.VotingStartDate:yyyy-MM-dd HH:mm} to {election.VotingEndDate:yyyy-MM-dd HH:mm}";
                    }
                    else
                    {
                        message += "Please contact the administrator for the voting schedule.";
                    }
                    TempData["ErrorMessage"] = message;
                    return RedirectToAction("Dashboard");
                }

                var candidate = await _candidateRepository.GetCandidateByIdAsync(candidateId);
                if (candidate == null)
                {
                    TempData["ErrorMessage"] = "Candidate not found!";
                    return RedirectToAction("Dashboard");
                }

                // Create vote
                var vote = new Vote
                {
                    UserId = userId.Value,
                    CandidateId = candidateId,
                    VotedAt = DateTime.Now
                };

                await _voteRepository.AddVoteAsync(vote);

                // Update candidate vote count
                candidate.VoteCount++;
                await _candidateRepository.UpdateCandidateAsync(candidate);

                // Update user HasVoted flag
                user.HasVoted = true;
                await _userRepository.UpdateUserAsync(user);

                TempData["SuccessMessage"] = "Your vote has been recorded successfully!";
                return RedirectToAction("Dashboard");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("Dashboard");
            }
        }

        // GET: Apply for Candidate
        public async Task<IActionResult> ApplyCandidate()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login");

            return View(new CandidateApplyViewModel());
        }

        // POST: Apply for Candidate
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyCandidate(CandidateApplyViewModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login");

            if (!ModelState.IsValid)
            {
                var errorMessages = ModelState
                    .Where(x => x.Value.Errors.Count > 0)
                    .SelectMany(x => x.Value.Errors.Select(e => e.ErrorMessage))
                    .Where(msg => !string.IsNullOrEmpty(msg))
                    .Distinct();

                var fullError = "Please correct the highlighted fields and resubmit your candidate application.";
                if (errorMessages.Any())
                {
                    fullError += " Errors: " + string.Join(" ", errorMessages);
                }

                TempData["ErrorMessage"] = fullError;
                return View(model);
            }

            try
            {
                // Check if candidate registration period is open
                var election = await _context.Elections.FirstOrDefaultAsync();
                if (election == null)
                {
                    TempData["ErrorMessage"] = "Election has not been scheduled yet by the administrator.";
                    return RedirectToAction("Dashboard");
                }

                if (!election.IsCandidateRegistrationOpen())
                {
                    var message = "Candidate registration period is not open. ";
                    if (election.CandidateRegistrationStartDate.HasValue && election.CandidateRegistrationEndDate.HasValue)
                    {
                        message += $"Registration period: {election.CandidateRegistrationStartDate:yyyy-MM-dd HH:mm} to {election.CandidateRegistrationEndDate:yyyy-MM-dd HH:mm}";
                    }
                    else
                    {
                        message += "Please contact the administrator for the registration schedule.";
                    }
                    TempData["ErrorMessage"] = message;
                    return RedirectToAction("Dashboard");
                }

                // Check if user has already submitted a candidate request
                var existingRequests = await _candidateRequestRepository.GetByUserIdAsync(userId.Value);
                var pendingRequest = existingRequests.FirstOrDefault(r => r.Status == "Pending");
                
                if (pendingRequest != null)
                {
                    TempData["ErrorMessage"] = "You have already submitted a candidate application that is pending review.";
                    return RedirectToAction("Dashboard");
                }

                var candidateRequest = new CandidateRequest
                {
                    UserId = userId.Value,
                    Name = model.Name,
                    Bio = model.Bio,
                    Status = "Pending",
                    CreatedAt = DateTime.Now
                };

                // Save uploaded files to user's upload folder
                var user = await _userRepository.GetUserByIdAsync(userId.Value);
                var uploadsRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                var folderName = user?.UniqueId ?? ($"user_{userId.Value}");
                var userFolder = Path.Combine(uploadsRoot, folderName);

                if (model.PhotoFile != null && model.PhotoFile.Length > 0)
                {
                    var photoPath = await ImageHelper.SaveAsWebPAsync(model.PhotoFile, userFolder, "candidate_photo");
                    candidateRequest.PhotoUrl = $"/uploads/{folderName}/candidate_photo.png";
                }

                if (model.SymbolFile != null && model.SymbolFile.Length > 0)
                {
                    var symbolPath = await ImageHelper.SaveAsWebPAsync(model.SymbolFile, userFolder, "symbol");
                    // we can store symbol in PhotoUrl field or extend model; store as additional field in Bio for now
                    candidateRequest.PhotoUrl = candidateRequest.PhotoUrl ?? string.Empty;
                    candidateRequest.PhotoUrl += $"|symbol:/uploads/{folderName}/symbol.png";
                }

                await _candidateRequestRepository.AddAsync(candidateRequest);

                TempData["SuccessMessage"] = "Your candidacy application has been submitted successfully! It will be reviewed by the admin.";
                return RedirectToAction("Dashboard");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, $"An error occurred: {ex.Message}");
                return View(model);
            }
        }

        // GET: Logout
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            TempData["SuccessMessage"] = "You have been logged out successfully!";
            return RedirectToAction("Index");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        // POST: Verify face (basic stub) - accepts an uploaded image from webcam and compares hash to stored photo
        [HttpPost]
        public async Task<IActionResult> VerifyFace(Microsoft.AspNetCore.Http.IFormFile capture)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Json(new { verified = false, message = "Not logged in" });

            var user = await _userRepository.GetUserByIdAsync(userId.Value);
            if (user == null || string.IsNullOrEmpty(user.PhotoPath))
                return Json(new { verified = false, message = "No reference photo available" });

                try
                {
                    // Resolve stored photo absolute path
                    var storedPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", user.PhotoPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                    if (!System.IO.File.Exists(storedPath) || capture == null || capture.Length == 0)
                        return Json(new { verified = false, message = "Missing images" });

                    using var msCapture = new MemoryStream();
                    await capture.CopyToAsync(msCapture);
                    msCapture.Position = 0;

                    var captureHash = await ImageHelper.ComputeAverageHashAsync(msCapture);
                    var storedHash = user.PhotoHash ?? string.Empty;

                    var dist = ImageHelper.HammingDistance(captureHash, storedHash);
                    // threshold: allow up to 12 bits difference for aHash
                    var verified = dist <= 12;
                    return Json(new { verified, distance = dist, message = verified ? "Face matched" : "Face did not match" });
                }
            catch (Exception ex)
            {
                return Json(new { verified = false, message = ex.Message });
            }
        }
    }
}
