namespace IAFahim.Graph.Connectivity
{
    using System.Runtime.CompilerServices;

    public struct EdgeInterval
    {
        public int U;
        public int V;
        public int StartTime;
        public int EndTime;
    }

    public static unsafe class OfflineDynamicConnectivity
    {
        public static void Solve(
            int l, int r,
            EdgeInterval* edges, int edgeCount,
            int* parent, int* size,
            RollbackOp* history, ref int historyCount,
            int* answers, int* queriesType, int* queriesU, int* queriesV)
        {
            if (l > r) return;

            int initialHistory = historyCount;
            int first = 0;
            for (; first < edgeCount; first++)
            {
                ref EdgeInterval edge = ref edges[first];
                if (edge.StartTime <= l && edge.EndTime >= r)
                    OfflineDynamicMst.Union(parent, size, edge.U, edge.V, history, ref historyCount);
                else if (edge.StartTime <= r && edge.EndTime >= l)
                    break;
            }

            if (first == edgeCount)
            {
                if (queriesType != null)
                    for (int t = l; ; t++)
                    {
                        ProcessQuery(t, answers, queriesType, queriesU, queriesV, parent);
                        if (t == r) break;
                    }
            }
            else
            {
                int* indices = stackalloc int[edgeCount - first];
                indices[0] = first;
                int active = 1;
                for (int i = first + 1; i < edgeCount; i++)
                {
                    ref EdgeInterval edge = ref edges[i];
                    if (edge.StartTime <= l && edge.EndTime >= r)
                        OfflineDynamicMst.Union(parent, size, edge.U, edge.V, history, ref historyCount);
                    else if (edge.StartTime <= r && edge.EndTime >= l)
                        indices[active++] = i;
                }

                EdgeInterval* next = edges + first;
                if (indices[active - 1] - first + 1 != active)
                {
                    EdgeInterval* filtered = stackalloc EdgeInterval[active];
                    for (int i = 0; i < active; i++) filtered[i] = edges[indices[i]];
                    next = filtered;
                }
                int mid = l + (r - l) / 2;
                Solve(l, mid, next, active, parent, size, history, ref historyCount, answers, queriesType, queriesU, queriesV);
                Solve(mid + 1, r, next, active, parent, size, history, ref historyCount, answers, queriesType, queriesU, queriesV);
            }

            OfflineDynamicMst.Rollback(parent, size, history, ref historyCount, initialHistory);
        }

        private static void ProcessQuery(int l, int* answers, int* queriesType, int* queriesU, int* queriesV, int* parent)
        {
            if (queriesType != null && queriesType[l] == 2)
                answers[l] = (OfflineDynamicMst.Find(parent, queriesU[l]) == OfflineDynamicMst.Find(parent, queriesV[l])) ? 1 : 0;
        }
    }
}
