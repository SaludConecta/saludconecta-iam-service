using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SaludConecta.Iam.IntegrationTests.Infrastructure;

namespace SaludConecta.Iam.IntegrationTests;

/// <summary>features/identity-access.feature · @US006</summary>
[Collection(IamApiCollection.Name)]
public sealed class ProfileTests(IamApiFactory factory)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private async Task<(HttpClient Client, string Email)> SignedInPatientAsync()
    {
        var client = factory.CreateClient();
        var email = await client.RegisterPatientAsync();
        client.WithBearer((await client.SignInAsync(email)).AccessToken);
        return (client, email);
    }

    [Fact]
    public async Task Should_RejectAndKeepPreviousEmail_When_NewEmailBelongsToAnotherAccount()
    {
        var (client, email) = await SignedInPatientAsync();

        var response = await client.PatchAsJsonAsync("/api/v1/me/contact", new { email = ApiClientExtensions.ProfessionalEmail }, Cancellation);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var profile = await (await client.GetAsync("/api/v1/me", Cancellation)).ReadJsonAsync();
        Assert.Equal(email, profile.GetProperty("email").GetString());
        client.Dispose();
    }

    [Fact]
    public async Task Should_UpdateContact_When_EmailIsFree()
    {
        var (client, _) = await SignedInPatientAsync();
        var newEmail = TestData.NewEmail("nuevo");

        var response = await client.PatchAsJsonAsync("/api/v1/me/contact", new { email = newEmail, phone = "912345678" }, Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var profile = await response.ReadJsonAsync();
        Assert.Equal(newEmail, profile.GetProperty("email").GetString());
        Assert.Equal("912345678", profile.GetProperty("phone").GetString());

        var cleared = await (await client.PatchAsJsonAsync("/api/v1/me/contact", new { phone = (string?)null }, Cancellation)).ReadJsonAsync();
        Assert.Equal(JsonValueKind.Null, cleared.GetProperty("phone").ValueKind);
        Assert.Equal(newEmail, cleared.GetProperty("email").GetString());
        client.Dispose();
    }

    [Fact]
    public async Task Should_ReturnPatientProfile_When_PatientRequestsMe()
    {
        using var client = factory.CreateClient();
        client.WithBearer((await client.SignInAsync(ApiClientExtensions.PatientEmail)).AccessToken);

        var profile = await (await client.GetAsync("/api/v1/me", Cancellation)).ReadJsonAsync();

        Assert.Equal("PATIENT", profile.GetProperty("role").GetString());
        Assert.Equal("Rosa", profile.GetProperty("firstNames").GetString());
        Assert.Equal("DNI", profile.GetProperty("documentType").GetString());
        Assert.Equal("70000001", profile.GetProperty("documentNumber").GetString());
        Assert.Equal("22222222-0000-0000-0000-000000000001", profile.GetProperty("patientId").GetString());
        Assert.Equal(JsonValueKind.Null, profile.GetProperty("establishment").ValueKind);
        Assert.Equal(JsonValueKind.Null, profile.GetProperty("profession").ValueKind);
    }

    [Fact]
    public async Task Should_ReturnEstablishmentAndProfession_When_ProfessionalRequestsMe()
    {
        using var client = factory.CreateClient();
        client.WithBearer((await client.SignInAsync(ApiClientExtensions.ProfessionalEmail)).AccessToken);

        var profile = await (await client.GetAsync("/api/v1/me", Cancellation)).ReadJsonAsync();

        Assert.Equal("PROFESSIONAL", profile.GetProperty("role").GetString());
        Assert.Equal("PHYSICIAN", profile.GetProperty("profession").GetString());
        Assert.Equal("C.S. Santa Rosa", profile.GetProperty("establishment").GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, profile.GetProperty("patientId").ValueKind);
    }

    [Fact]
    public async Task Should_Return403_When_ServiceTokenRequestsMe()
    {
        using var client = factory.CreateClient();
        client.WithBearer(await client.GetServiceTokenAsync());

        var response = await client.GetAsync("/api/v1/me", Cancellation);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Should_Return400_When_EmailIsMalformed()
    {
        var (client, _) = await SignedInPatientAsync();

        var response = await client.PatchAsJsonAsync("/api/v1/me/contact", new { email = "no-es-correo" }, Cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        client.Dispose();
    }
}
