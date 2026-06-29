using FaceServiceApp.Dtos.Requests;
using FaceServiceApp.Dtos.Responses;
using LivenessSessionResponse = FaceServiceApp.Dtos.Responses.LivenessSessionResponse;

namespace FaceServiceApp.Interfaces
{
    public interface ILivenessProvider
    {
        Task<LivenessSessionResponse> CreateSessionAsync();

        Task<LivenessResultResponse> VerifyAsync(
            LivenessVerificationRequest request);
        Task<FaceComparisonResponse> CompareFacesAsync(FaceComparisonRequest request);

    }
}
