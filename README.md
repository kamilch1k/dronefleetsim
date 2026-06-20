# DroneFleetSim

DroneFleetSim is a .NET backend simulator for assigning drone missions to a small fleet. It models launch pads, drone readiness, payload limits, battery reserve, mission deadlines, dwell time, and route-separation conflicts.

The project is useful as a backend portfolio artifact because it has real domain rules, deterministic tests, an HTTP API, and a CLI mode that can be proven locally without real drones.

## Quick Start

```powershell
dotnet test
dotnet run --project src/DroneFleetSim -- --simulate samples/city-fleet.json
dotnet run --project src/DroneFleetSim
```

Then call the API:

```powershell
curl.exe -s -H "Content-Type: application/json" --data-binary "@samples/city-fleet.json" http://localhost:5000/api/simulate
```

The sample intentionally includes one mission that cannot be assigned because the payload is too heavy.

## What It Checks

- payload compatibility
- drone and pad availability windows
- battery and reserve energy
- mission deadlines
- route distance and dwell time
- overlapping route separation

