using UnityEngine;

public class PlanetMinimap : MonoBehaviour
{
    [SerializeField] private DeliveryZone deliveryZone;
    private PlanetBody[] planets;
    private Color[] colors;
    private Bounds layout;
    private static readonly Color PlayerColor = new Color(1f, .92f, .25f);

    private static float Width => Mathf.Min(180f, Screen.width * .36f);
    public static float Bottom => 10f + Width * .66f;

    private void Start()
    {
        planets = FindObjectsByType<PlanetBody>(FindObjectsSortMode.None);
        colors = new Color[planets.Length];
        layout = new Bounds(transform.position, Vector3.zero);
        for (int i = 0; i < planets.Length; i++)
        {
            var planet = planets[i];
            layout.Encapsulate(new Bounds(planet.Center, Vector3.one * planet.SurfaceRadius * 2f));
            var material = planet.GetComponent<MeshRenderer>()?.sharedMaterial;
            colors[i] = material != null && material.HasProperty("_BaseColor")
                ? Color.Lerp(material.GetColor("_BaseColor"), Color.white, .2f) : Color.white;
        }
    }

    private void OnGUI()
    {
        if (planets == null || Time.timeScale == 0f || Event.current.type != EventType.Repaint) return;
        var previous = GUI.color;
        var panel = new Rect(10, 10, Width, Bottom - 10);
        Fill(panel, new Color(.025f, .04f, .07f, .9f));
        GUI.color = Color.white;
        GUI.Label(new Rect(18, 12, 90, 20), "Planet map");
        GUI.color = PlayerColor;
        GUI.Label(new Rect(panel.xMax - 48, 12, 46, 20), "+ You");

        Rect plot = new Rect(panel.x + 10, panel.y + 26, panel.width - 20, panel.height - 48);
        Bounds visible = layout;
        visible.Encapsulate(transform.position);
        float scale = Mathf.Min(plot.width / Mathf.Max(1, visible.size.x),
            plot.height / Mathf.Max(1, visible.size.z));
        Vector2 Project(Vector3 world) => plot.center + new Vector2(
            world.x - visible.center.x, visible.center.z - world.z) * scale;

        for (int i = 0; i < planets.Length; i++)
        {
            var p = Project(planets[i].Center);
            float size = Mathf.Clamp(planets[i].SurfaceRadius * 2 * scale, 3, 8);
            Fill(new Rect(p.x-size/2, p.y-size/2, size, size), colors[i]);
        }
        var destination = deliveryZone != null ? deliveryZone.Destination : null;
        if (destination != null)
        {
            Vector2 target = Project(destination.Center);
            Fill(new Rect(target.x - 5, target.y - 5, 10, 10), DeliveryZone.MarkerColor);
            Fill(new Rect(target.x - 3, target.y - 3, 6, 6), new Color(.025f, .04f, .07f));
            GUI.color = DeliveryZone.MarkerColor;
            GUI.Label(new Rect(18, panel.yMax - 20, 100, 20), "□ Delivery");
        }
        Vector2 player = Project(transform.position);
        Fill(new Rect(player.x-5, player.y-1, 11, 3), PlayerColor);
        Fill(new Rect(player.x-1, player.y-5, 3, 11), PlayerColor);
        GUI.color = previous;
    }

    private static void Fill(Rect rect, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
    }
}
