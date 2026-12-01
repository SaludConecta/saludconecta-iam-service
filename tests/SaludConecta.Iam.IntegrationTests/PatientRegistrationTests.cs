using System.Net;
using System.Net.Http.Json;
using SaludConecta.Iam.IntegrationTests.Infrastructure;

namespace SaludConecta.Iam.IntegrationTests;

/// <summary>features/identity-access.feature · @US001</summary>
[Collection(IamApiCollection.Name)]
public sealed class PatientRegistrationTests(IamApiFactory factory)
{
    private static object Request(string document, string email, string documentType = "DNI") => new
    {
        documentType,
        documentNumber = document,
        firstNames = "Paciente",
        lastNames = "De Prueba",
        email,
        phone = "987654321",
        password = "Segura123!",
    };

    [Fact]
    public async Task Should_CreatePatientAccountAndPublishEvent_When_RegistrationIsValid()
    {
        await using var events = await EventCapture.StartAsync(factory);
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/patient-accounts", Request(TestData.NewDni(), TestData.NewEmail("paciente")), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.ReadJsonAsync();
        var accountId = body.GetProperty("accountId").GetString();
        var patientId = body.GetProperty("patientId").GetString();
        Assert.True(Guid.TryParse(accountId, out _));
        Assert.True(Guid.TryParse(patientId, out _));

        var envelope = await events.WaitForAsync("PatientRegisteredEvent", payload => payload.GetProperty("accountId").GetString() == accountId);
        Assert.Equal(patientId, envelope.GetProperty("payload").GetProperty("patientId").GetString());
        Assert.Equal("iam-service", envelope.GetProperty("producer").GetString());
        Assert.Equal(1, envelope.GetProperty("version").GetInt32());
        Assert.False(envelope.GetProperty("payload").TryGetProperty("documentNumber", out _));
    }

    [Fact]
    public async Task Should_RejectAsConflict_When_DniIsAlreadyRegistered()
    {
        using var client = factory.CreateClient();

        // 70000001 belongs to the seeded patient Rosa.
        var response = await client.PostAsJsonAsync(
            "/api/v1/patient-accounts", Request("70000001", TestData.NewEmail("otro")), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.ReadJsonAsync();
        Assert.Equal("El documento ya está registrado.", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Should_RejectAsConflict_When_EmailIsAlreadyRegistered()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/patient-accounts", Request(TestData.NewDni(), ApiClientExtensions.PatientEmail.ToUpperInvariant()), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Should_RejectWithDniMessage_When_DniFormatIsInvalid()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/patient-accounts", Request("12345", TestData.NewEmail()), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadJsonAsync();
        Assert.Equal("Ingrese los 8 dígitos de su DNI", problem.GetProperty("errors").GetProperty("documentNumber")[0].GetString());
    }

    [Fact]
    public async Task Should_Reject_When_RegistrationIsIncomplete()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/patient-accounts", new { documentType = "DNI", documentNumber = TestData.NewDni() }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.ReadJsonAsync()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("email", out _));
        Assert.True(errors.TryGetProperty("password", out _));
        Assert.True(errors.TryGetProperty("firstNames", out _));
    }

    [Fact]
    public async Task Should_ReuseKnownPatientId_When_PatientWithoutAccountRegisters()
    {
        var (knownPatientId, dni) = await factory.AddPatientWithoutAccountAsync();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/patient-accounts", Request(dni, TestData.NewEmail("conocido")), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(knownPatientId.ToString(), (await response.ReadJsonAsync()).GetProperty("patientId").GetString());
    }
}
