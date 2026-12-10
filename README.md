# Orbit Transfer Ellipse

Generate a standalone SVG of an ideal Hohmann transfer between two coplanar circular orbits. The diagram shows the shared central body, the direction of the transfer, the elapsed time, and the signed speed change at each tangency.

## Generate a diagram

Install a .NET 10 SDK and run this command from the repository root.

```powershell
dotnet run --project OrbitTransferEllipse -- --from 1 --to 2 --mu 1 --output transfer.svg
```

Open `transfer.svg` in a browser. Use `--from` for the departure radius, `--to` for the arrival radius, and `--mu` for the central body's gravitational parameter. Supply distinct positive radii and use a decimal point in fractional values. The output directory must already exist. A successful run replaces any existing file at the output path.

Use consistent units. For example, with radii in kilometers and μ in km³/s², the diagram's distance unit (DU) is a kilometer and its time unit (TU) is a second. With normalized inputs, the labels report normalized values.

## What the diagram shows

The central body is at a focus of the transfer ellipse. The two tangencies are at the ellipse's closest and farthest points from the focus, so its semimajor axis is the average of the two radii. The coast between the tangencies takes half of the ellipse's period, given by π√(a³/μ), where a is the semimajor axis. At each instantaneous tangential burn, Δv is the speed after the burn minus the speed before it. [Hohmann transfer equations](https://orbital-mechanics.space/orbital-maneuvers/hohmann-transfer/)

## Verify the examples

```powershell
dotnet run --project OrbitTransferEllipse.Checks
dotnet run --project OrbitTransferEllipse -- --from 4 --to 1 --mu 1 --output inward.svg
```

The checks verify both cases numerically and inspect the SVG endpoints, arc, direction, and labels.

| Transfer (μ = 1) | Time (TU) | Departure Δv (DU/TU) | Arrival Δv (DU/TU) |
| --- | ---: | ---: | ---: |
| 1 → 2 | 5.771474 | +0.154701 | +0.129757 |
| 4 → 1 | 12.418235 | −0.183772 | −0.264911 |
