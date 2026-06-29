namespace FaceServiceApp.Dtos.Requests
{
    public class FaceComparisonRequest
    {
        public IFormFile ReferenceImage { get; set; } = null!;
        public IFormFile LiveImage { get; set; } = null!;
    }
}
