namespace FaceServiceApp.Models
{
    public class AuditLog
    {
        public int Id { get; set; }
        public string RequestId { get; set; } = string.Empty;
        public string RequestPath { get; set; } = string.Empty;
        public string RequestMethod { get; set; } = string.Empty;
        public string RequestPayload { get; set; } = string.Empty;
        public string ResponsePayload { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public long ExecutionTimeMs { get; set; }
        public string? Exception { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
