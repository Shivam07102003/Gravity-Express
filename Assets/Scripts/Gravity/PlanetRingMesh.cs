using UnityEngine;

internal sealed class PlanetRingMesh : MonoBehaviour
{
    internal Mesh mesh;
    private void OnDestroy() => Destroy(mesh);
}
