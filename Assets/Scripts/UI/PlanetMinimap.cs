using UnityEngine;

// Stylised route map inspired by the galaxy-map reference. It stays driven by
// the real PlanetBody positions, so it remains useful when the level changes.
public class PlanetMinimap : MonoBehaviour
{
    [SerializeField] private KeyCode legendToggleKey = KeyCode.L;
    [SerializeField] private KeyCode mapToggleKey = KeyCode.M;

    private PlanetBody[] planets;
    private RouteAsteroidBelt[] routeBelts;
    private Color[] colors;
    private Bounds layout;
    private bool showLegend = true;
    private bool showMap = true;
    private float nextPlanetRefresh;

    private static readonly Color Panel = new Color(.015f, .025f, .075f, .93f);
    private static readonly Color Belt = new Color(1f, .22f, .12f, .9f);
    private static readonly Color PlayerColor = new Color(1f, .92f, .25f);
    private static readonly Color PickupColor = new Color(.25f, .95f, 1f);
    private static readonly Color DeliveryColor = new Color(1f, .62f, .18f);

    private static float Width => Mathf.Min(560f, Mathf.Max(300f, Screen.width * .44f));
    private static float Height => Mathf.Min(350f, Width * .63f);
    private static float LegendGap => 8f;
    private static float LegendHeight => 74f;
    public static float Bottom => 10f + Height + LegendGap + LegendHeight;

    private void Start()
    {
        RefreshRouteBelts();
        RebuildPlanetMap(FindObjectsByType<PlanetBody>());
        nextPlanetRefresh = Time.time + 1f;
    }

    private void Update()
    {
        if (Input.GetKeyDown(legendToggleKey)) showLegend = !showLegend;
        if (Input.GetKeyDown(mapToggleKey)) showMap = !showMap;
        if (Time.time >= nextPlanetRefresh)
        {
            RefreshRouteBelts();
            PlanetBody[] current = FindObjectsByType<PlanetBody>();
            // PlanetAutoManager can reposition the delivery endpoint after
            // this component's Start, so refresh positions as well as count.
            RebuildPlanetMap(current);
            nextPlanetRefresh = Time.time + 1f;
        }
    }

