using FaceServiceApp.Dtos.Requests;
using FaceServiceApp.Dtos.Responses;
using FaceServiceApp.Interfaces;

namespace FaceServiceApp.Services.FaceTek
{
    public class FaceTecLivenessProvider : ILivenessProvider
    {
        private readonly HttpClient _httpClient;

        public FaceTecLivenessProvider(
            HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public Task<FaceComparisonResponse> CompareFacesAsync(FaceComparisonRequest request)
        {
            throw new NotImplementedException();
        }

        public Task<LivenessSessionResponse>
            CreateSessionAsync()
        {
            return Task.FromResult(
                new LivenessSessionResponse
                {
                    SessionId = Guid.NewGuid().ToString(),
                    Token = string.Empty
                });
        }

        public async Task<LivenessResultResponse>
            VerifyAsync(
                LivenessVerificationRequest request)
        {
            // TODO:
            // Replace with actual FaceTec API call

            await Task.CompletedTask;

            return new LivenessResultResponse
            {
                IsLive = true,
                Confidence = 100,
                Provider = "FaceTec"
            };
        }
    }
}
