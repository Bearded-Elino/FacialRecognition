namespace FaceServiceApp.Services.Transport
{
    public interface IHttpTransport
    {
        Task<TResponse> GetAsync<TResponse>(
            string endpoint,
            Dictionary<string, string>? headers = null);

        Task<TResponse> PostAsync<TRequest, TResponse>(
            string endpoint,
            TRequest payload,
            Dictionary<string, string>? headers = null);
    }
}
