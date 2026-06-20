namespace DroneFleetSim;

public sealed class FleetScheduler
{
    public SimulationReport Simulate(FleetScenario scenario)
    {
        var pads = scenario.Pads.ToDictionary(p => p.Id, StringComparer.OrdinalIgnoreCase);
        var droneAvailable = scenario.Drones.ToDictionary(d => d.Id, d => d.ReadyAt, StringComparer.OrdinalIgnoreCase);
        var padAvailable = scenario.Pads.ToDictionary(p => p.Id, _ => DateTimeOffset.MinValue, StringComparer.OrdinalIgnoreCase);
        var assignments = new List<Assignment>();
        var rejections = new List<Rejection>();
        var conflicts = new List<Conflict>();

        foreach (var mission in scenario.Missions.OrderByDescending(m => m.Priority).ThenBy(m => m.LaunchAfter))
        {
            var candidates = new List<Assignment>();
            foreach (var drone in scenario.Drones)
            {
                if (!pads.TryGetValue(drone.HomePadId, out var pad))
                {
                    rejections.Add(new Rejection(mission.Id, "DFS001", $"drone {drone.Id} references unknown home pad {drone.HomePadId}"));
                    continue;
                }

                var rejection = ValidateCandidate(mission, drone, pad);
                if (rejection is not null)
                {
                    continue;
                }

                var route = BuildRoute(pad, mission);
                var distance = RouteDistanceMeters(route);
                var dwell = mission.Waypoints.Sum(w => Math.Max(w.DwellSeconds, 0));
                var duration = TimeSpan.FromSeconds(distance / drone.CruiseSpeedMps + dwell);
                var start = Max(mission.LaunchAfter, droneAvailable[drone.Id], padAvailable[pad.Id]);
                var end = start + duration;
                var energy = distance / 1000 * drone.EnergyPerKmWh + drone.HoverPowerWatts * dwell / 3600;
                var remaining = drone.BatteryWh - energy;

                if (end > mission.Deadline)
                {
                    continue;
                }
                if (remaining < drone.ReserveWh)
                {
                    continue;
                }

                candidates.Add(new Assignment(
                    mission.Id,
                    drone.Id,
                    pad.Id,
                    start,
                    end,
                    distance,
                    energy,
                    remaining,
                    route));
            }

            var selected = candidates
                .OrderBy(a => a.EndsAt)
                .ThenByDescending(a => a.RemainingBatteryWh)
                .FirstOrDefault();

            if (selected is null)
            {
                rejections.Add(new Rejection(mission.Id, "DFS100", "no drone can satisfy payload, battery, readiness, and deadline constraints"));
                continue;
            }

            var conflict = FindConflict(selected, assignments, scenario.Rules);
            if (conflict is not null)
            {
                conflicts.Add(conflict);
                rejections.Add(new Rejection(mission.Id, "DFS200", conflict.Reason));
                continue;
            }

            assignments.Add(selected);
            droneAvailable[selected.DroneId] = selected.EndsAt;
            padAvailable[selected.PadId] = selected.EndsAt;
        }

        return new SimulationReport(
            scenario.Id,
            assignments,
            rejections.DistinctBy(r => (r.MissionId, r.Code, r.Reason)).ToList(),
            conflicts,
            BuildMetrics(assignments, rejections));
    }

    private static Rejection? ValidateCandidate(Mission mission, Drone drone, Pad pad)
    {
        if (mission.PayloadGrams > drone.MaxPayloadGrams)
        {
            return new Rejection(mission.Id, "DFS010", $"payload {mission.PayloadGrams}g exceeds {drone.Id} limit {drone.MaxPayloadGrams}g");
        }
        if (drone.BatteryWh <= 0 || drone.CruiseSpeedMps <= 0 || drone.EnergyPerKmWh <= 0)
        {
            return new Rejection(mission.Id, "DFS011", $"drone {drone.Id} has invalid battery, speed, or energy profile");
        }
        if (!Geo.IsValid(pad.Position) || mission.Waypoints.Any(w => !Geo.IsValid(w.Position)))
        {
            return new Rejection(mission.Id, "DFS012", "mission or pad contains invalid coordinates");
        }
        return null;
    }

    private static Conflict? FindConflict(Assignment selected, IReadOnlyList<Assignment> existing, FleetRules rules)
    {
        if (rules.MinSeparationMeters <= 0)
        {
            return null;
        }

        foreach (var other in existing)
        {
            if (selected.StartsAt >= other.EndsAt || selected.EndsAt <= other.StartsAt)
            {
                continue;
            }

            var aSamples = Geo.SampleRoute(selected.Route, rules.SegmentSamples);
            var bSamples = Geo.SampleRoute(other.Route, rules.SegmentSamples);
            foreach (var a in aSamples)
            {
                foreach (var b in bSamples)
                {
                    var distance = Geo.DistanceMeters(a, b);
                    if (distance < rules.MinSeparationMeters)
                    {
                        return new Conflict(
                            other.MissionId,
                            selected.MissionId,
                            "DFS201",
                            $"route separation drops to {distance:0}m below {rules.MinSeparationMeters:0}m minimum");
                    }
                }
            }
        }

        return null;
    }

    private static IReadOnlyList<RoutePoint> BuildRoute(Pad pad, Mission mission)
    {
        var route = new List<RoutePoint> { new("launch", pad.Position) };
        route.AddRange(mission.Waypoints.Select(w => new RoutePoint(w.Name, w.Position)));
        route.Add(new RoutePoint("return", pad.Position));
        return route;
    }

    private static double RouteDistanceMeters(IReadOnlyList<RoutePoint> route)
    {
        var total = 0.0;
        for (var i = 1; i < route.Count; i++)
        {
            total += Geo.DistanceMeters(route[i - 1].Position, route[i].Position);
        }
        return total;
    }

    private static FleetMetrics BuildMetrics(IReadOnlyList<Assignment> assignments, IReadOnlyList<Rejection> rejections)
    {
        var assigned = assignments.Count;
        return new FleetMetrics(
            assigned,
            rejections.Count,
            assignments.Sum(a => a.DistanceMeters),
            assignments.Sum(a => a.EnergyWh),
            assigned == 0 ? 0 : assignments.Average(a => (a.EndsAt - a.StartsAt).TotalMinutes));
    }

    private static DateTimeOffset Max(params DateTimeOffset[] values) => values.Max();
}

