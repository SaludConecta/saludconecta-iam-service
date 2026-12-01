using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SaludConecta.Iam.IntegrationTests.Infrastructure;

namespace SaludConecta.Iam.IntegrationTests;

/// <summary>Internal API (US015, US027, US035): only service tokens.</summary>
[Collection(IamApiCollection.Name)]
public sealed class InternalEndpointsTests(IamApiFactory factory)
{
    private const string RosaPatientId = "22222222-0000-0000-0000-000000000001";
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private async Task<HttpClient> ServiceClientAsync()
    {
        var client = factory.CreateClient();
        client.WithBearer(await client.GetServiceTokenAsync());
        return client;
    }

    private async Task<string> AccountIdOfAsync(string email, string password = ApiClientExtensions.DemoPassword)
    {
        using var client = factory.CreateClient();
        client.WithBearer((await client.SignInAsync(email, password)).AccessToken);
        return (await (await client.GetAsync("/api/v1/me", Cancellation)).ReadJsonAsync()).GetProperty("accountId").GetString()!;
    }

    [Fact]
    public async Task Should_ResolvePatientWithAccountByDocument_When_ServiceAsks()
    {
        using var client = await ServiceClientAsync();

        var response = await client.GetAsync("/internal/v1/patient-accounts?documentType=DNI&documentNumber=70000001", Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.ReadJsonAsync();
        Assert.True(user.GetProperty("hasAccount").GetBoolean());
        Assert.Equal(RosaPatientId, user.GetProperty("patientId").GetString());
        Assert.Equal("Rosa Huamán", user.GetProperty("fullName").GetString());
        Assert.Equal("1974-03-15", user.GetProperty("birthDate").GetString());
    }

    [Fact]
    public async Task Should_ResolvePatientWithoutAccount_When_ServiceAsksByDocument()
    {
        var (patientId, dni) = await factory.AddPatientWithoutAccountAsync();
        using var client = await ServiceClientAsync();

        var response = await client.GetAsync($"/internal/v1/patient-accounts?documentType=DNI&documentNumber={dni}", Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.ReadJsonAsync();
        Assert.False(user.GetProperty("hasAccount").GetBoolean());
        Assert.Equal(patientId.ToString(), user.GetProperty("userId").GetString());
        Assert.Equal("PATIENT", user.GetProperty("role").GetString());

        var byId = await client.GetAsync($"/internal/v1/users/{patientId}", Cancellation);
        Assert.Equal(HttpStatusCode.OK, byId.StatusCode);
        var byIdUser = await byId.ReadJsonAsync();
        Assert.False(byIdUser.GetProperty("hasAccount").GetBoolean());
        Assert.Equal(patientId.ToString(), byIdUser.GetProperty("patientId").GetString());
        Assert.Equal("DNI", byIdUser.GetProperty("documentType").GetString());
        Assert.Equal(dni, byIdUser.GetProperty("documentNumber").GetString());
    }

    [Fact]
    public async Task Should_Return404_When_DocumentIsUnknown()
    {
        using var client = await ServiceClientAsync();

        var response = await client.GetAsync($"/internal/v1/patient-accounts?documentType=DNI&documentNumber={TestData.NewDni()}", Cancellation);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Should_ResolvePatientWithAccount_When_ServiceRequestsUserByPatientId()
    {
        var accountId = await AccountIdOfAsync(ApiClientExtensions.PatientEmail);
        using var client = await ServiceClientAsync();

        var response = await client.GetAsync($"/internal/v1/users/{RosaPatientId}", Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.ReadJsonAsync();
        Assert.Equal(accountId, user.GetProperty("userId").GetString());
        Assert.NotEqual(RosaPatientId, accountId);
        Assert.Equal("PATIENT", user.GetProperty("role").GetString());
        Assert.Equal(RosaPatientId, user.GetProperty("patientId").GetString());
        Assert.Equal("DNI", user.GetProperty("documentType").GetString());
        Assert.Equal("70000001", user.GetProperty("documentNumber").GetString());
        Assert.True(user.GetProperty("hasAccount").GetBoolean());
    }

    [Fact]
    public async Task Should_ReturnProfessionalWithoutDocument_When_ServiceRequestsUser()
    {
        var accountId = await AccountIdOfAsync(ApiClientExtensions.ProfessionalEmail);
        using var client = await ServiceClientAsync();

        var user = await (await client.GetAsync($"/internal/v1/users/{accountId}", Cancellation)).ReadJsonAsync();

        Assert.Equal("PROFESSIONAL", user.GetProperty("role").GetString());
        Assert.Equal("Luis Mendoza", user.GetProperty("fullName").GetString());
        Assert.Equal("C.S. Santa Rosa", user.GetProperty("establishment").GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, user.GetProperty("documentNumber").ValueKind);
        Assert.Equal("ACTIVE", user.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Should_Return404_When_UserIsUnknown()
    {
        using var client = await ServiceClientAsync();

        var response = await client.GetAsync($"/internal/v1/users/{Guid.NewGuid()}", Cancellation);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Should_DenyInternalApi_When_CallerUsesAnEndUserToken()
    {
        using var client = factory.CreateClient();
        client.WithBearer((await client.SignInAsync(ApiClientExtensions.AdminEmail)).AccessToken);

        var response = await client.GetAsync("/internal/v1/patient-accounts?documentType=DNI&documentNumber=70000001", Cancellation);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Should_Return401_When_InternalApiIsCalledWithoutToken()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"/internal/v1/users/{Guid.NewGuid()}", Cancellation);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Should_VerifyCredentialsAndLockAfterThreeFailures_When_ReauthenticatingForEmergency()
    {
        using var anonymous = factory.CreateClient();
        var email = await anonymous.RegisterPatientAsync();
        var accountId = await AccountIdOfAsync(email);
        using var client = await ServiceClientAsync();

        async Task<HttpResponseMessage> VerifyAsync(string password) =>
            await client.PostAsJsonAsync("/internal/v1/credentials/verify", new { accountId, password }, Cancellation);

        Assert.True((await (await VerifyAsync(ApiClientExtensions.DemoPassword)).ReadJsonAsync()).GetProperty("valid").GetBoolean());
        Assert.False((await (await VerifyAsync("mala-1")).ReadJsonAsync()).GetProperty("valid").GetBoolean());
        Assert.False((await (await VerifyAsync("mala-2")).ReadJsonAsync()).GetProperty("valid").GetBoolean());
        Assert.Equal(HttpStatusCode.Locked, (await VerifyAsync("mala-3")).StatusCode);
        Assert.Equal(HttpStatusCode.Locked, (await anonymous.PostSignInAsync(email)).StatusCode);
    }
}
