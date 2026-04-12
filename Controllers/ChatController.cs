using E_Voting.Data.Repositories;
using E_Voting.Models;
using Microsoft.AspNetCore.Mvc;

namespace E_Voting.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChatController : ControllerBase
    {
        private readonly IQuestionAnswerRepository _qaRepository;
        private readonly IUserRepository _userRepository;

        public ChatController(IQuestionAnswerRepository qaRepository, IUserRepository userRepository)
        {
            _qaRepository = qaRepository;
            _userRepository = userRepository;
        }

        [HttpGet("suggestions")]
        public async Task<IActionResult> GetSuggestions()
        {
            var suggestions = await _qaRepository.GetActiveScheduledAsync();
            var questions = suggestions.Select(qa => qa.Question).ToList();
            return Ok(questions);
        }

        [HttpPost("message")]
        public async Task<IActionResult> SendMessage([FromBody] ChatMessageRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Message))
            {
                return BadRequest("Message cannot be empty");
            }

            var qa = await _qaRepository.GetByQuestionAsync(request.Message.Trim());
            if (qa != null)
            {
                return Ok(new { answer = qa.Answer });
            }
            else
            {
                return Ok(new { answer = "I'm sorry, I don't have an answer for that question. Please try one of the suggested questions or contact support." });
            }
        }

        public class ChatMessageRequest
        {
            public string Message { get; set; }
        }
    }
}