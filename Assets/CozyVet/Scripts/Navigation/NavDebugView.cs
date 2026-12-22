using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace CozyVet
{
    /// <summary>
    /// Sunum modu: Yürünebilir NavMesh'i mavi, ajanların hesapladığı rotaları sarı çizer.
    /// Ayarlar > "AI rotalarını göster" ile açılır.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class NavDebugView : MonoBehaviour
    {
        public Material lineMaterial;
        public bool Visible { get; private set; }

        readonly List<LineRenderer> lines = new List<LineRenderer>();
        Mesh mesh;
        float nextRefresh;

        void Awake()
        {
            mesh = new Mesh();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            GetComponent<MeshRenderer>().sortingOrder = -800;
            SetVisible(false);
        }

        void OnDestroy() => Destroy(mesh);

        public void SetVisible(bool on)
        {
            Visible = on;
            GetComponent<MeshRenderer>().enabled = on;
            foreach (LineRenderer line in lines) line.enabled = on;
        }

        void LateUpdate()
        {
            if (!Visible) return;

            if (Time.time >= nextRefresh)
            {
                nextRefresh = Time.time + 0.25f;
                NavMeshTriangulation nav = NavMesh.CalculateTriangulation();
                var colors = new Color[nav.vertices.Length];
                for (int i = 0; i < colors.Length; i++) colors[i] = new Color(0.1f, 0.5f, 1f, 0.38f);
                mesh.Clear();
                mesh.vertices = nav.vertices;
                mesh.colors = colors;
                mesh.triangles = nav.indices;
            }

            int used = 0;
            foreach (AgentBody body in AgentBody.All)
            {
                if (!body.Agent.enabled || !body.Agent.hasPath) continue;
                LineRenderer line = GetLine(used++);
                Vector3[] corners = body.Agent.path.corners;
                line.positionCount = corners.Length;
                line.SetPositions(corners);
                line.startColor = line.endColor = body.Data.isPet ? new Color(1f, 0.45f, 0.75f) : new Color(1f, 0.85f, 0.1f);
            }
            for (int i = used; i < lines.Count; i++) lines[i].positionCount = 0;
        }

        LineRenderer GetLine(int index)
        {
            while (lines.Count <= index)
            {
                var go = new GameObject("Rota");
                go.transform.SetParent(transform, false);
                var line = go.AddComponent<LineRenderer>();
                line.sharedMaterial = lineMaterial;
                line.widthMultiplier = 0.06f;
                line.numCapVertices = line.numCornerVertices = 4;
                line.sortingOrder = 900;
                lines.Add(line);
            }
            return lines[index];
        }
    }
}
