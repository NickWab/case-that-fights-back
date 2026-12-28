namespace Game.Core;

public sealed record FloorPlan(IReadOnlyList<Room> Rooms, IReadOnlyList<Passage> Passages)
{
    /// <summary>Shortest walking time in minutes, or null when there is no route.</summary>
    public int? TravelMinutes(string fromRoomId, string toRoomId)
    {
        var best = new Dictionary<string, int> { [fromRoomId] = 0 };
        var queue = new PriorityQueue<string, int>();
        queue.Enqueue(fromRoomId, 0);

        while (queue.TryDequeue(out var room, out var minutes))
        {
            if (room == toRoomId) return minutes;
            if (minutes > best[room]) continue;

            foreach (var passage in Passages)
            {
                var next = passage.A == room ? passage.B : passage.B == room ? passage.A : null;
                if (next is null) continue;

                var total = minutes + passage.Minutes;
                if (best.TryGetValue(next, out var known) && known <= total) continue;
                best[next] = total;
                queue.Enqueue(next, total);
            }
        }

        return null;
    }

    public bool AreAdjacent(string a, string b) =>
        Passages.Any(p => (p.A == a && p.B == b) || (p.A == b && p.B == a));
}
