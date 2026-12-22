using System.Collections;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace CozyVet
{
    /// <summary>
    /// 2D NavMesh yöneticisi. NavMeshSurface X ekseninde -90 derece döndürülmüştür;
    /// böylece yürünebilir yüzey XZ yerine XY (2D) düzleminde pişirilir (bake).
    /// </summary>
    [RequireComponent(typeof(NavMeshSurface))]
    public class ClinicNavigation : MonoBehaviour
    {
        NavMeshSurface surface;

        void Awake()
        {
            surface = GetComponent<NavMeshSurface>();
            surface.BuildNavMesh();
        }

        /// <summary>DYNAMIC BAKING: Yeni koltuk eklenince NavMesh'i oyun sırasında yeniden pişirir.</summary>
        public IEnumerator Rebake()
        {
            yield return surface.UpdateNavMesh(surface.navMeshData);
        }

        /// <summary>İki nokta arasında kesintisiz bir rota var mı?</summary>
        public static bool IsReachable(Vector2 from, Vector2 to)
        {
            var path = new NavMeshPath();
            return NavMesh.CalculatePath(AgentBody.ClosestOnNavMesh(from), AgentBody.ClosestOnNavMesh(to),
                       NavMesh.AllAreas, path)
                   && path.status == NavMeshPathStatus.PathComplete;
        }
    }
}
