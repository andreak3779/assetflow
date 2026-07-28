// Tests/Builders/VendorBuilder.cs
using AssetFlow.Domain.Entities;

namespace AssetFlow.Tests.Builders;

public class VendorBuilder
{
    private string _name = "Dell Technologies";
    private string _contactEmail = "sales@dell.example.com";
    private string _phone = "+1-800-DELL-123";

    public VendorBuilder WithName(string name) { _name = name; return this; }
    public VendorBuilder WithContactEmail(string contactEmail) { _contactEmail = contactEmail; return this; }
    public VendorBuilder WithPhone(string phone) { _phone = phone; return this; }

    public Vendor Build() =>
        Vendor.Create(_name, _contactEmail, _phone);
}
