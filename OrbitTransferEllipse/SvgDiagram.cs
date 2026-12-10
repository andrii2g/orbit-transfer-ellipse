using System.Globalization;
using System.Xml;

namespace OrbitTransferEllipse;

internal static class SvgDiagram
{
    private const string Namespace = "http://www.w3.org/2000/svg";
    private const int Width = 960;
    private const int Height = 700;
    private const double FocusX = 480;
    private const double FocusY = 392;
    private const double OuterOrbitRadius = 202;

    private const string Styles = """
        text { font-family: system-ui, sans-serif; fill: #172c38; }
        .background { fill: #fbfcfd; }
        .title { font-size: 32px; font-weight: 700; }
        .detail { fill: #526371; font-size: 14px; }
        .caption { fill: #526371; font-size: 13px; }
        .time-box { fill: #fff5ec; stroke: #f0d7c5; }
        .time { fill: #963a25; font-size: 21px; font-weight: 700; }
        .rule { stroke: #dce4e9; stroke-width: 1; }
        .axis { stroke: #d9e1e6; stroke-width: 1; stroke-dasharray: 3 5; }
        .leader { stroke: #71808a; stroke-width: 1; stroke-dasharray: 2 4; }
        .departure { fill: none; stroke: #087975; stroke-width: 2.4; }
        .arrival { fill: none; stroke: #405b9e; stroke-width: 2.4; stroke-dasharray: 7 5; }
        .transfer { fill: none; stroke: #ae452d; stroke-width: 3.6; stroke-linecap: round; }
        .direction { fill: #ae452d; }
        .focus { fill: #172c38; stroke: #fbfcfd; stroke-width: 2; }
        .tangency { fill: #fbfcfd; stroke: #ae452d; stroke-width: 3; }
        .burn-title { font-size: 16px; font-weight: 650; }
        .burn-value { fill: #963a25; font-size: 17px; font-weight: 700; }
        .legend { font-size: 14px; }
        """;

    public static void Write(Stream output, HohmannTransfer transfer)
    {
        using var writer = XmlWriter.Create(output, new XmlWriterSettings { Indent = true });
        writer.WriteStartDocument();
        writer.WriteStartElement("svg", Namespace);
        writer.WriteAttributeString("viewBox", FormattableString.Invariant($"0 0 {Width} {Height}"));
        writer.WriteAttributeString("role", "img");
        writer.WriteAttributeString("aria-labelledby", "diagram-title diagram-description");

        writer.WriteStartElement("title", Namespace);
        writer.WriteAttributeString("id", "diagram-title");
        writer.WriteString("Hohmann transfer between circular orbits");
        writer.WriteEndElement();

        writer.WriteStartElement("desc", Namespace);
        writer.WriteAttributeString("id", "diagram-description");
        writer.WriteString(
            $"The transfer travels from radius {Display(transfer.DepartureRadius)} to radius " +
            $"{Display(transfer.ArrivalRadius)} in {Display(transfer.TransferTime)} time units. " +
            $"The signed changes in speed are {Signed(transfer.DepartureDeltaV)} at departure and " +
            $"{Signed(transfer.ArrivalDeltaV)} at arrival, in distance units per time unit.");
        writer.WriteEndElement();
        writer.WriteElementString("style", Namespace, Styles);

        Rectangle(writer, 0, 0, Width, Height, 0, "background");
        WriteHeader(writer, transfer);
        WritePlot(writer, transfer);
        WriteLegend(writer);

        writer.WriteEndElement();
        writer.WriteEndDocument();
    }

    private static void WriteHeader(XmlWriter writer, HohmannTransfer transfer)
    {
        Text(writer, 42, 60, "Hohmann transfer", "title");
        Text(writer, 42, 85, "Coplanar circular orbits", "detail");
        Text(writer, 918, 85, $"μ = {Display(transfer.GravitationalParameter)} DU³/TU²", "detail", "end");
        Line(writer, 42, 108, 918, 108, "rule");

        Rectangle(writer, 369, 126, 222, 57, 8, "time-box");
        Text(writer, FocusX, 147, "Transfer time · half-period", "caption", "middle");
        Text(writer, FocusX, 171, $"{Display(transfer.TransferTime)} TU", "time", "middle", "transfer-time");
    }

