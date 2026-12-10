namespace OrbitTransferEllipse;

internal sealed class HohmannTransfer
{
    private HohmannTransfer(double departureRadius, double arrivalRadius, double gravitationalParameter)
    {
        DepartureRadius = departureRadius;
        ArrivalRadius = arrivalRadius;
        GravitationalParameter = gravitationalParameter;

        bool movesOutward = departureRadius < arrivalRadius;
        double innerRadius = Math.Min(departureRadius, arrivalRadius);
        double outerRadius = Math.Max(departureRadius, arrivalRadius);
        double radialGap = outerRadius - innerRadius;
        double innerRoot = Math.Sqrt(innerRadius);
        double outerRoot = Math.Sqrt(outerRadius);
        double gravityRoot = Math.Sqrt(gravitationalParameter);

        SemiMajorAxis = innerRadius + radialGap / 2;
        SemiMinorAxis = innerRoot * outerRoot;
        EllipseCenterX = -radialGap / 2;
        DepartureX = movesOutward ? innerRadius : -outerRadius;
        ArrivalX = movesOutward ? -outerRadius : innerRadius;
        TransferTime = SemiMajorAxis * (Math.PI * Math.Sqrt(SemiMajorAxis) / gravityRoot);

        // Vis-viva gives the transfer-to-circular speed ratios at the apsides.
        // Rationalizing their difference from one preserves small burns for nearby radii.
        double radiusRatio = innerRadius / outerRadius;
        double squaredRatioDifference = (radialGap / outerRadius) / (1 + radiusRatio);
        double innerSpeedRatio = Math.Sqrt(1 + squaredRatioDifference);
        double outerSpeedRatio = Math.Sqrt(2 * radiusRatio / (1 + radiusRatio));
        double innerBurn = gravityRoot * (squaredRatioDifference / (1 + innerSpeedRatio)) / innerRoot;
        double outerBurn = gravityRoot * (squaredRatioDifference / (1 + outerSpeedRatio)) / outerRoot;

        if (!IsPositiveAndFinite(TransferTime) ||
            !IsPositiveAndFinite(SemiMinorAxis) ||
            !IsPositiveAndFinite(innerBurn) ||
            !IsPositiveAndFinite(outerBurn))
        {
            throw new ArgumentException("These inputs produce a transfer outside the supported numeric range.");
        }

        DepartureDeltaV = movesOutward ? innerBurn : -outerBurn;
        ArrivalDeltaV = movesOutward ? outerBurn : -innerBurn;
    }

    public double DepartureRadius { get; }
    public double ArrivalRadius { get; }
    public double GravitationalParameter { get; }
    public double SemiMajorAxis { get; }
    public double SemiMinorAxis { get; }
    public double EllipseCenterX { get; }
    public double DepartureX { get; }
    public double ArrivalX { get; }
    public double TransferTime { get; }
    public double DepartureDeltaV { get; }
    public double ArrivalDeltaV { get; }

    public static HohmannTransfer Calculate(double departureRadius, double arrivalRadius, double gravitationalParameter)
    {
        RequirePositiveAndFinite(departureRadius, nameof(departureRadius));
        RequirePositiveAndFinite(arrivalRadius, nameof(arrivalRadius));
        RequirePositiveAndFinite(gravitationalParameter, nameof(gravitationalParameter));

        if (departureRadius == arrivalRadius)
        {
            throw new ArgumentException("Departure and arrival orbits must have different radii.");
        }

        return new HohmannTransfer(departureRadius, arrivalRadius, gravitationalParameter);
    }

    private static void RequirePositiveAndFinite(double value, string parameterName)
    {
        if (!IsPositiveAndFinite(value))
        {
            throw new ArgumentOutOfRangeException(parameterName, "Value must be finite and greater than zero.");
        }
    }

    private static bool IsPositiveAndFinite(double value) => double.IsFinite(value) && value > 0;
}
