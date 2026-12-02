var net = NycGame.Life.RoadNetwork.Build(new NycGame.City.CityGrid(5, 5, 130f, 100f, 30f, 20f), 4.5f);
var signals = new NycGame.Life.SignalController(new NycGame.Life.SignalTiming { avenueGreen = 200f }, new float[net.IntersectionCount]);
var sim = new NycGame.Life.TrafficSim(net, signals, 7);
NycGame.Life.Segment lane = null;
foreach (var s in net.segments)
    if (s.kind == NycGame.Life.SegmentKind.Lane && s.direction == UnityEngine.Vector2.up && s.laneIndex == 1 && s.intersection == net.IntersectionIndex(2, 2)) lane = s;
var car = sim.Spawn(lane.id, lane.length - 20f, 0, 4.6f);
int right = -1;
foreach (int c in lane.next) if (net.segments[c].turn == NycGame.Life.Turn.Right) right = c;
sim.SetNext(car, right);
var sb = new System.Text.StringBuilder();
sb.AppendLine($"approach={lane.approach} light={signals.CarLight(lane.intersection, lane.approach)} cws={string.Join(",", net.segments[right].crosswalks)} next={car.next}");
for (int i = 0; i < 120; i++)
{
    signals.Tick(0.05f);
    sim.Tick(0.05f);
    if (i % 10 == 0) sb.AppendLine($"{i} seg={car.segment} rem={lane.length - car.distance:F2} v={car.speed:F2} b={car.blocked}");
}
return sb.ToString();
