namespace IAFahim.Graph.Connectivity.Tests
{
    using System;
    using NUnit.Framework;

    public sealed unsafe class OfflineOracleTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void MatchesReference(bool reverse)
        {
            for (uint seed = 1; seed <= 1536; seed++)
                Check(seed, reverse);
        }

        private static void Check(uint seed, bool reverse)
        {
            uint state = seed;
            int Next(int bound)
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                return (int)(state % (uint)bound);
            }

            const int times = 16;
            const int sentinel = -1;
            int n = 2 + Next(7), count = Next(25), lo = Next(times), hi = lo + Next(times - lo);
            int a = Next(n), b = (a + 1 + Next(n - 1)) % n;
            var edges = new EdgeInterval[count];
            for (int i = 0; i < count; i++)
            {
                int start = Next(times);
                edges[i] = new EdgeInterval { U = Next(n), V = Next(n), StartTime = start, EndTime = start + Next(times - start) };
            }
            Array.Sort(edges, (x, y) => x.StartTime.CompareTo(y.StartTime));
            if (reverse) Array.Reverse(edges);
            int* parent = stackalloc int[n];
            int* size = stackalloc int[n];
            RollbackOp* history = stackalloc RollbackOp[n];
            int historyCount = 0;
            OfflineDynamicMst.Init(parent, size, n);
            OfflineDynamicMst.Union(parent, size, a, b, history, ref historyCount);
            int[] oldParent = new Span<int>(parent, n).ToArray(), oldSize = new Span<int>(size, n).ToArray();
            RollbackOp oldOp = history[0];
            int* types = stackalloc int[times];
            int* u = stackalloc int[times];
            int* v = stackalloc int[times];
            var actual = new int[times];
            var expected = new int[times];
            Array.Fill(actual, sentinel);
            Array.Fill(expected, sentinel);
            for (int t = 0; t < times; t++)
            {
                types[t] = Next(5) == 0 ? 0 : 2;
                u[t] = Next(n); v[t] = Next(n);
                if (t < lo || t > hi || types[t] != 2) continue;
                int seen = 1 << u[t], before;
                do
                {
                    before = seen;
                    if ((seen & ((1 << a) | (1 << b))) != 0) seen |= (1 << a) | (1 << b);
                    foreach (var edge in edges)
                    {
                        int pair = (1 << edge.U) | (1 << edge.V);
                        if (t >= edge.StartTime && t <= edge.EndTime && (seen & pair) != 0) seen |= pair;
                    }
                } while (seen != before);
                expected[t] = (seen >> v[t]) & 1;
            }
            fixed (EdgeInterval* e = edges)
            fixed (int* output = actual)
                OfflineDynamicConnectivity.Solve(lo, hi, e, count, parent, size, history, ref historyCount, output, types, u, v);
            if (!expected.AsSpan().SequenceEqual(actual) || !oldParent.AsSpan().SequenceEqual(new Span<int>(parent, n)) ||
                !oldSize.AsSpan().SequenceEqual(new Span<int>(size, n)) || historyCount != 1 ||
                history[0].U != oldOp.U || history[0].V != oldOp.V)
                Assert.Fail($"Seed {seed}, reverse={reverse}, times {lo}..{hi}: expected {string.Join(",", expected)}, got {string.Join(",", actual)}");
        }
    }
}
