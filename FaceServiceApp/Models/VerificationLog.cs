namespace FaceServiceApp.Models
{
    public class VerificationLog
    {
        public int Id { get; set; }
        public string RequestId { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string SessionId { get; set; } = string.Empty;
        public string Provider { get; set; } = string.Empty;
        public bool IsLive { get; set; }
        public float Confidence { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
