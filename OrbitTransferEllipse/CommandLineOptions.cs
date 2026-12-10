using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace OrbitTransferEllipse;

internal sealed record CommandLineOptions(
    double DepartureRadius,
    double ArrivalRadius,
    double GravitationalParameter,
    string OutputPath)
{
    public const string Usage = """
        Usage: OrbitTransferEllipse --from <radius> --to <radius> --mu <value> --output <path>

        Use positive, distinct radii and a positive gravitational parameter in consistent units.
        Use a decimal point for fractional values. Use --help to show this message.
        """;

    public static bool TryParse(
        string[] args,
        [NotNullWhen(true)] out CommandLineOptions? options,
        out string error)
    {
        options = null;
        var values = new Dictionary<string, string>(StringComparer.Ordinal);

        for (int index = 0; index < args.Length; index += 2)
        {
            string flag = args[index];
            if (flag is not ("--from" or "--to" or "--mu" or "--output"))
            {
                error = $"Unknown option '{flag}'.";
                return false;
            }

            if (index + 1 == args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
            {
                error = $"Missing value for {flag}.";
                return false;
            }

            if (!values.TryAdd(flag, args[index + 1]))
            {
                error = $"Option {flag} can be specified only once.";
                return false;
            }
        }

        if (!TryReadPositiveNumber(values, "--from", out double departureRadius, out error) ||
            !TryReadPositiveNumber(values, "--to", out double arrivalRadius, out error) ||
            !TryReadPositiveNumber(values, "--mu", out double gravitationalParameter, out error))
        {
            return false;
        }

        if (!values.TryGetValue("--output", out string? outputPath) || string.IsNullOrWhiteSpace(outputPath))
        {
            error = "Option --output requires a file path.";
            return false;
        }

        options = new CommandLineOptions(departureRadius, arrivalRadius, gravitationalParameter, outputPath);
        error = string.Empty;
        return true;
    }

    private static bool TryReadPositiveNumber(
        Dictionary<string, string> values,
        string flag,
        out double value,
        out string error)
    {
        if (!values.TryGetValue(flag, out string? text))
        {
            value = 0;
            error = $"Missing required option {flag}.";
            return false;
        }

        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ||
            !double.IsFinite(value) || value <= 0)
        {
            error = $"Option {flag} requires a finite positive number.";
            return false;
        }

        error = string.Empty;
        return true;
    }
}
