using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace KULSHI.Services
{
    public class PayPalService
    {
        private readonly IConfiguration _config;
        private readonly HttpClient _httpClient;

        public PayPalService(IConfiguration config, IHttpClientFactory factory)
        {
            _config = config;
            _httpClient = factory.CreateClient();
        }

        private async Task<string> GetAccessToken()
        {
            var clientId = _config["PayPal:ClientId"];
            var secret = _config["PayPal:Secret"];
            var baseUrl = _config["PayPal:BaseUrl"];

            var authToken = Convert.ToBase64String(
                Encoding.UTF8.GetBytes($"{clientId}:{secret}")
            );

            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Basic", authToken);

            var response = await _httpClient.PostAsync(
                $"{baseUrl}/v1/oauth2/token",
                new StringContent("grant_type=client_credentials",
                Encoding.UTF8,
                "application/x-www-form-urlencoded")
            );

            var json = await response.Content.ReadAsStringAsync();
            var data = JsonSerializer.Deserialize<JsonElement>(json);

            return data.GetProperty("access_token").GetString();
        }

        public async Task<string> CreateOrder(decimal amount)
        {
            var token = await GetAccessToken();
            var baseUrl = _config["PayPal:BaseUrl"];

            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var order = new
            {
                intent = "CAPTURE",
                purchase_units = new[]
                {
                    new
                    {
                        amount = new
                        {
                            currency_code = "USD",
                            value = amount.ToString("F2")
                        }
                    }
                },
                application_context = new
                {
                    return_url = "https://localhost:7187/Payment/Success",
                    cancel_url = "https://localhost:7187/Payment/Cancel"
                }
            };

            var content = new StringContent(
                JsonSerializer.Serialize(order),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _httpClient.PostAsync(
                $"{baseUrl}/v2/checkout/orders",
                content
            );

            var json = await response.Content.ReadAsStringAsync();
            var data = JsonSerializer.Deserialize<JsonElement>(json);

            return data.GetProperty("links")[1]
                .GetProperty("href").GetString();
        }

        public async Task CaptureOrder(string orderId)
        {
            var token = await GetAccessToken();
            var baseUrl = _config["PayPal:BaseUrl"];

            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            await _httpClient.PostAsync(
                $"{baseUrl}/v2/checkout/orders/{orderId}/capture",
                null
            );
        }
    }
}