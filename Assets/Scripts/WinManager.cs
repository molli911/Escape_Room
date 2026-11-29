using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WinManager : MonoBehaviour
{
    [SerializeField] GameObject winPanel;
    [SerializeField] TextMeshProUGUI winText;
    [SerializeField] string message = "WIN";
    [SerializeField] AudioClip winClip;

    bool won;

    void Start()
    {
        KeyInventory.ResetState();
        EnsureOutdoorEnvironment();
        ConfigureWinOverlay();

        if (FindFirstObjectByType<RoomSeal>() == null)
            gameObject.AddComponent<RoomSeal>();

        if (FindAnyObjectByType<GameCursorLock>() == null)
            gameObject.AddComponent<GameCursorLock>();

        if (FindAnyObjectByType<RoomLighting>() == null)
            gameObject.AddComponent<RoomLighting>();

        GameAudio.EnsureForestAmbience(transform);
        EnsureKeyHud();
    }

    void EnsureKeyHud()
    {
        if (FindFirstObjectByType<KeyUI>() != null)
            return;

        var keyCanvasGo = new GameObject("KeyWorldUI");
        var keyCanvas = keyCanvasGo.AddComponent<Canvas>();
        keyCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        keyCanvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();

        var keyTextGo = new GameObject("KeyLabel");
        keyTextGo.transform.SetParent(keyCanvasGo.transform, false);
        var keyLabel = keyTextGo.AddComponent<TextMeshProUGUI>();
        keyLabel.text = "Key: 0/1";
        keyLabel.fontSize = 42;
        keyLabel.alignment = TextAlignmentOptions.BottomLeft;
        keyLabel.color = new Color(0.85f, 0.95f, 1f);
        var keyLabelRt = keyTextGo.GetComponent<RectTransform>();
        keyLabelRt.anchorMin = new Vector2(0f, 0f);
        keyLabelRt.anchorMax = new Vector2(0f, 0f);
        keyLabelRt.pivot = new Vector2(0f, 0f);
        keyLabelRt.sizeDelta = new Vector2(420f, 90f);
        keyLabelRt.anchoredPosition = new Vector2(36f, 28f);

        var keyUi = keyCanvasGo.AddComponent<KeyUI>();
        // Assign via serialized field through reflection-free public setter pattern:
        keyUi.SetLabel(keyLabel);
    }

    public void ShowWin()
    {
        if (won)
            return;

        won = true;
        Debug.Log(message);

        if (winText != null)
            winText.text = "WIN\nKijutottál!";

        if (winPanel != null)
        {
            winPanel.SetActive(true);
            StartCoroutine(AnimateWinPanel());
        }

        PlayCelebrationSound();
        SpawnFireworks();
    }

    void ConfigureWinOverlay()
    {
        if (winPanel == null || winText == null)
            return;

        var canvas = winPanel.GetComponent<Canvas>();
        if (canvas != null)
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
        }

        var panelRect = winPanel.GetComponent<RectTransform>();
        if (panelRect != null)
        {
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            panelRect.localScale = Vector3.one;
        }

        winText.alignment = TextAlignmentOptions.Center;
        winText.fontSize = 110;
        winText.color = new Color(1f, 0.92f, 0.35f);

        var textRect = winText.rectTransform;
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.sizeDelta = new Vector2(1100f, 420f);
        textRect.anchoredPosition = Vector2.zero;
    }

    IEnumerator AnimateWinPanel()
    {
        var duration = 2.4f;
        var elapsed = 0f;
        var baseScale = Vector3.one;

        while (elapsed < duration && winText != null)
        {
            elapsed += Time.deltaTime;
            var pulse = 1f + Mathf.Sin(elapsed * 10f) * 0.08f;
            winText.rectTransform.localScale = baseScale * pulse;
            winText.color = Color.Lerp(
                new Color(1f, 0.85f, 0.2f),
                new Color(1f, 1f, 1f),
                (Mathf.Sin(elapsed * 12f) + 1f) * 0.5f);
            yield return null;
        }

        if (winText != null)
        {
            winText.rectTransform.localScale = Vector3.one;
            winText.color = new Color(1f, 0.95f, 0.4f);
        }
    }

    void PlayCelebrationSound()
    {
        if (winClip != null)
        {
            AudioSource.PlayClipAtPoint(winClip, Camera.main != null ? Camera.main.transform.position : Vector3.zero);
            return;
        }

        var audioObject = new GameObject("WinCelebrationAudio");
        var source = audioObject.AddComponent<AudioSource>();
        source.clip = BuildCelebrationClip();
        source.spatialBlend = 0f;
        source.Play();
        Destroy(audioObject, source.clip.length + 0.2f);
    }

    AudioClip BuildCelebrationClip()
    {
        const int sampleRate = 44100;
        const float length = 1.4f;
        var totalSamples = Mathf.CeilToInt(sampleRate * length);
        var samples = new float[totalSamples];

        for (int i = 0; i < totalSamples; i++)
        {
            var t = i / (float)sampleRate;
            var env = Mathf.Clamp01(1f - (t / length));
            var toneA = Mathf.Sin(2f * Mathf.PI * 523.25f * t);
            var toneB = Mathf.Sin(2f * Mathf.PI * 659.25f * t);
            var sparkle = Mathf.Sin(2f * Mathf.PI * 987.77f * t) * 0.25f;
            samples[i] = (toneA * 0.35f + toneB * 0.3f + sparkle) * env * 0.45f;
        }

        var clip = AudioClip.Create("WinCelebration", totalSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    void SpawnFireworks()
    {
        var cameraTransform = Camera.main != null ? Camera.main.transform : null;
        if (cameraTransform == null)
            return;

        CreateFirework(cameraTransform.position + cameraTransform.forward * 3.2f + cameraTransform.up * 1.1f + cameraTransform.right * -1.2f, new Color(1f, 0.4f, 0.15f));
        CreateFirework(cameraTransform.position + cameraTransform.forward * 3.2f + cameraTransform.up * 1.6f + cameraTransform.right * 1.2f, new Color(1f, 0.85f, 0.2f));
        CreateFirework(cameraTransform.position + cameraTransform.forward * 3.8f + cameraTransform.up * 0.7f, new Color(0.4f, 0.9f, 1f));
    }

    void CreateFirework(Vector3 position, Color color)
    {
        var go = new GameObject("WinFirework");
        go.transform.position = position;
        var particles = go.AddComponent<ParticleSystem>();

        var main = particles.main;
        main.duration = 1.2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.6f, 3.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
        main.startColor = color;
        main.maxParticles = 120;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 45) });

        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.1f;

        var colorOverLifetime = particles.colorOverLifetime;
        colorOverLifetime.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(color, 0f), new GradientColorKey(Color.white, 0.55f), new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.65f), new GradientAlphaKey(0f, 1f) });
        colorOverLifetime.color = gradient;

        var trails = particles.trails;
        trails.enabled = true;
        trails.lifetime = 0.15f;

        particles.Play();
        Destroy(go, 2f);
    }

    void EnsureOutdoorEnvironment()
    {
        if (GameObject.Find("OutdoorEnvironment") != null)
            return;

        var root = new GameObject("OutdoorEnvironment");

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "OutdoorGround";
        ground.transform.SetParent(root.transform, false);
        ground.transform.position = new Vector3(0f, -0.02f, -15f);
        ground.transform.localScale = new Vector3(25f, 1f, 25f);

        var groundRenderer = ground.GetComponent<Renderer>();
        if (groundRenderer != null)
            groundRenderer.sharedMaterial = CreateMaterial(new Color(0.22f, 0.38f, 0.2f));

        var random = new System.Random(12345);
        for (int i = 0; i < 80; i++)
        {
            Vector3 position;
            do
            {
                position = new Vector3(
                    RandomRange(random, -45f, 45f),
                    0f,
                    RandomRange(random, -55f, 35f));
            } while (position.x > -8f && position.x < 8f && position.z > -10f && position.z < 8f);

            CreateSimpleTree(root.transform, position, RandomRange(random, 0.85f, 1.45f), i);
        }
    }

    void CreateSimpleTree(Transform parent, Vector3 position, float scale, int index)
    {
        var tree = new GameObject($"OutdoorTree_{index + 1}");
        tree.transform.SetParent(parent, false);
        tree.transform.position = position;

        var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Trunk";
        trunk.transform.SetParent(tree.transform, false);
        trunk.transform.localPosition = new Vector3(0f, 1.2f * scale, 0f);
        trunk.transform.localScale = new Vector3(0.22f, 1.2f * scale, 0.22f);
        var trunkRenderer = trunk.GetComponent<Renderer>();
        if (trunkRenderer != null)
            trunkRenderer.sharedMaterial = CreateMaterial(new Color(0.35f, 0.24f, 0.14f));

        var leaves = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        leaves.name = "Leaves";
        leaves.transform.SetParent(tree.transform, false);
        leaves.transform.localPosition = new Vector3(0f, 3.1f * scale, 0f);
        leaves.transform.localScale = Vector3.one * (1.9f * scale);
        var leavesRenderer = leaves.GetComponent<Renderer>();
        if (leavesRenderer != null)
            leavesRenderer.sharedMaterial = CreateMaterial(new Color(0.18f, 0.46f, 0.2f));
    }

    Material CreateMaterial(Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var material = new Material(shader);
        material.color = color;
        return material;
    }

    float RandomRange(System.Random random, float min, float max)
    {
        return min + (float)random.NextDouble() * (max - min);
    }
}
