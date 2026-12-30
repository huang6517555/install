namespace Packager.Core.Parameters;

public sealed class ParameterValidationException(string message) : Exception(message)
{
}