    private void RefreshRouteBelts()
    {
        routeBelts = FindObjectsByType<RouteAsteroidBelt>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);
    }

    private void RebuildPlanetMap(PlanetBody[] current)
    {
        int mapCount = CountMapPlanets(current);
        planets = new PlanetBody[mapCount];
        colors = new Color[planets.Length];
        layout = new Bounds(transform.position, Vector3.zero);
        int mapIndex = 0;
        for (int sourceIndex = 0; sourceIndex < current.Length; sourceIndex++)
        {
            PlanetBody planet = current[sourceIndex];
            if (!IsMapPlanet(planet)) continue;
            planets[mapIndex] = planet;
            layout.Encapsulate(new Bounds(planet.Center, Vector3.one * planet.SurfaceRadius * 2f));
            Renderer renderer = planet.GetComponent<MeshRenderer>();
            Material material = renderer != null ? renderer.sharedMaterial : null;
            colors[mapIndex] = material != null && material.HasProperty("_BaseColor")
                ? Color.Lerp(material.GetColor("_BaseColor"), Color.white, .18f)
                : new Color(.42f, .7f, .9f);
            mapIndex++;
        }
    }

    private void OnGUI()
    {
        if (!showMap || planets == null || Time.timeScale == 0f || Event.current.type != EventType.Repaint) return;

        Rect panel = new Rect(10f, 10f, Width, Height);
        Fill(panel, Panel);
        DrawFrame(panel, new Color(.22f, .55f, .8f, .55f));

        Rect plot = new Rect(panel.x + 10, panel.y + 10, panel.width - 20, panel.height - 20);
        Bounds visible = layout;
        visible.Encapsulate(transform.position);
        if (routeBelts != null)
        {
            for (int i = 0; i < routeBelts.Length; i++)
            {
                RouteAsteroidBelt belt = routeBelts[i];
                if (belt == null) continue;
                visible.Encapsulate(new Bounds(
                    belt.transform.position,
                    new Vector3(belt.beltRadius * 2f, 1f, belt.beltRadius * 2f)));
            }
        }
        float scale = Mathf.Min(plot.width / Mathf.Max(1f, visible.size.x), plot.height / Mathf.Max(1f, visible.size.z));
        System.Func<Vector3, Vector2> project = world => plot.center + new Vector2(world.x - visible.center.x, visible.center.z - world.z) * scale;

        if (routeBelts != null)
            for (int i = 0; i < routeBelts.Length; i++)
            {
                RouteAsteroidBelt belt = routeBelts[i];
                if (belt == null) continue;
                Vector2 center = project(belt.transform.position);
                float outerRadius = belt.beltRadius * scale;
                float innerRadius = Mathf.Max(2f, belt.beltRadius - belt.beltWidth) * scale;
                DrawOrbit(center, outerRadius, new Color(Belt.r, Belt.g, Belt.b, .8f), 2.5f);
                DrawOrbit(center, innerRadius, new Color(Belt.r, Belt.g, Belt.b, .42f), 1f);
            }

        EnsureDotTexture();
        for (int i = 0; i < planets.Length; i++)
        {
            Vector2 point = project(planets[i].Center);
            // Keep every route planet readable after the world is spread out.
            DrawDot(point, Mathf.Clamp(planets[i].SurfaceRadius * 2f * scale, 7f, 12f), colors[i]);
        }

        Package package = FindAnyObjectByType<Package>();
        PlanetBody pickupPlanet = package != null ? FindNearestPlanet(package.transform.position) : null;
        DeliveryZone delivery = FindAnyObjectByType<DeliveryZone>();
        PlanetBody deliveryPlanet = delivery != null ? delivery.Destination : null;
        if (pickupPlanet != null)
            DrawOrbit(project(pickupPlanet.Center), 10f, PickupColor);
        if (deliveryPlanet != null)
            DrawOrbit(project(deliveryPlanet.Center), 10f, DeliveryColor);

        Vector2 player = project(transform.position);
        PlanetBody currentPlanet = FindNearestPlanet(transform.position);
        if (currentPlanet != null)
        {
            Vector2 currentPoint = project(currentPlanet.Center);
            DrawOrbit(currentPoint, 13f, PlayerColor);
        }
        DrawDot(player, 9f, PlayerColor);
        if (showLegend)
        {
            Rect legend = new Rect(panel.x, panel.yMax + LegendGap, 520f, LegendHeight);
            Fill(legend, new Color(.02f, .035f, .09f, .94f));
            DrawFrame(legend, new Color(.22f, .55f, .8f, .55f));
            GUI.color = Color.white;
            GUI.Label(new Rect(legend.x + 12, legend.y + 7, 100, 18), "LEGEND");
            GUI.color = PlayerColor;
            GUI.Label(new Rect(legend.x + 82, legend.y + 7, 78, 18), "✦ YOU");
            GUI.color = new Color(.7f, .85f, 1f);
            GUI.Label(new Rect(legend.x + 160, legend.y + 7, 130, 18), "● PLANET");
            GUI.color = new Color(1f, .82f, .68f);
            GUI.Label(new Rect(legend.x + 12, legend.y + 28, 110, 18), "◯ ORBIT");
            GUI.color = Belt;
            GUI.Label(new Rect(legend.x + 122, legend.y + 28, 170, 18), "· ASTEROID BELT");
            GUI.color = PickupColor;
            GUI.Label(new Rect(legend.x + 300, legend.y + 7, 110, 18), "◆ PICKUP");
            GUI.color = DeliveryColor;
            GUI.Label(new Rect(legend.x + 410, legend.y + 7, 110, 18), "◆ DELIVERY");
        }
        GUI.color = Color.white;
    }

    private static Texture2D dotTexture;

    private static void EnsureDotTexture()
    {
        if (dotTexture != null) return;
        dotTexture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        dotTexture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                float dx = x - 15.5f;
                float dy = y - 15.5f;
                dotTexture.SetPixel(x, y, dx * dx + dy * dy <= 15.5f * 15.5f ? Color.white : Color.clear);
            }
        }
        dotTexture.Apply();
    }

    private static void DrawDot(Vector2 center, float size, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(new Rect(center.x - size * .5f, center.y - size * .5f, size, size), dotTexture);
    }

    private static void DrawOrbit(Vector2 center, float radius, Color color, float width = 1f)
    {
        const int segments = 28;
        for (int i = 0; i < segments; i++)
        {
            float a0 = i * Mathf.PI * 2f / segments;
            float a1 = (i + .75f) * Mathf.PI * 2f / segments;
            DrawLine(center + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * radius, center + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * radius, color, width);
        }
    }

    private static void DrawLine(Vector2 start, Vector2 end, Color color, float width)
    {
        Vector2 delta = end - start;
        float length = delta.magnitude;
        if (length < .5f) return;
        Matrix4x4 matrix = GUI.matrix;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, start);
        GUI.color = color;
        GUI.DrawTexture(new Rect(start.x, start.y - width * .5f, length, width), Texture2D.whiteTexture);
        GUI.matrix = matrix;
    }

    private static void Fill(Rect rect, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
    }

    private static void DrawFrame(Rect rect, Color color)
    {
        Fill(new Rect(rect.x, rect.y, rect.width, 1), color);
        Fill(new Rect(rect.x, rect.yMax - 1, rect.width, 1), color);
        Fill(new Rect(rect.x, rect.y, 1, rect.height), color);
        Fill(new Rect(rect.xMax - 1, rect.y, 1, rect.height), color);
    }

    private PlanetBody FindNearestPlanet(Vector3 position)
    {
        PlanetBody nearest = null;
        float nearestDistance = float.MaxValue;
        for (int i = 0; i < planets.Length; i++)
        {
            float distance = Vector3.Distance(position, planets[i].Center);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = planets[i];
            }
        }
        return nearest;
    }

    private static bool IsMapPlanet(PlanetBody planet)
    {
        return planet != null && !planet.name.Contains("_Moon_");
    }

    private static int CountMapPlanets(PlanetBody[] candidates)
    {
        int count = 0;
        for (int i = 0; i < candidates.Length; i++)
            if (IsMapPlanet(candidates[i])) count++;
        return count;
    }

}
