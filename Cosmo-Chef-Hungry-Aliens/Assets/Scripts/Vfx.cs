using UnityEngine;

/// <summary>
/// Короткі спалахи частинок, що створюються кодом (без префабів і текстур).
///   Vfx.Burst("steam", position);
/// Види: steam (готово), smoke (згоріло), sparkle (оплата), chop (нарізка),
///       poof (поява клієнта), angry (відмова).
/// Коли художник зробить справжні ефекти, достатньо заповнити Vfx.Prefabs["steam"] = prefab:
/// тоді замість процедурного ефекту буде створено префаб.
/// </summary>
public static class Vfx
{
    public static readonly System.Collections.Generic.Dictionary<string, ParticleSystem> Prefabs =
        new System.Collections.Generic.Dictionary<string, ParticleSystem>();

    static Material _mat;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => _mat = null;

    // М'який круглий спрайт, згенерований кодом, щоб частинки не були квадратами
    static Material Mat
    {
        get
        {
            if (_mat != null) return _mat;

            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
                }
            tex.Apply();

            _mat = new Material(Shader.Find("Sprites/Default")) { mainTexture = tex };
            return _mat;
        }
    }

    public static void Burst(string kind, Vector3 position, Color? tint = null)
    {
        ParticleSystem prefab;
        if (Prefabs.TryGetValue(kind, out prefab) && prefab != null)
        {
            ParticleSystem inst = Object.Instantiate(prefab, position, Quaternion.identity);
            Object.Destroy(inst.gameObject, 5f);
            return;
        }

        // Параметри за видом
        int count; float speedMin, speedMax, sizeMin, sizeMax, life, gravity, angle;
        bool cone = true, shrink = false;
        Color color;

        switch (kind)
        {
            case "steam":
                count = 10; speedMin = 0.4f; speedMax = 0.9f; sizeMin = 0.10f; sizeMax = 0.20f;
                life = 1.0f; gravity = -0.08f; angle = 15f; color = new Color(1f, 1f, 1f, 0.55f);
                break;
            case "smoke":
                count = 18; speedMin = 0.4f; speedMax = 1.0f; sizeMin = 0.14f; sizeMax = 0.30f;
                life = 1.6f; gravity = -0.05f; angle = 22f; color = new Color(0.15f, 0.15f, 0.15f, 0.8f);
                break;
            case "sparkle":
                count = 16; speedMin = 1.5f; speedMax = 3.2f; sizeMin = 0.05f; sizeMax = 0.11f;
                life = 0.7f; gravity = 1.2f; angle = 180f; color = new Color(1f, 0.88f, 0.3f, 1f);
                cone = false; shrink = true;
                break;
            case "chop":
                count = 8; speedMin = 1.0f; speedMax = 2.2f; sizeMin = 0.03f; sizeMax = 0.06f;
                life = 0.5f; gravity = 2.5f; angle = 40f; color = new Color(0.6f, 0.9f, 0.4f, 1f);
                shrink = true;
                break;
            case "angry":
                count = 10; speedMin = 1.0f; speedMax = 2.0f; sizeMin = 0.06f; sizeMax = 0.12f;
                life = 0.7f; gravity = -0.3f; angle = 45f; color = new Color(1f, 0.3f, 0.25f, 1f);
                shrink = true;
                break;
            case "poof":
                count = 12; speedMin = 0.8f; speedMax = 1.8f; sizeMin = 0.12f; sizeMax = 0.25f;
                life = 0.6f; gravity = 0f; angle = 180f; color = new Color(0.9f, 0.9f, 1f, 0.7f);
                cone = false;
                break;
            default:
                return;
        }

        if (tint.HasValue) color = new Color(tint.Value.r, tint.Value.g, tint.Value.b, color.a);

        var go = new GameObject("VFX_" + kind);
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); // конус дивиться вгору

        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); // налаштовувати можна лише зупинену

        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 1f;
        main.maxParticles = 64;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.gravityModifier = gravity;
        main.startColor = color;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = cone ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Sphere;
        shape.radius = 0.05f;
        if (cone) shape.angle = angle;

        // Згасання за життя
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.4f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;

        // Дим і пара ростуть, іскри й крихти зменшуються
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f,
            shrink ? AnimationCurve.Linear(0f, 1f, 1f, 0f) : AnimationCurve.Linear(0f, 0.6f, 1f, 1.5f));

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sharedMaterial = Mat;

        ps.Play();
        Object.Destroy(go, life + 1.5f);
    }
}