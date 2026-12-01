using System.Text.Json.Serialization;

namespace SaludConecta.Iam.Interfaces.Resources.Profile;

/// <summary>UpdateContactRequest (contract). Tracks whether "phone" was sent, so an explicit null clears it.</summary>
public sealed class UpdateContactRequestResource
{
    private string? _phone;

    public string? Email { get; init; }

    public string? Phone
    {
        get => _phone;
        init
        {
            _phone = value;
            PhoneSpecified = true;
        }
    }

    [JsonIgnore]
    public bool PhoneSpecified { get; private init; }
}
