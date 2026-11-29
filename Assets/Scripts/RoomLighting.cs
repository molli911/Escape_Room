using UnityEngine;

/// <summary>
/// Ceiling spot lights for the escape room.
/// </summary>
public class RoomLighting : MonoBehaviour
{
    void Start()
    {
        EnsureCeilingSpots();
    }

    void EnsureCeilingSpots()
    {
        if (GameObject.Find("RoomCeilingLights") != null)
            return;

        var root = new GameObject("RoomCeilingLights");

        Vector3[] positions =
        {
            new Vector3(-3.2f, 2.85f, -3.2f),
            new Vector3(3.2f, 2.85f, -3.2f),
            new Vector3(-3.2f, 2.85f, 3.0f),
            new Vector3(3.2f, 2.85f, 3.0f),
            new Vector3(0f, 2.85f, 0f),
            new Vector3(-1.5f, 2.85f, -5.5f),
        };

        for (int i = 0; i < positions.Length; i++)
            CreateSpot(root.transform, $"CeilingSpot_{i + 1}", positions[i]);
    }

    static void CreateSpot(Transform parent, string name, Vector3 position)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        var light = go.AddComponent<Light>();
        light.type = LightType.Spot;
        light.color = new Color(1f, 0.92f, 0.75f);
        light.intensity = 4.5f;
        light.range = 9f;
        light.spotAngle = 78f;
        light.innerSpotAngle = 42f;
        light.shadows = LightShadows.Soft;

        // Small visible fixture under the ceiling.
        var fixture = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        fixture.name = "Fixture";
        fixture.transform.SetParent(go.transform, false);
        fixture.transform.localPosition = new Vector3(0f, 0f, -0.05f);
        fixture.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        fixture.transform.localScale = new Vector3(0.18f, 0.04f, 0.18f);
        Object.Destroy(fixture.GetComponent<Collider>());

        var renderer = fixture.GetComponent<Renderer>();
        if (renderer != null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader) { color = new Color(0.85f, 0.85f, 0.8f) };
            renderer.sharedMaterial = mat;
        }
    }
}
