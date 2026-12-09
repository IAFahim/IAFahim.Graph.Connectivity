namespace IAFahim.Graph.Connectivity.Tests
{
    using System.Runtime.InteropServices;
    using NUnit.Framework;

    public sealed unsafe class ConnectivityTests
    {
        [Test]
        public void IncrementalConnectivity_Basic()
        {
            const int N = 10;
            int* parent = stackalloc int[N];
            int* size = stackalloc int[N];
            
            IncrementalConnectivity.Init(parent, size, N);
            Assert.IsFalse(IncrementalConnectivity.Connected(parent, 0, 1));
            
            Assert.IsTrue(IncrementalConnectivity.Union(parent, size, 0, 1));
            Assert.IsTrue(IncrementalConnectivity.Connected(parent, 0, 1));
            Assert.IsFalse(IncrementalConnectivity.Union(parent, size, 0, 1)); // Already connected
            
            IncrementalConnectivity.Union(parent, size, 1, 2);
            Assert.IsTrue(IncrementalConnectivity.Connected(parent, 0, 2));
        }

        [Test]
        public void OfflineDynamicMst_Rollback()
        {
            const int N = 10;
            int* parent = stackalloc int[N];
            int* size = stackalloc int[N];
            RollbackOp* history = stackalloc RollbackOp[100];
            int historyCount = 0;
            
            OfflineDynamicMst.Init(parent, size, N);
            OfflineDynamicMst.Union(parent, size, 0, 1, history, ref historyCount);
            OfflineDynamicMst.Union(parent, size, 1, 2, history, ref historyCount);
            
            Assert.AreEqual(OfflineDynamicMst.Find(parent, 0), OfflineDynamicMst.Find(parent, 2));
            
            OfflineDynamicMst.Rollback(parent, size, history, ref historyCount, 1);
            Assert.AreNotEqual(OfflineDynamicMst.Find(parent, 0), OfflineDynamicMst.Find(parent, 2));
            Assert.AreEqual(OfflineDynamicMst.Find(parent, 0), OfflineDynamicMst.Find(parent, 1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void IntervalQueriesPreserveAnswersAndIncomingRollback(bool separated)
        {
            EdgeInterval* edges = stackalloc EdgeInterval[4];
            edges[0] = new EdgeInterval { U = 0, V = 4, StartTime = 9, EndTime = 9 };
            edges[1] = new EdgeInterval { U = 2, V = 3, StartTime = 2, EndTime = 4 };
            edges[separated ? 2 : 3] = new EdgeInterval { U = 1, V = 2, StartTime = 0, EndTime = 7 };
            edges[separated ? 3 : 2] = new EdgeInterval { U = 3, V = 4, StartTime = 3, EndTime = 6 };
            int* parent = stackalloc int[5];
            int* size = stackalloc int[5];
            RollbackOp* history = stackalloc RollbackOp[5];
            int count = 0;
            OfflineDynamicMst.Init(parent, size, 5);
            OfflineDynamicMst.Union(parent, size, 0, 1, history, ref count);
            int* types = stackalloc int[8];
            int* u = stackalloc int[8];
            int* v = stackalloc int[8];
            int[] answers = { -9, -9, -9, -9, -9, -9, -9, -9 };
            for (int i = 0; i < 8; i++)
            {
                types[i] = i == 5 ? 0 : 2;
                u[i] = 0;
                v[i] = 4;
            }

            fixed (int* output = answers)
                OfflineDynamicConnectivity.Solve(1, 6, edges, 4, parent, size, history, ref count, output, types, u, v);

            CollectionAssert.AreEqual(new[] { -9, 0, 0, 1, 1, -9, 0, -9 }, answers);
            Assert.AreEqual(1, count);
            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual(i == 1 ? 0 : i, parent[i]);
                Assert.AreEqual(i == 0 ? 2 : 1, size[i]);
            }
        }

        [Test]
        public void DynamicTransitiveClosure_Basic()
        {
            const int N = 3;
            byte* reach = stackalloc byte[N * N];
            DynamicTransitiveClosure.Init(reach, N);
            
            Assert.IsTrue(DynamicTransitiveClosure.CanReach(reach, N, 0, 0));
            Assert.IsFalse(DynamicTransitiveClosure.CanReach(reach, N, 0, 1));
            
            DynamicTransitiveClosure.AddEdge(reach, N, 0, 1);
            DynamicTransitiveClosure.AddEdge(reach, N, 1, 2);
            
            Assert.IsTrue(DynamicTransitiveClosure.CanReach(reach, N, 0, 2));
            Assert.IsFalse(DynamicTransitiveClosure.CanReach(reach, N, 2, 0));
        }
    }
}
