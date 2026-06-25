using Polly;
using Polly.Retry;
using System.Text;
using System.Text.Json;

namespace FaceServiceApp.Services.Transport
{
    public class HttpTransport : IHttpTransport
    {
        private readonly IHttpClientFactory _httpFactory;
        private readonly ILogger<HttpTransport> _logger;
        private readonly AsyncRetryPolicy<HttpResponseMessage> _retryPolicy;
        private const int MaxRetries = 3;

        public HttpTransport(
            IHttpClientFactory httpFactory,
            ILogger<HttpTransport> logger)
        {
            _httpFactory = httpFactory;
            _logger = logger;

            _retryPolicy = Policy<HttpResponseMessage>
                .Handle<HttpRequestException>()
                .Or<TimeoutException>()
                .WaitAndRetryAsync(
                    MaxRetries,
                    retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                    onRetry: (outcome, timeSpan, retryCount, context) =>
                    {
                        var ex = outcome.Exception;
                        if (ex != null)
                        {
                            _logger.LogWarning(ex,
                                "Attempt {RetryCount} failed with {ExceptionType}. Waiting {Delay}s before retry.",
                                retryCount, ex.GetType().Name, timeSpan.TotalSeconds);
                        }
                        else
                        {
                            _logger.LogWarning(
                                "Attempt {RetryCount} returned {StatusCode}. Waiting {Delay}s before retry.",
                                retryCount, outcome.Result?.StatusCode, timeSpan.TotalSeconds);
                        }
                    });
        }

        public async Task<TResponse> GetAsync<TResponse>(
            string endpoint,
            Dictionary<string, string>? headers = null)
        {
            using var client = CreateClient(headers);
            var response = await _retryPolicy.ExecuteAsync(async () =>
            {
                _logger.LogInformation("Sending GET request to {Endpoint}", endpoint);
                return await client.GetAsync(endpoint);
            });
            return await HandleResponseAsync<TResponse>(response, endpoint, "GET");
        }

        public async Task<TResponse> PostAsync<TRequest, TResponse>(
            string endpoint,
            TRequest payload,
            Dictionary<string, string>? headers = null)
        {
            using var client = CreateClient(headers);
            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _retryPolicy.ExecuteAsync(async () =>
            {
                _logger.LogInformation(
                    "Sending POST request to {Endpoint} | Payload: {Payload}",
                    endpoint, json);
                return await client.PostAsync(endpoint, content);
            });
            return await HandleResponseAsync<TResponse>(response, endpoint, "POST");
        }

        private HttpClient CreateClient(Dictionary<string, string>? headers)
        {
            var client = _httpFactory.CreateClient("FaceServiceClient");
            if (headers != null)
            {
                foreach (var header in headers)
                    client.DefaultRequestHeaders.TryAddWithoutValidation(
                        header.Key, header.Value);
            }
            return client;
        }

        private async Task<TResponse> HandleResponseAsync<TResponse>(
            HttpResponseMessage response,
            string endpoint,
            string method)
        {
            var content = await response.Content.ReadAsStringAsync();

            _logger.LogInformation(
                "{Method} response from {Endpoint}: Status={StatusCode} | Body={Content}",
                method, endpoint, response.StatusCode, content);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Request failed: {StatusCode} {Reason} | Response: {Content}",
                    (int)response.StatusCode, response.ReasonPhrase, content);

                throw new HttpRequestException(
                    $"Request to {endpoint} failed with {response.StatusCode}: {content}");
            }

            try
            {
                return JsonSerializer.Deserialize<TResponse>(content)
                    ?? throw new InvalidOperationException(
                        "Response was null after deserialization");
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex,
                    "Failed to deserialize response from {Endpoint}: {Content}",
                    endpoint, content);
                throw new InvalidOperationException("Failed to deserialize response", ex);
            }
        }
    }
}
