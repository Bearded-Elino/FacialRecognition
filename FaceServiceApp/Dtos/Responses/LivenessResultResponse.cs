namespace FaceServiceApp.Dtos.Responses
{
    public class LivenessResultResponse
    {
        public bool IsLive { get; set; }
        public float Confidence { get; set; }
        public string Provider { get; set; } = string.Empty;
    }
}
