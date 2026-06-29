using Azure.AI.Vision.Face;
using FaceServiceApp.Dtos.Requests;
using FaceServiceApp.Dtos.Responses;
using FaceServiceApp.Interfaces;

namespace FaceServiceApp.Services.Azure
{
    public class AzureLivenessProvider : ILivenessProvider
    {
        private readonly FaceSessionClient _sessionClient;

        public AzureLivenessProvider(
            FaceSessionClient sessionClient)
        {
            _sessionClient = sessionClient;
        }

        public Task<FaceComparisonResponse> CompareFacesAsync(FaceComparisonRequest request)
        {
            throw new NotImplementedException();
        }

        public async Task<LivenessSessionResponse>
            CreateSessionAsync()
        {
            var response =
                await _sessionClient
                    .CreateLivenessSessionAsync(
                        new CreateLivenessSessionContent(
                            LivenessOperationMode.Passive)
                        {
                            DeviceCorrelationId =
                                Guid.NewGuid().ToString(),
                            SendResultsToClient = false
                        });

            return new LivenessSessionResponse
            {
                SessionId = response.Value.SessionId,
                Token = response.Value.AuthToken
            };
        }

        public async Task<LivenessResultResponse>
            VerifyAsync(
                LivenessVerificationRequest request)
        {
            var result =
                await _sessionClient
                    .GetLivenessSessionResultAsync(
                        request.SessionId);

            var body =
                result.Value.Result?.Response.Body;

            return new LivenessResultResponse
            {
                IsLive =
                    body?.LivenessDecision ==
                    FaceLivenessDecision.RealFace,

                Confidence =
                    body?.VerifyResult?.MatchConfidence ?? 0,

                Provider = "Azure"
            };
        }
    }
}