    private static void WritePlot(XmlWriter writer, HohmannTransfer transfer)
    {
        double outerRadius = Math.Max(transfer.DepartureRadius, transfer.ArrivalRadius);
        double ToPixels(double distance) => distance / outerRadius * OuterOrbitRadius;

        double departureX = FocusX + ToPixels(transfer.DepartureX);
        double arrivalX = FocusX + ToPixels(transfer.ArrivalX);
        double radiusX = ToPixels(transfer.SemiMajorAxis);
        double radiusY = ToPixels(transfer.SemiMinorAxis);
        bool outward = transfer.DepartureX > transfer.ArrivalX;

        Line(writer, 245, FocusY, 715, FocusY, "axis");
        Circle(writer, FocusX, FocusY, ToPixels(transfer.DepartureRadius), "departure", "departure-orbit");
        Circle(writer, FocusX, FocusY, ToPixels(transfer.ArrivalRadius), "arrival", "arrival-orbit");
        Line(writer, 216, FocusY, Math.Min(departureX, arrivalX), FocusY, "leader");
        Line(writer, Math.Max(departureX, arrivalX), FocusY, 744, FocusY, "leader");

        // The sweep changes with endpoint order so the arc stays above the horizontal axis.
        int sweep = outward ? 0 : 1;
        writer.WriteStartElement("path", Namespace);
        writer.WriteAttributeString("id", "transfer-arc");
        writer.WriteAttributeString("class", "transfer");
        writer.WriteAttributeString("d", FormattableString.Invariant(
            $"M {departureX} {FocusY} A {radiusX} {radiusY} 0 0 {sweep} {arrivalX} {FocusY}"));
        writer.WriteEndElement();

        WriteDirectionArrow(writer, FocusX + ToPixels(transfer.EllipseCenterX), FocusY - radiusY, outward);
        Circle(writer, FocusX, FocusY, 5, "focus", "central-body");
        Text(writer, FocusX, 419, "Central body", "caption", "middle");
        Circle(writer, departureX, FocusY, 5, "tangency", "departure-point");
        Circle(writer, arrivalX, FocusY, 5, "tangency", "arrival-point");

        WriteBurn(writer, "Departure", "departure-delta-v", transfer.DepartureRadius,
            transfer.DepartureDeltaV, onLeft: !outward);
        WriteBurn(writer, "Arrival", "arrival-delta-v", transfer.ArrivalRadius,
            transfer.ArrivalDeltaV, onLeft: outward);
    }

    private static void WriteDirectionArrow(XmlWriter writer, double x, double y, bool outward)
    {
        int direction = outward ? -1 : 1;
        double tip = x + direction * 9;
        double tail = x - direction * 5;
        writer.WriteStartElement("polygon", Namespace);
        writer.WriteAttributeString("id", "transfer-direction");
        writer.WriteAttributeString("class", "direction");
        writer.WriteAttributeString("points", FormattableString.Invariant(
            $"{tip},{y} {tail},{y - 7} {tail},{y + 7}"));
        writer.WriteEndElement();
    }

    private static void WriteBurn(XmlWriter writer, string name, string id, double radius, double deltaV, bool onLeft)
    {
        int x = onLeft ? 42 : 918;
        string anchor = onLeft ? "start" : "end";
        Text(writer, x, 378, name, "burn-title", anchor);
        Text(writer, x, 418, $"Δv {Signed(deltaV)} DU/TU", "burn-value", anchor, id);
        Text(writer, x, 441, $"Radius {Display(radius)} DU", "detail", anchor);
    }

    private static void WriteLegend(XmlWriter writer)
    {
        Line(writer, 42, 620, 918, 620, "rule");
        Line(writer, 42, 648, 76, 648, "departure");
        Text(writer, 88, 653, "Departure orbit", "legend");
        Line(writer, 231, 648, 265, 648, "arrival");
        Text(writer, 277, 653, "Arrival orbit", "legend");
        Line(writer, 402, 648, 436, 648, "transfer");
        Text(writer, 448, 653, "Transfer arc", "legend");
        Text(writer, 918, 653, "DU = distance unit   ·   TU = time unit", "caption", "end");
    }

    private static void Circle(XmlWriter writer, double x, double y, double radius, string style, string id)
    {
        writer.WriteStartElement("circle", Namespace);
        writer.WriteAttributeString("id", id);
        writer.WriteAttributeString("class", style);
        Number(writer, "cx", x);
        Number(writer, "cy", y);
        Number(writer, "r", radius);
        writer.WriteEndElement();
    }

    private static void Rectangle(XmlWriter writer, double x, double y, double width, double height,
        double cornerRadius, string style)
    {
        writer.WriteStartElement("rect", Namespace);
        writer.WriteAttributeString("class", style);
        Number(writer, "x", x);
        Number(writer, "y", y);
        Number(writer, "width", width);
        Number(writer, "height", height);
        Number(writer, "rx", cornerRadius);
        writer.WriteEndElement();
    }

    private static void Line(XmlWriter writer, double x1, double y1, double x2, double y2, string style)
    {
        writer.WriteStartElement("line", Namespace);
        writer.WriteAttributeString("class", style);
        Number(writer, "x1", x1);
        Number(writer, "y1", y1);
        Number(writer, "x2", x2);
        Number(writer, "y2", y2);
        writer.WriteEndElement();
    }

    private static void Text(XmlWriter writer, double x, double y, string value, string style,
        string anchor = "start", string? id = null)
    {
        writer.WriteStartElement("text", Namespace);
        if (id is not null)
        {
            writer.WriteAttributeString("id", id);
        }

        writer.WriteAttributeString("class", style);
        writer.WriteAttributeString("text-anchor", anchor);
        Number(writer, "x", x);
        Number(writer, "y", y);
        writer.WriteString(value);
        writer.WriteEndElement();
    }

    private static void Number(XmlWriter writer, string attribute, double value) =>
        writer.WriteAttributeString(attribute, XmlConvert.ToString(value));

    private static string Display(double value)
    {
        double magnitude = Math.Abs(value);
        string format = magnitude is > 0 and < 0.000001 or >= 1000000 ? "G6" : "0.######";
        return value.ToString(format, CultureInfo.InvariantCulture);
    }

    private static string Signed(double value) => value > 0 ? "+" + Display(value) : Display(value);
}
