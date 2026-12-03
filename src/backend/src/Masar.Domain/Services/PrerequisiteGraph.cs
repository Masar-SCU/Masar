namespace Masar.Domain.Services;

/// <summary>
/// Orders skills so every prerequisite comes before the skills that need it.
/// A cycle would make roadmap traversal loop forever, so it is reported with
/// the offending path instead (docs/04-data-model.md §4.2).
/// </summary>
public static class PrerequisiteGraph
{
    public sealed record SortResult(IReadOnlyList<string> Order, IReadOnlyList<string>? Cycle)
    {
        public bool IsAcyclic => Cycle is null;
    }

    /// <param name="nodes">Every skill key.</param>
    /// <param name="edges">(skill, prerequisite) pairs: the skill requires the prerequisite.</param>
    public static SortResult Sort(IEnumerable<string> nodes, IEnumerable<(string Skill, string Prerequisite)> edges)
    {
        // Ordinal sort of nodes and neighbours keeps the order deterministic.
        var requires = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        foreach (var node in nodes)
        {
            requires.TryAdd(node, new SortedSet<string>(StringComparer.Ordinal));
        }

        foreach (var (skill, prerequisite) in edges)
        {
            if (!requires.TryGetValue(skill, out var set) || !requires.ContainsKey(prerequisite))
            {
                throw new ArgumentException($"Edge {skill} -> {prerequisite} references an unknown skill.", nameof(edges));
            }

            set.Add(prerequisite);
        }

        // Depth-first post-order: a skill is emitted once all its prerequisites are.
        var order = new List<string>(requires.Count);
        var state = new Dictionary<string, bool>(StringComparer.Ordinal); // false = on stack, true = done
        var path = new List<string>();

        foreach (var root in requires.Keys)
        {
            var cycle = Visit(root);
            if (cycle is not null)
            {
                return new SortResult(order, cycle);
            }
        }

        return new SortResult(order, null);

        List<string>? Visit(string node)
        {
            if (state.TryGetValue(node, out var done))
            {
                return done ? null : [.. path[path.IndexOf(node)..], node];
            }

            state[node] = false;
            path.Add(node);
            foreach (var prerequisite in requires[node])
            {
                var cycle = Visit(prerequisite);
                if (cycle is not null)
                {
                    return cycle;
                }
            }

            path.RemoveAt(path.Count - 1);
            state[node] = true;
            order.Add(node);
            return null;
        }
    }
}
