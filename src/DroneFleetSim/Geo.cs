namespace DroneFleetSim;

public static class Geo
{
    private const double EarthRadiusMeters = 6_371_000;

    public static double DistanceMeters(GeoPoint a, GeoPoint b)
    {
        var lat1 = DegreesToRadians(a.Lat);
        var lat2 = DegreesToRadians(b.Lat);
        var dLat = DegreesToRadians(b.Lat - a.Lat);
        var dLon = DegreesToRadians(b.Lon - a.Lon);

        var h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1) * Math.Cos(lat2) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * EarthRadiusMeters * Math.Asin(Math.Sqrt(h));
    }

    public static bool IsValid(GeoPoint point) =>
        point.Lat is >= -90 and <= 90 && point.Lon is >= -180 and <= 180;

    public static IReadOnlyList<GeoPoint> SampleRoute(IReadOnlyList<RoutePoint> route, int segmentSamples)
    {
        if (route.Count == 0)
        {
            return Array.Empty<GeoPoint>();
        }

        var samples = new List<GeoPoint> { route[0].Position };
        var count = Math.Max(segmentSamples, 2);
        for (var i = 1; i < route.Count; i++)
        {
            var a = route[i - 1].Position;
            var b = route[i].Position;
            for (var s = 1; s < count; s++)
            {
                var fraction = (double)s / (count - 1);
                samples.Add(new GeoPoint(
                    a.Lat + (b.Lat - a.Lat) * fraction,
                    a.Lon + (b.Lon - a.Lon) * fraction));
            }
        }
        return samples;
    }

    private static double DegreesToRadians(double value) => value * Math.PI / 180;
}

