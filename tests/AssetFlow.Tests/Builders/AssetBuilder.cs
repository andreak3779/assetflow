// Tests/Builders/AssetBuilder.cs
using AssetFlow.Domain.Entities;

namespace AssetFlow.Tests.Builders;

public class AssetBuilder
{
   private string _tag = "AST-00001";
    private string _name = "Test Laptop";
    private Guid _categoryId = Guid.NewGuid();
    private Guid? _vendorId = null;

    public AssetBuilder WithTag(string tag) { _tag = tag; return this; }
    public AssetBuilder WithName(string name) { _name = name; return this; }
    public AssetBuilder InCategory(Guid id) { _categoryId = id; return this; }

    public Asset Build() =>
        Asset.Create(AssetTag.Create(_tag), _name, _categoryId, _vendorId);

    public Asset BuildAssigned()
    {
        var asset = Build();
        asset.AssignTo(Guid.NewGuid());
        return asset;
    }

    public Asset BuildRetired()
    {
        var asset = Build();
        asset.Retire();
        return asset;
    }
}