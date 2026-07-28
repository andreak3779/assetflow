using AssetFlow.Domain.Entities;

namespace AssetFlow.Tests.Builders;

public class CategoryBuilder
{
    private string _name = "Laptop";
    private string _description = "Portable computing devices";

    public CategoryBuilder WithName(string name) { _name = name; return this; }
    public CategoryBuilder WithDescription(string description) { _description = description; return this; }

    public Category Build() =>
        Category.Create(_name, _description);

    public Category BuildDeactivated()
    {
        var c = Build();
        c.Deactivate();
        return c;
    }
}