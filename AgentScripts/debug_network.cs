var n = NycGame.Life.RoadNetwork.Build(new NycGame.City.CityGrid(5, 5, 130f, 100f, 30f, 20f), 4.5f);
var seen = new System.Collections.Generic.HashSet<int> { 0 };
var q = new System.Collections.Generic.Queue<int>(seen);
while (q.Count > 0) foreach (int t in n.segments[q.Dequeue()].next) if (seen.Add(t)) q.Enqueue(t);
var sb = new System.Text.StringBuilder();
foreach (var s in n.segments)
    if (!seen.Contains(s.id) && s.kind == NycGame.Life.SegmentKind.Lane)
        sb.AppendLine($"lane {s.id} {s.approach} dir={s.direction} idx={s.laneIndex} start={s.points[0]} endInter={s.intersection}");
return sb.ToString();
