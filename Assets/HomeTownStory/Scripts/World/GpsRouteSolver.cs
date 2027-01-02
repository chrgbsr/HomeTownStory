using System.Collections.Generic;
using UnityEngine;

namespace HomeTownStory.World
{
    /// <summary>
    /// Compact road-graph A* route solver for the minimap and full-map GPS line.
    /// Builds its node graph once per region swap with reusable scratch buffers.
    /// </summary>
    public class GpsRouteSolver
    {
        private readonly List<Vector2> _nodes = new List<Vector2>(256);
        private readonly List<List<int>> _adj = new List<List<int>>(256);
        private readonly Dictionary<long, int> _quantizedLookup = new Dictionary<long, int>(256);

        private readonly List<int> _openSet = new List<int>(128);
        private float[] _gScore = new float[0];
        private float[] _fScore = new float[0];
        private int[] _cameFrom = new int[0];
        private bool[] _closed = new bool[0];
        private bool[] _inOpen = new bool[0];

        public int NodeCount => _nodes.Count;

        public void BuildGraph(TownRegionData region)
        {
            _nodes.Clear();
            _adj.Clear();
            _quantizedLookup.Clear();
            if (region == null || region.roads == null) return;

            for (int r = 0; r < region.roads.Count; r++)
            {
                var pts = region.roads[r].points;
                if (pts == null || pts.Length < 2) continue;
                int prevIdx = -1;
                for (int i = 0; i < pts.Length; i++)
                {
                    int curIdx = GetOrAddNode(pts[i]);
                    if (prevIdx >= 0 && prevIdx != curIdx)
                        AddEdge(prevIdx, curIdx);
                    prevIdx = curIdx;
                }
            }

            // Connect nearby endpoints from different segments (simple road junction weld)
            const float weldDistSq = 28f * 28f;
            for (int i = 0; i < _nodes.Count; i++)
            {
                for (int j = i + 1; j < _nodes.Count; j++)
                {
                    if ((_nodes[i] - _nodes[j]).sqrMagnitude <= weldDistSq)
                        AddEdge(i, j);
                }
            }

            int n = _nodes.Count;
            if (_gScore.Length < n)
            {
                _gScore = new float[n];
                _fScore = new float[n];
                _cameFrom = new int[n];
                _closed = new bool[n];
                _inOpen = new bool[n];
            }
        }

        public float SolveRoute(Vector3 startWorld, Vector3 destWorld, List<Vector2> outPathXZ)
        {
            outPathXZ.Clear();
            Vector2 sXZ = new Vector2(startWorld.x, startWorld.z);
            Vector2 dXZ = new Vector2(destWorld.x, destWorld.z);

            if (_nodes.Count < 2)
            {
                outPathXZ.Add(sXZ);
                outPathXZ.Add(dXZ);
                return Vector2.Distance(sXZ, dXZ);
            }

            int startNode = FindNearestNode(sXZ);
            int goalNode = FindNearestNode(dXZ);
            if (startNode < 0 || goalNode < 0 || startNode == goalNode)
            {
                outPathXZ.Add(sXZ);
                outPathXZ.Add(dXZ);
                return Vector2.Distance(sXZ, dXZ);
            }

            int n = _nodes.Count;
            for (int i = 0; i < n; i++)
            {
                _gScore[i] = float.MaxValue;
                _fScore[i] = float.MaxValue;
                _cameFrom[i] = -1;
                _closed[i] = false;
                _inOpen[i] = false;
            }

            _openSet.Clear();
            _gScore[startNode] = 0f;
            _fScore[startNode] = Vector2.Distance(_nodes[startNode], _nodes[goalNode]);
            _openSet.Add(startNode);
            _inOpen[startNode] = true;

            bool found = false;
            while (_openSet.Count > 0)
            {
                int bestPos = 0;
                int current = _openSet[0];
                float bestF = _fScore[current];
                for (int i = 1; i < _openSet.Count; i++)
                {
                    int cand = _openSet[i];
                    if (_fScore[cand] < bestF)
                    {
                        bestF = _fScore[cand];
                        current = cand;
                        bestPos = i;
                    }
                }

                if (current == goalNode)
                {
                    found = true;
                    break;
                }

                _openSet.RemoveAt(bestPos);
                _inOpen[current] = false;
                _closed[current] = true;

                var neighbors = _adj[current];
                for (int i = 0; i < neighbors.Count; i++)
                {
                    int nb = neighbors[i];
                    if (_closed[nb]) continue;
                    float tentative = _gScore[current] + Vector2.Distance(_nodes[current], _nodes[nb]);
                    if (tentative < _gScore[nb])
                    {
                        _cameFrom[nb] = current;
                        _gScore[nb] = tentative;
                        _fScore[nb] = tentative + Vector2.Distance(_nodes[nb], _nodes[goalNode]);
                        if (!_inOpen[nb])
                        {
                            _openSet.Add(nb);
                            _inOpen[nb] = true;
                        }
                    }
                }
            }

            outPathXZ.Add(sXZ);
            if (found)
            {
                int insertAt = outPathXZ.Count;
                int step = goalNode;
                int guard = 0;
                while (step >= 0 && guard++ < n)
                {
                    outPathXZ.Insert(insertAt, _nodes[step]);
                    step = _cameFrom[step];
                }
            }
            outPathXZ.Add(dXZ);

            float totalDist = 0f;
            for (int i = 1; i < outPathXZ.Count; i++)
                totalDist += Vector2.Distance(outPathXZ[i - 1], outPathXZ[i]);
            return totalDist;
        }

        private int GetOrAddNode(Vector2 p)
        {
            long key = QuantizeKey(p.x, p.y);
            if (_quantizedLookup.TryGetValue(key, out int existing))
                return existing;
            int id = _nodes.Count;
            _nodes.Add(p);
            _adj.Add(new List<int>(4));
            _quantizedLookup[key] = id;
            return id;
        }

        private void AddEdge(int a, int b)
        {
            if (!_adj[a].Contains(b)) _adj[a].Add(b);
            if (!_adj[b].Contains(a)) _adj[b].Add(a);
        }

        private int FindNearestNode(Vector2 p)
        {
            int best = -1;
            float bestSq = float.MaxValue;
            for (int i = 0; i < _nodes.Count; i++)
            {
                float dSq = (_nodes[i] - p).sqrMagnitude;
                if (dSq < bestSq)
                {
                    bestSq = dSq;
                    best = i;
                }
            }
            return best;
        }

        private static long QuantizeKey(float x, float z)
        {
            int qx = Mathf.RoundToInt(x / 6f);
            int qz = Mathf.RoundToInt(z / 6f);
            return ((long)qx << 32) ^ (uint)qz;
        }
    }
}
