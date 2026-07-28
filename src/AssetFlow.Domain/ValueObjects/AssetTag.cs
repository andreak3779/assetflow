public record AssetTag
{
    public string Value { get; private set; }

    private AssetTag(string value)
    {
        Value = value;
    }

    public static AssetTag Create(string value)
    {
        if(string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Asset tag cannot be null or empty.");
        }
        if( !System.Text.RegularExpressions.Regex.IsMatch(value, @"^AST-\d{5}$"))
        {
            throw new ArgumentException("Invalid asset tag format. Expected format: AST-XXXXX where X is a digit.");
        }
        // Validation logic can be added here if needed
        return new AssetTag(value);
    }
    public override string ToString() => Value;
}
