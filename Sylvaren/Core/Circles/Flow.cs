using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Circles;

public static class Flow
{
    // from the heart outward, or from the first rune when the heart is empty
    public static List<((int A, int B) Line, int Depth)> From(Circle circle)
    {
        var written = Enumerable.Range(0, Layout.Places).Where(p => !circle.FigureAt(p).IsEmpty).ToList();
        if (written.Count == 0) return [];
        int source = written.Contains(Layout.Heart) ? Layout.Heart : written[0];
        var depth = new Dictionary<int, int> { [source] = 0 };
        var queue = new Queue<int>([source]);
        while (queue.Count > 0)
        {
            int place = queue.Dequeue();
            foreach (var (a, b) in circle.Lines.Where(l => l.A == place || l.B == place))
            {
                int other = a == place ? b : a;
                if (depth.TryAdd(other, depth[place] + 1)) queue.Enqueue(other);
            }
        }
        return [.. circle.Lines.Where(l => depth.ContainsKey(l.A) && depth.ContainsKey(l.B))
            .Select(l => (l, Math.Min(depth[l.A], depth[l.B])))
            .OrderBy(x => x.Item2)];
    }

    public static int Deepest(IReadOnlyList<((int A, int B) Line, int Depth)> flow) => flow.Count == 0 ? 0 : flow[^1].Depth;
}
