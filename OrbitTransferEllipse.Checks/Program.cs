using System.Globalization;
using System.Xml.Linq;
using OrbitTransferEllipse;

TransferCase[] cases =
[
    new(1, 2, 1, -2, 1.5, Math.Sqrt(2), 5.771474235728388, 0.154700538379252, 0.129756511996922, "0"),
    new(4, 1, -4, 1, 2.5, 2, 12.418235332245125, -0.183772233983162, -0.264911064067352, "1"),
];

try
{
    foreach (TransferCase example in cases)
    {
        CheckTransfer(example);
        Console.WriteLine($"PASS {example.DepartureRadius} → {example.ArrivalRadius}");
    }
}
catch (InvalidOperationException error)
{
    Console.Error.WriteLine($"FAIL {error.Message}");
    return 1;
}

return 0;

static void CheckTransfer(TransferCase example)
{
    HohmannTransfer transfer = HohmannTransfer.Calculate(example.DepartureRadius, example.ArrivalRadius, 1);

    Near("semimajor axis", example.SemiMajorAxis, transfer.SemiMajorAxis);
    Near("semiminor axis", example.SemiMinorAxis, transfer.SemiMinorAxis);
    Near("departure position", example.DepartureX, transfer.DepartureX);
    Near("arrival position", example.ArrivalX, transfer.ArrivalX);
    Near("departure radius", example.DepartureRadius, Math.Abs(transfer.DepartureX));
    Near("arrival radius", example.ArrivalRadius, Math.Abs(transfer.ArrivalX));
    Near("half-period", example.TransferTime, transfer.TransferTime);
    Near("departure speed change", example.DepartureDeltaV, transfer.DepartureDeltaV);
    Near("arrival speed change", example.ArrivalDeltaV, transfer.ArrivalDeltaV);

    // On the horizontal axis, an endpoint one semimajor axis from the ellipse
    // center is a vertex with a vertical tangent, as is the matching circle point.
    Near("departure ellipse vertex", example.SemiMajorAxis, Math.Abs(transfer.DepartureX - transfer.EllipseCenterX));
    Near("arrival ellipse vertex", example.SemiMajorAxis, Math.Abs(transfer.ArrivalX - transfer.EllipseCenterX));
    CheckSvg(example, transfer);
}

