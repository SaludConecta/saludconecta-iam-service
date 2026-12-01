using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SaludConecta.Iam.IntegrationTests.Infrastructure;

public static class ApiClientExtensions
{
    public const string DemoPassword = "Demo1234!";
    public const string AdminEmail = "admin@demo.saludconecta.pe";
    public const string ProfessionalEmail = "luis.mendoza@demo.saludconecta.pe";
    public const string PatientEmail = "rosa@demo.saludconecta.pe";

    public static async Task<string> GetServiceTokenAsync(this HttpClient client, string clientId = "consent-service", string secret = "local-consent-secret")
    {
        var response = await client.PostAsJsonAsync("/internal/v1/service-tokens", new { clientId, clientSecret = secret });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("accessToken").GetString()!;
    }

    public static HttpClient WithBearer(this HttpClient client, string token)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public static async Task<JsonElement> ReadJsonAsync(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();
}
