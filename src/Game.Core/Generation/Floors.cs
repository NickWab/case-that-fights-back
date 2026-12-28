namespace Game.Core.Generation;

/// <summary>Floor plans to build a case on: seven rooms that fit the 12 by 14 map, with doors only where walls touch.</summary>
internal static class Floors
{
    private sealed record Layout(RoomPlan[] Rooms, (int A, int B)[] Doors);

    private static readonly Layout[] Layouts =
    [
        // A hall with a wing to the north.
        new([new(4, 7, 4, 4), new(0, 7, 4, 4), new(3, 11, 6, 3), new(8, 7, 4, 4), new(3, 4, 5, 3), new(4, 0, 4, 4), new(8, 4, 4, 3)],
            [(0, 1), (0, 2), (0, 3), (0, 4), (4, 5), (4, 6)]),
        // Rooms all round a central landing.
        new([new(4, 5, 4, 4), new(0, 0, 6, 5), new(6, 0, 6, 5), new(0, 5, 4, 4), new(8, 5, 4, 4), new(0, 9, 6, 5), new(6, 9, 6, 5)],
            [(0, 1), (0, 2), (0, 3), (0, 4), (0, 5), (0, 6), (1, 3), (4, 6)]),
        // Rooms that lead into each other, in a ring.
        new([new(0, 0, 4, 5), new(4, 0, 4, 5), new(8, 0, 4, 5), new(0, 5, 6, 4), new(6, 5, 6, 4), new(0, 9, 7, 5), new(7, 9, 5, 5)],
            [(0, 1), (1, 2), (0, 3), (2, 4), (3, 4), (3, 5), (4, 6), (5, 6)]),
        // Two wings and a room between them.
        new([new(4, 5, 4, 4), new(3, 9, 6, 5), new(0, 4, 4, 5), new(8, 4, 4, 5), new(0, 0, 4, 4), new(4, 0, 4, 5), new(8, 0, 4, 4)],
            [(0, 1), (0, 2), (0, 3), (0, 5), (2, 4), (3, 6), (4, 5)]),
    ];

    public static int Count => Layouts.Length;

    public static FloorPlan Pick(Random random)
    {
        var layout = Layouts[random.Next(Layouts.Length)];
        var mirrored = random.Next(2) == 0;
        // Room numbers are shuffled, so the same number never means the same corner twice.
        var numbers = Enumerable.Range(1, layout.Rooms.Length).ToArray();
        random.Shuffle(numbers);
        return new(
            [.. layout.Rooms.Select((p, i) => new Room($"r{numbers[i]}", "", "", mirrored ? p with { X = 12 - p.X - p.Width } : p, []))
                .OrderBy(r => r.Id, StringComparer.Ordinal)],
            [.. layout.Doors.Select(d => new Passage($"r{numbers[d.A]}", $"r{numbers[d.B]}", random.Next(4) == 0 ? 2 : 1))]);
    }
}
