using System.Net;
using System.Net.Http.Json;
using SaludConecta.Iam.IntegrationTests.Infrastructure;

namespace SaludConecta.Iam.IntegrationTests;

/// <summary>features/identity-access.feature · @US004</summary>
[Collection(IamApiCollection.Name)]
public sealed class ProfessionalRegistrationTests(IamApiFactory factory)
{
    private const string HospitalRegional = "11111111-0000-0000-0000-000000000002";
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    internal static object Request(string? document = null, string? email = null) => new
    {
        documentType = "DNI",
        documentNumber = document ?? TestData.NewDni(),
        firstNames = "Carla",
        lastNames = "Ríos",
        email = email ?? TestData.NewEmail("profesional"),
        profession = "NURSE",
        establishmentId = HospitalRegional,
        temporaryPassword = "Temporal123!",
    };

    [Fact]
    public async Task Should_CreateProfessionalLinkedToEstablishment_When_AdminRegistersIt()
    {
        await using var events = await EventCapture.StartAsync(factory);
        using var client = factory.CreateClient();
        client.WithBearer((await client.SignInAsync(ApiClientExtensions.AdminEmail)).AccessToken);
        var email = TestData.NewEmail("enfermera");

        var response = await client.PostAsJsonAsync("/api/v1/professional-accounts", Request(email: email), Cancellation);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.ReadJsonAsync();
        var accountId = created.GetProperty("accountId").GetString();
        Assert.Equal(System.Text.Json.JsonValueKind.Null, created.GetProperty("patientId").ValueKind);

        using var professional = factory.CreateClient();
        var tokens = await professional.SignInAsync(email, "Temporal123!");
        Assert.Equal("PROFESSIONAL", tokens.Role);

        var envelope = await events.WaitForAsync("ProfessionalRegisteredEvent", payload => payload.GetProperty("accountId").GetString() == accountId);
        Assert.Equal(HospitalRegional, envelope.GetProperty("payload").GetProperty("establishmentId").GetString());
    }

    [Fact]
    public async Task Should_RejectForLackOfPermission_When_ProfessionalTriesToRegisterStaff()
    {
        using var client = factory.CreateClient();
        client.WithBearer((await client.SignInAsync(ApiClientExtensions.ProfessionalEmail)).AccessToken);

        var response = await client.PostAsJsonAsync("/api/v1/professional-accounts", Request(), Cancellation);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Should_Return401_When_RegisteringWithoutToken()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/professional-accounts", Request(), Cancellation);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Should_RejectAsConflict_When_DocumentAlreadyBelongsToAnotherAccount()
    {
        using var client = factory.CreateClient();
        client.WithBearer((await client.SignInAsync(ApiClientExtensions.AdminEmail)).AccessToken);

        var response = await client.PostAsJsonAsync("/api/v1/professional-accounts", Request(document: "40000002"), Cancellation);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Should_FindRegisteredProfessional_When_AdminFiltersByDocument()
    {
        using var client = factory.CreateClient();
        client.WithBearer((await client.SignInAsync(ApiClientExtensions.AdminEmail)).AccessToken);
        var document = TestData.NewDni();
        await client.PostAsJsonAsync("/api/v1/professional-accounts", Request(document: document), Cancellation);

        var response = await client.GetAsync($"/api/v1/professional-accounts?document={document}&profession=NURSE&status=ACTIVE", Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.ReadJsonAsync();
        Assert.Equal(1, page.GetProperty("total").GetInt32());
        var item = page.GetProperty("items")[0];
        Assert.Equal(document, item.GetProperty("documentNumber").GetString());
        Assert.Equal("Carla Ríos", item.GetProperty("fullName").GetString());
        Assert.Equal("Hospital Regional", item.GetProperty("establishment").GetProperty("name").GetString());
        Assert.Equal("ACTIVE", item.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Should_Return400_When_TemporaryPasswordIsMissing()
    {
        using var client = factory.CreateClient();
        client.WithBearer((await client.SignInAsync(ApiClientExtensions.AdminEmail)).AccessToken);

        var response = await client.PostAsJsonAsync("/api/v1/professional-accounts", new
        {
            documentType = "DNI",
            documentNumber = TestData.NewDni(),
            firstNames = "Carla",
            lastNames = "Ríos",
            email = TestData.NewEmail("sinclave"),
            profession = "NURSE",
            establishmentId = HospitalRegional,
        }, Cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.ReadJsonAsync()).GetProperty("errors");
        Assert.Equal("Ingrese la contraseña temporal", errors.GetProperty("temporaryPassword")[0].GetString());
    }

    [Fact]
    public async Task Should_ListEstablishments_When_ProfessionalRequestsThem()
    {
        using var client = factory.CreateClient();
        client.WithBearer((await client.SignInAsync(ApiClientExtensions.ProfessionalEmail)).AccessToken);

        var response = await client.GetAsync("/api/v1/establishments", Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var establishments = await response.ReadJsonAsync();
        Assert.Equal(10, establishments.GetArrayLength());
        Assert.Contains(establishments.EnumerateArray(), e => e.GetProperty("name").GetString() == "C.S. Santa Rosa" && e.GetProperty("level").GetString() == "I-3");
    }

    [Fact]
    public async Task Should_DenyEstablishments_When_PatientRequestsThem()
    {
        using var client = factory.CreateClient();
        client.WithBearer((await client.SignInAsync(ApiClientExtensions.PatientEmail)).AccessToken);

        var response = await client.GetAsync("/api/v1/establishments", Cancellation);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
