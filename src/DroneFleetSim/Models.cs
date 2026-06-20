namespace DroneFleetSim;

public sealed record FleetScenario(
    string Id,
    IReadOnlyList<Drone> Drones,
    IReadOnlyList<Pad> Pads,
    IReadOnlyList<Mission> Missions,
    FleetRules Rules);

public sealed record Drone(
    string Id,
    string Model,
    string HomePadId,
    double BatteryWh,
    double ReserveWh,
    double CruiseSpeedMps,
    double EnergyPerKmWh,
    double HoverPowerWatts,
    int MaxPayloadGrams,
    DateTimeOffset ReadyAt);

public sealed record Pad(string Id, GeoPoint Position, int LaunchSlots);

public sealed record Mission(
    string Id,
    IReadOnlyList<Waypoint> Waypoints,
    DateTimeOffset LaunchAfter,
    DateTimeOffset Deadline,
    int PayloadGrams,
    int Priority);

public sealed record Waypoint(string Name, GeoPoint Position, double AltitudeM, double DwellSeconds);

public sealed record GeoPoint(double Lat, double Lon);

public sealed record FleetRules(double MinSeparationMeters, int SegmentSamples);

public sealed record SimulationReport(
    string ScenarioId,
    IReadOnlyList<Assignment> Assignments,
    IReadOnlyList<Rejection> Rejections,
    IReadOnlyList<Conflict> Conflicts,
    FleetMetrics Metrics)
{
    public bool Feasible => Rejections.Count == 0 && Conflicts.Count == 0;
}

public sealed record Assignment(
    string MissionId,
    string DroneId,
    string PadId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    double DistanceMeters,
    double EnergyWh,
    double RemainingBatteryWh,
    IReadOnlyList<RoutePoint> Route);

public sealed record RoutePoint(string Name, GeoPoint Position);

public sealed record Rejection(string MissionId, string Code, string Reason);

public sealed record Conflict(string FirstMissionId, string SecondMissionId, string Code, string Reason);

public sealed record FleetMetrics(
    int AssignedMissions,
    int RejectedMissions,
    double TotalDistanceMeters,
    double TotalEnergyWh,
    double AverageMissionMinutes);