static void CheckSvg(TransferCase example, HohmannTransfer transfer)
{
    using var output = new MemoryStream();
    SvgDiagram.Write(output, transfer);
    Require(output.CanRead, "the renderer closed the caller's stream");
    output.Position = 0;

    XElement root = XDocument.Load(output).Root ?? throw new InvalidOperationException("Missing SVG root.");
    XNamespace svg = "http://www.w3.org/2000/svg";
    Require(root.Name == svg + "svg", "expected an SVG document");
    Require(root.Attribute("viewBox") is not null, "SVG has no viewBox");

    XElement body = Find(root, "central-body");
    XElement departureOrbit = Find(root, "departure-orbit");
    XElement arrivalOrbit = Find(root, "arrival-orbit");
    XElement departurePoint = Find(root, "departure-point");
    XElement arrivalPoint = Find(root, "arrival-point");
    XElement transferArc = Find(root, "transfer-arc");
    Require(transferArc.Name == svg + "path", "transfer arc should be an SVG path");

    double bodyX = AttributeNumber(body, "cx");
    double bodyY = AttributeNumber(body, "cy");
    double departureRadius = AttributeNumber(departureOrbit, "r");
    double arrivalRadius = AttributeNumber(arrivalOrbit, "r");
    double scale = Math.Max(departureRadius, arrivalRadius) / Math.Max(example.DepartureRadius, example.ArrivalRadius);
    Require(scale > 0 && double.IsFinite(scale), "SVG scale must be positive and finite");
    Near("rendered departure radius", example.DepartureRadius, departureRadius / scale, 1e-6);
    Near("rendered arrival radius", example.ArrivalRadius, arrivalRadius / scale, 1e-6);

    CheckPoint(departureOrbit, bodyX, bodyY);
    CheckPoint(arrivalOrbit, bodyX, bodyY);
    CheckPoint(departurePoint, bodyX + example.DepartureX * scale, bodyY);
    CheckPoint(arrivalPoint, bodyX + example.ArrivalX * scale, bodyY);

    string[] path = Attribute(transferArc, "d").Split([' ', ','], StringSplitOptions.RemoveEmptyEntries);
    Require(path.Length == 11 && path[0] == "M" && path[3] == "A", "expected a single elliptical SVG arc");
    Require(path[6] == "0" && path[7] == "0" && path[8] == example.Sweep, "wrong transfer arc orientation");
    Near("arc departure x", AttributeNumber(departurePoint, "cx"), Number(path[1]), 1e-6);
    Near("arc departure y", bodyY, Number(path[2]), 1e-6);
    Near("arc horizontal radius", example.SemiMajorAxis, Number(path[4]) / scale, 1e-6);
    Near("arc vertical radius", example.SemiMinorAxis, Number(path[5]) / scale, 1e-6);
    Near("arc arrival x", AttributeNumber(arrivalPoint, "cx"), Number(path[9]), 1e-6);
    Near("arc arrival y", bodyY, Number(path[10]), 1e-6);

    string[] arrow = Attribute(Find(root, "transfer-direction"), "points")
        .Split([' ', ','], StringSplitOptions.RemoveEmptyEntries);
    Require(arrow.Length == 6, "expected a triangular direction arrow");
    double arrowDirection = Number(arrow[0]) - (Number(arrow[2]) + Number(arrow[4])) / 2;
    Require(Math.Sign(arrowDirection) == Math.Sign(example.ArrivalX - example.DepartureX),
        "direction arrow should point toward arrival");

    Near("SVG half-period label", example.TransferTime, LabelNumber(root, "transfer-time"), 1e-6);
    Near("SVG departure label", example.DepartureDeltaV, LabelNumber(root, "departure-delta-v"), 1e-6);
    Near("SVG arrival label", example.ArrivalDeltaV, LabelNumber(root, "arrival-delta-v"), 1e-6);
}

static void CheckPoint(XElement element, double x, double y)
{
    Near($"{Attribute(element, "id")} x", x, AttributeNumber(element, "cx"), 1e-6);
    Near($"{Attribute(element, "id")} y", y, AttributeNumber(element, "cy"), 1e-6);
}

static XElement Find(XElement root, string id) =>
    root.Descendants().SingleOrDefault(element => (string?)element.Attribute("id") == id)
    ?? throw new InvalidOperationException($"Missing SVG element '{id}'.");

static string Attribute(XElement element, string name) =>
    (string?)element.Attribute(name) ?? throw new InvalidOperationException($"Missing SVG attribute '{name}'.");

static double AttributeNumber(XElement element, string name) => Number(Attribute(element, name));

static double LabelNumber(XElement root, string id)
{
    string[] words = Find(root, id).Value.Replace('−', '-').Split(' ', StringSplitOptions.RemoveEmptyEntries);
    foreach (string word in words)
    {
        if (double.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
        {
            return number;
        }
    }

    throw new InvalidOperationException($"SVG label '{id}' contains no number.");
}

static double Number(string value) => double.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);

static void Near(string name, double expected, double actual, double tolerance = 1e-9) =>
    Require(double.IsFinite(actual) && Math.Abs(expected - actual) <= tolerance,
        FormattableString.Invariant($"{name} expected {expected:G17}, got {actual:G17}"));

static void Require(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}

internal sealed record TransferCase(
    double DepartureRadius,
    double ArrivalRadius,
    double DepartureX,
    double ArrivalX,
    double SemiMajorAxis,
    double SemiMinorAxis,
    double TransferTime,
    double DepartureDeltaV,
    double ArrivalDeltaV,
    string Sweep);
