using System;
using UnityEngine;
using UnityEngine.Rendering;

// Lightweight world-space stars that make the route feel like it sits inside
// a galaxy instead of only showing stars on the skybox.
public sealed class GalaxyStarfield : MonoBehaviour
{
    [Min(100)] public int starCount = 1800;
    public float radius = 5200f;
    public float verticalThickness = 850f;
    public float minimumSize = 0.8f;
    public float maximumSize = 3.2f;

    private ParticleSystem particles;

    private void Start()
    {
        Build();
    }

    private void Build()
    {
        particles = gameObject.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = Mathf.Max(100, starCount);
        main.startLifetime = 100000f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(minimumSize, maximumSize);
        main.startColor = Color.white;

        var emission = particles.emission;
        emission.enabled = false;
        var shape = particles.shape;
        shape.enabled = false;

        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.alignment = ParticleSystemRenderSpace.View;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.material = CreateStarMaterial();

        var stars = new ParticleSystem.Particle[Mathf.Max(100, starCount)];
        var random = new System.Random(7319);
        for (int i = 0; i < stars.Length; i++)
        {
            float angle = (float)(random.NextDouble() * Math.PI * 2.0);
            float distance = Mathf.Sqrt((float)random.NextDouble()) * radius;
            float armOffset = Mathf.Sin(distance * .0045f) * .32f;
            float x = Mathf.Cos(angle + armOffset) * distance;
            float z = Mathf.Sin(angle + armOffset) * distance;
            float y = ((float)random.NextDouble() - .5f) * verticalThickness;
            stars[i].position = new Vector3(x, y, z);
            stars[i].startColor = StarColor(random);
            stars[i].startSize = Mathf.Lerp(minimumSize, maximumSize,
                (float)random.NextDouble());
            stars[i].remainingLifetime = 100000f;
            stars[i].startLifetime = 100000f;
        }

        particles.SetParticles(stars, stars.Length);
        particles.Play();
    }

    private static Color StarColor(System.Random random)
    {
        float tint = (float)random.NextDouble();
        return Color.Lerp(new Color(0.62f, 0.78f, 1f, 0.9f),
            new Color(1f, 0.86f, 0.62f, 0.95f), tint);
    }

    private static Material CreateStarMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
            ?? Shader.Find("Particles/Standard Unlit")
            ?? Shader.Find("Sprites/Default");
        Material material = new Material(shader) { name = "Galaxy Stars Material" };
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = 3000;
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", Color.white);
        return material;
    }
}
