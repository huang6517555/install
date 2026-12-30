namespace Packager.Core.Parameters;

public static class ParameterValueNormalizer
{
    public static object? Normalize(ParameterMetadata metadata, object? value)
    {
        if (metadata.ControlType == "password") return value?.ToString();
        if (metadata.ControlType == "number")
        {
            if (value is decimal decimalValue) return decimalValue;
            if (decimal.TryParse(value?.ToString(), out var parsed)) return parsed;
            return null;
        }

        return value?.ToString() ?? metadata.NormalizedDefaultValue;
    }
}
