using FaceServiceApp.Dtos.Requests;
using FaceServiceApp.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FaceServiceApp.Controllers
{
    [ApiController]
    [Route("api/liveness")]
    public class LivenessController : ControllerBase
    {
        private readonly ILivenessProvider _provider;

        public LivenessController(
            ILivenessProvider provider)
        {
            _provider = provider;
        }

        [HttpPost("session")]
        public async Task<IActionResult>
            CreateSession()
        {
            var result =
                await _provider
                    .CreateSessionAsync();

            return Ok(result);
        }

        [HttpPost("verify")]
        public async Task<IActionResult>
            Verify(
                [FromBody]
            LivenessVerificationRequest request)
        {
            var result =
                await _provider
                    .VerifyAsync(request);

            return Ok(result);
        }

        [HttpGet("result/{sessionId}")]
        public async Task<IActionResult> GetResult(string sessionId)
        {
            var result = await _provider.VerifyAsync(
                new LivenessVerificationRequest
                {
                    SessionId = sessionId
                });

            return Ok(result);
        }

        [HttpPost("compare")]
        public async Task<IActionResult> Compare(
            [FromForm] FaceComparisonRequest request)
        {
            var result = await _provider.CompareFacesAsync(request);
            return Ok(result);
        }
    }
}
