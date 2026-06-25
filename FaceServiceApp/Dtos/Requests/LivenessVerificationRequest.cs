namespace FaceServiceApp.Dtos.Requests
{
    public class LivenessVerificationRequest
    {
        public string SessionId { get; set; } = string.Empty;
        public string RequestBlob { get; set; } = string.Empty;
    }
}
