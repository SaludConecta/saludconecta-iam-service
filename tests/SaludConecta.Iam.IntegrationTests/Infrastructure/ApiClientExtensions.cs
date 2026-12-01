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

    public sealed record Tokens(string AccessToken, string RefreshToken, string Role);

    public static async Task<HttpResponseMessage> PostSignInAsync(this HttpClient client, string email, string password = DemoPassword) =>
        await client.PostAsJsonAsync("/api/v1/sessions", new { email, password });

    public static async Task<Tokens> SignInAsync(this HttpClient client, string email, string password = DemoPassword)
    {
        var response = await client.PostSignInAsync(email, password);
        response.EnsureSuccessStatusCode();
        var body = await response.ReadJsonAsync();
        return new Tokens(
            body.GetProperty("accessToken").GetString()!,
            body.GetProperty("refreshToken").GetString()!,
            body.GetProperty("role").GetString()!);
    }

    /// <summary>Registers a fresh patient (isolated from the seed) and returns its e-mail.</summary>
    public static async Task<string> RegisterPatientAsync(this HttpClient client, string password = DemoPassword)
    {
        var email = TestData.NewEmail("paciente");
        var response = await client.PostAsJsonAsync("/api/v1/patient-accounts", new
        {
            documentType = "DNI",
            documentNumber = TestData.NewDni(),
            firstNames = "Paciente",
            lastNames = "De Prueba",
            email,
            password,
        });
        response.EnsureSuccessStatusCode();
        return email;
    }

    public static HttpClient WithBearer(this HttpClient client, string token)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public static async Task<JsonElement> ReadJsonAsync(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();
}
