namespace FaceServiceApp.Dtos.Responses
{
    public class FaceComparisonResponse
    {
        public bool IsMatch { get; set; }
        public float Confidence { get; set; }
        public string Provider { get; set; } = string.Empty;
    }
}
