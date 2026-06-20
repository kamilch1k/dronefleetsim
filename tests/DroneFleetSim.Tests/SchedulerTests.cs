namespace DroneFleetSim.Tests;

using DroneFleetSim;
using Xunit;

public sealed class SchedulerTests
{
    [Fact]
    public void SimulateAssignsFeasibleMission()
    {
        var report = new FleetScheduler().Simulate(Scenario(payload: 100));

        Assert.True(report.Feasible);
        Assert.Single(report.Assignments);
        Assert.Empty(report.Rejections);
        Assert.True(report.Assignments[0].RemainingBatteryWh > 0);
    }

    [Fact]
    public void SimulateRejectsPayloadThatNoDroneCanCarry()
    {
        var report = new FleetScheduler().Simulate(Scenario(payload: 1_000));

        Assert.False(report.Feasible);
        Assert.Empty(report.Assignments);
        Assert.Contains(report.Rejections, r => r.Code == "DFS100");
    }

    [Fact]
    public void SimulateRejectsSecondMissionWhenRouteSeparationConflicts()
    {
        var scenario = Scenario(payload: 100) with
        {
            Drones =
            [
                TestDrone("a", "pad-a"),
                TestDrone("b", "pad-b")
            ],
            Pads =
            [
                new Pad("pad-a", new GeoPoint(39.9334, 32.8597), 1),
                new Pad("pad-b", new GeoPoint(39.9335, 32.8598), 1)
            ],
            Missions =
            [
                TestMission("m1", 100),
                TestMission("m2", 100) with { Priority = 5 }
            ],
            Rules = new FleetRules(200, 6)
        };

        var report = new FleetScheduler().Simulate(scenario);

        Assert.False(report.Feasible);
        Assert.Single(report.Assignments);
        Assert.Contains(report.Conflicts, c => c.Code == "DFS201");
    }

    private static FleetScenario Scenario(int payload) =>
        new(
            "test",
            [TestDrone("drone-a", "pad-a")],
            [new Pad("pad-a", new GeoPoint(39.9334, 32.8597), 1)],
            [TestMission("mission-a", payload)],
            new FleetRules(0, 6));

    private static Drone TestDrone(string id, string padId) =>
        new(
            id,
            "test-quad",
            padId,
            BatteryWh: 80,
            ReserveWh: 10,
            CruiseSpeedMps: 8,
            EnergyPerKmWh: 8,
            HoverPowerWatts: 120,
            MaxPayloadGrams: 250,
            ReadyAt: DateTimeOffset.Parse("2026-06-20T08:00:00Z"));

    private static Mission TestMission(string id, int payload) =>
        new(
            id,
            [
                new Waypoint("target", new GeoPoint(39.9340, 32.8610), 60, 10)
            ],
            DateTimeOffset.Parse("2026-06-20T08:05:00Z"),
            DateTimeOffset.Parse("2026-06-20T08:30:00Z"),
            payload,
            Priority: 10);
}
