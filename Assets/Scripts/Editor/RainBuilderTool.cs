using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Mouse > Build Streak Rain.
/// Rebuilds Assets/Content/Environment/Rain.prefab as flat streak rain:
///  - "Rain" system    = near layer: long, bright streaks that collide with the world and spawn splashes
///  - child "RainFar"  = far layer: short, dim streaks, no collision, sorted further back
///  - child "Splash"   = collision sub-emitter: 2-4 single-pixel droplets that hop up and fall
/// All streaks share one angle (Wind) and are 1 particle-size wide (StartSize, same as the old 1px drops).
/// No fades, no size curves: flat colours from Mouse-Working.gpl. Undo = revert the prefab in git.
/// Tweak the constants below, then run the menu item again (it rebuilds from scratch each time).
/// </summary>
public static class RainBuilderTool
{
    const string PrefabPath = "Assets/Content/Environment/Rain.prefab";

    // Shared
    const float StartSize = 0.05f;              // streak width (the old drop size, ~1px)
    static readonly Vector2 Wind = new Vector2(0.12f, -1f); // slant: x per unit of fall

    // Near layer
    const float NearSpeed = 32f;
    const float NearLength = 16f;               // streak length in multiples of width (~16px)
    const float NearRate = 900f;
    const float NearLifetime = 3f;
    static readonly Color NearColour = Hex("acb6cc");
    const int NearSortingOrder = 1200;

    // Far layer
    const float FarSpeed = 20f;
    const float FarLength = 8f;                 // ~8px
    const float FarRate = 1400f;
    const float FarLifetime = 4f;
    static readonly Color FarColour = Hex("5d6878");
    const int FarSortingOrder = 100;            // put this behind the play layer / in front of the far backdrop

    // Splash
    static readonly Color SplashColour = Hex("acb6cc");
    const float SplashSpeedMin = 1.5f, SplashSpeedMax = 3f;
    const float SplashLifetime = 0.2f;
    const short SplashMin = 2, SplashMax = 4;
    const float SplashChance = 0.5f;            // fraction of near drops that splash
    static readonly string[] CollideLayers = { "Environment", "Obstacle", "Doors", "Glass" }; // missing names are ignored; none found = Everything

    [MenuItem("Tools/Mouse/Build Streak Rain")]
    static void Build()
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            // The particle system may be on the root or on a "Rain" child
            var nearPs = root.GetComponent<ParticleSystem>();
            if (nearPs == null)
            {
                var t = root.transform.Find("Rain");
                nearPs = t != null ? t.GetComponent<ParticleSystem>() : root.GetComponentInChildren<ParticleSystem>(true);
            }
            if (nearPs == null) { Debug.LogError("RainBuilderTool: no ParticleSystem in " + PrefabPath); return; }
            var nearGo = nearPs.gameObject;

            // Clear generated children from a previous run
            foreach (var n in new[] { "RainFar", "Splash" })
                for (var c = nearGo.transform.Find(n); c != null; c = nearGo.transform.Find(n))
                    Object.DestroyImmediate(c.gameObject);

            ConfigureStreaks(nearPs, NearSpeed, NearLength, NearRate, NearLifetime, NearColour, NearSortingOrder);

            // Far layer = copy of the near system (keeps the emitter box), then retuned
            var far = Object.Instantiate(nearGo, nearGo.transform);
            far.name = "RainFar";
            far.transform.localPosition = Vector3.zero;
            far.transform.localRotation = Quaternion.identity;
            far.transform.localScale = Vector3.one;
            var farPs = far.GetComponent<ParticleSystem>();
            ConfigureStreaks(farPs, FarSpeed, FarLength, FarRate, FarLifetime, FarColour, FarSortingOrder);
            var farCol = farPs.collision; farCol.enabled = false;
            var farSub = farPs.subEmitters; farSub.enabled = false;

            // Splash sub-emitter
            var splashGo = new GameObject("Splash");
            splashGo.transform.SetParent(nearGo.transform, false);
            var splash = splashGo.AddComponent<ParticleSystem>();
            ConfigureSplash(splash, nearGo.GetComponent<ParticleSystemRenderer>());

            // Near collides with the world and spawns splashes
            var col = nearPs.collision;
            col.enabled = true;
            col.type = ParticleSystemCollisionType.World;
            col.mode = ParticleSystemCollisionMode.Collision2D;
            col.lifetimeLoss = 1f;
            col.bounce = 0f;
            col.quality = ParticleSystemCollisionQuality.Medium;
            col.collidesWith = Mask();
            col.sendCollisionMessages = false;

            var sub = nearPs.subEmitters;
            sub.enabled = true;
            while (sub.subEmittersCount > 0) sub.RemoveSubEmitter(0);
            sub.AddSubEmitter(splash, ParticleSystemSubEmitterType.Collision,
                ParticleSystemSubEmitterProperties.InheritNothing, SplashChance);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log("RainBuilderTool: rebuilt " + PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void ConfigureStreaks(ParticleSystem ps, float speed, float length, float rate, float lifetime, Color colour, int order)
    {
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = true;            // Level.RainOn/RainOff toggles the GameObject
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = lifetime;
        main.startSpeed = 0f;
        main.startSize = StartSize;
        main.startColor = colour;
        main.gravityModifier = 0f;
        main.maxParticles = Mathf.CeilToInt(rate * lifetime * 1.1f);

        var em = ps.emission; em.rateOverTime = rate;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        Vector2 v = Wind.normalized * speed;
        vel.x = v.x; vel.y = v.y; vel.z = 0f;

        // Flat: no fades or size curves
        var col = ps.colorOverLifetime; col.enabled = false;
        var size = ps.sizeOverLifetime; size.enabled = false;
        var noise = ps.noise; noise.enabled = false;

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.cameraVelocityScale = 0f;
        r.velocityScale = 0f;
        r.lengthScale = length;
        r.sortingOrder = order;
    }

    static void ConfigureSplash(ParticleSystem ps, ParticleSystemRenderer source)
    {
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(SplashLifetime * 0.6f, SplashLifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(SplashSpeedMin, SplashSpeedMax);
        main.startSize = StartSize;
        main.startColor = SplashColour;
        main.gravityModifier = 1.5f;
        main.maxParticles = 2000;

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, SplashMin, SplashMax) });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 35f;
        shape.radius = 0.01f;
        shape.rotation = new Vector3(-90f, 0f, 0f); // spray upward (+Y)

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sharedMaterial = source.sharedMaterial;
        r.sortingLayerID = source.sortingLayerID;
        r.sortingOrder = source.sortingOrder;
    }

    static LayerMask Mask()
    {
        int m = 0;
        foreach (var n in CollideLayers) { int l = LayerMask.NameToLayer(n); if (l >= 0) m |= 1 << l; }
        return m == 0 ? (LayerMask)~0 : (LayerMask)m;
    }

    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
}
