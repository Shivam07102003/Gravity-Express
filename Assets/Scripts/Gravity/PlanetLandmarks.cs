using UnityEngine;

// Local-space visual landmarks. A planet's surface has radius 0.5.
internal static class PlanetLandmarks
{
    public static void Build(PlanetBody planet)
    {
        var root = planet.transform;
        var surface = planet.GetComponent<MeshRenderer>();
        if (!surface || !surface.sharedMaterial) return;

        void Shape(PrimitiveType type, Vector3 position, Vector3 scale, Color color, Quaternion rotation,
            bool collidable = false)
        {
            var shape = GameObject.CreatePrimitive(type);
            shape.name = "Surface landmark";
            shape.layer = root.gameObject.layer;
            var collider = shape.GetComponent<Collider>();
            if (!collidable)
            {
                collider.enabled = false;
                Object.Destroy(collider);
            }
            shape.transform.SetParent(root, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            shape.transform.localRotation = rotation;
            var renderer = shape.GetComponent<MeshRenderer>();
            // Use an instance so landmark render state cannot inherit a
            // transparent/surface override from the planet material.
            var landmarkMaterial = new Material(surface.sharedMaterial);
            landmarkMaterial.renderQueue = 2000; // Geometry / opaque
            if (landmarkMaterial.HasProperty("_Surface")) landmarkMaterial.SetFloat("_Surface", 0f);
            if (landmarkMaterial.HasProperty("_Blend")) landmarkMaterial.SetFloat("_Blend", 0f);
            if (landmarkMaterial.HasProperty("_AlphaClip")) landmarkMaterial.SetFloat("_AlphaClip", 0f);
            if (landmarkMaterial.HasProperty("_ZWrite")) landmarkMaterial.SetFloat("_ZWrite", 1f);
            renderer.material = landmarkMaterial;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", new Color(color.r, color.g, color.b, 1f));
            block.SetFloat("_Smoothness", .12f);
            renderer.SetPropertyBlock(block);
        }

        void Moon(float x, float y, float size, Color color)
            => Shape(PrimitiveType.Sphere, new Vector3(x,y,0), Vector3.one * size * .78f, Color.Lerp(color,Color.gray,.38f), Quaternion.identity);

        Color stoneDust = new Color(.54f,.48f,.41f);
        void Belt(float radius, float width, float tilt, Color color)
        {
            var belt = new GameObject("Planet ring");
            belt.transform.SetParent(root, false);
            belt.transform.localRotation = Quaternion.Euler(tilt, 0, tilt * .4f);
            const int segments = 64;
            var vertices = new Vector3[segments * 2];
            var indices = new int[segments * 12];
            for (int i = 0; i < segments; i++)
            {
                float angle = i * 2f * Mathf.PI / segments;
                var direction = new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                int a = i * 2, b = (a + 2) % vertices.Length;
                vertices[a] = direction * (radius - width / 2);
                vertices[a+1] = direction * (radius + width / 2);
                int[] faces = {a,b,a+1,b,b+1,a+1,a+1,b,a,a+1,b+1,b};
                faces.CopyTo(indices, i * 12);
            }
            var mesh = new Mesh { name = "Planet annulus", vertices = vertices, triangles = indices };
            var normals = new Vector3[vertices.Length];
            System.Array.Fill(normals, Vector3.up);
            mesh.normals = normals;
            belt.AddComponent<MeshFilter>().sharedMesh = mesh;
            belt.AddComponent<PlanetRingMesh>().mesh = mesh;
            var renderer = belt.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = surface.sharedMaterial;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", Color.Lerp(color, stoneDust, .6f) * .7f);
            block.SetTexture("_BaseMap", Texture2D.whiteTexture);
            renderer.SetPropertyBlock(block);
        }

        void Outcrops(int count, float height, float width, Color color, bool equatorial = false)
        {
            for (int i = 0; i < count; i++)
            {
                float variation = Mathf.Sin(i * 12.73f + count);
                float y = equatorial ? .18f * variation : 1 - 2f * (i + .5f) / count;
                float angle = equatorial ? 2 * Mathf.PI * i / count : 2.39996f * i;
                angle += .19f * variation;
                float r = Mathf.Sqrt(1-y*y);
                var normal = new Vector3(r*Mathf.Cos(angle), y, r*Mathf.Sin(angle));
                var tint = Color.Lerp(surface.sharedMaterial.GetColor("_BaseColor"), color, .16f);
                // Lift the crater/outcrop above the sphere to avoid z-fighting
                // and prevent the planet surface from showing through it.
                Shape(PrimitiveType.Sphere, normal * .515f,
                    new Vector3(width * 1.25f, .035f + height * .095f, width * .82f), tint,
                    Quaternion.FromToRotation(Vector3.up,normal), true);
            }
        }

        Color ice = new Color(.69f,.91f,1), gold = new Color(1,.74f,.25f),
            rust = new Color(.68f,.24f,.1f), stone = new Color(.48f,.43f,.4f),
            violet = new Color(.68f,.33f,.92f), pearl = new Color(.97f,.92f,.78f);
        switch (planet.name)
        {
            case "Planet_A": Moon(.83f,.12f,.18f,stone); break;
            case "Planet_B": Outcrops(9,.35f,.13f,rust); break;
            case "Planet_C": Outcrops(6,.48f,.12f,ice); break;
            case "Planet_D": Outcrops(19,.12f,.23f,stone); break;
            case "Planet_E": Belt(.79f,.085f,18,gold); break;
            case "Planet_F": Belt(.64f,.031f,78,violet); Belt(.78f,.027f,78,pearl); break;
            case "Planet_G": Moon(-.73f,.26f,.23f,pearl); Moon(.87f,-.14f,.13f,gold); break;
            case "Planet_H": Outcrops(7,.43f,.17f,violet,true); break;
            case "Planet_I": Outcrops(11,.23f,.09f,ice); break;
            case "Planet_J": Belt(.65f,.035f,60,ice); Moon(.89f,.22f,.27f,stone); break;
            case "Planet_K": Belt(.68f,.06f,28,gold); Belt(.81f,.038f,28,pearl); Belt(.90f,.018f,28,gold); break;
            case "Planet_L": Outcrops(12,.095f,.32f,pearl,true); break;
            case "Planet_M": Moon(-.68f,-.19f,.16f,ice); Belt(.89f,.02f,82,ice); break;
            case "Planet_N": Outcrops(4,.57f,.24f,stone); break;
            case "Planet_O": Moon(.75f,.05f,.11f,rust); Moon(.62f,.23f,.08f,stone); break;
            case "Planet_P": Outcrops(20,.27f,.065f,pearl,true); break;
            case "Planet_Q": Moon(.62f,.12f,.55f,rust); break;
            case "Planet_R": Belt(.71f,.065f,53,violet); Outcrops(5,.27f,.12f,pearl); break;
            case "Planet_S": Belt(.73f,.025f,0,stone); Belt(.81f,.025f,0,gold); break;
            case "Planet_T": Outcrops(3,.72f,.19f,ice,true); break;
            case "Planet_U": Outcrops(16,.24f,.12f,gold); break;
            case "Planet_V": Moon(-.73f,0,.39f,stone); Moon(.81f,0,.33f,rust); break;
            case "Planet_W": Belt(.66f,.055f,71,ice); Belt(.83f,.045f,71,ice); break;
            case "Planet_X": Outcrops(8,.3f,.25f,stone,true); break;
            case "Planet_Y": Belt(.86f,.12f,-32,gold); Moon(-.93f,.16f,.14f,pearl); break;
            case "Planet_Z": Outcrops(15,.38f,.055f,ice); break;
            case "Planet_AA": Moon(.67f,.31f,.21f,violet); Moon(-.81f,.09f,.13f,pearl); Moon(.11f,-.86f,.17f,rust); break;
            case "Planet_AB": Belt(.61f,.032f,40,pearl); Belt(.87f,.08f,40,stone); break;
            case "Planet_AC": Outcrops(6,.26f,.32f,pearl,true); break;
            case "Planet_AD": Moon(.54f,-.3f,.42f,ice); Belt(.85f,.027f,-62,pearl); break;
        }
    }
}
