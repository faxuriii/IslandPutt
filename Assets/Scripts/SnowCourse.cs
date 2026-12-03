using UnityEngine;

// The imported course contains separate meshes for the green, rails and cup.
[DefaultExecutionOrder(-500)]
public class SnowCourse : MonoBehaviour
{
    public PhysicsMaterial green, wall;
    public MiniGolfShotController ball;

    readonly System.Collections.Generic.List<Collider> circuito = new System.Collections.Generic.List<Collider>();
    Vector3 centroHoyo;
    float radioHoyo;
    Material materialNieve, nievePista;
    Texture2D copo;

    // Mismo patrón espacial y ciclo de deshielo que NievePista.shader.
    static float Celda(int x, int y)
    {
        unchecked
        {
            uint h = (uint)x * 73856093u ^ (uint)y * 19349663u;
            h = (h ^ (h >> 16)) * 0x7feb352du;
            h = (h ^ (h >> 15)) * 0x846ca68bu;
            return ((h ^ (h >> 16)) & 65535u) / 65535f;
        }
    }

    static float Ruido(Vector2 p)
    {
        int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y);
        float u = Mathf.SmoothStep(0, 1, p.x - x);
        float v = Mathf.SmoothStep(0, 1, p.y - y);
        return Mathf.Lerp(Mathf.Lerp(Celda(x, y), Celda(x + 1, y), u),
            Mathf.Lerp(Celda(x, y + 1), Celda(x + 1, y + 1), u), v);
    }

    public float Cobertura(RaycastHit suelo)
    {
        if (suelo.collider.sharedMaterial != green) return 0f;
        Vector2 p = new Vector2(suelo.point.x, suelo.point.z);
        float relieve = .66f * Ruido(p * .24f) + .24f * Ruido(p * .71f) + .10f * Ruido(p * 2.1f);
        float fase = Time.timeSinceLevelLoad * .15708f + 1.6f * (Ruido(p * .035f) - .5f);
        float espesor = .57f * (.5f - .5f * Mathf.Cos(fase));
        float nieve = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(relieve - .08f, relieve + .09f, espesor));
        return nieve * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, .7f, suelo.normal.y))
            * Mathf.SmoothStep(0, 1, espesor / .12f);
    }

    public bool SobreCircuito(Vector3 posicion, float radio)
    {
        // La abertura del hoyo también forma parte del campo.
        Vector3 delta = posicion - centroHoyo;
        if (delta.x * delta.x + delta.z * delta.z <= radioHoyo * radioHoyo && delta.y >= -radioHoyo)
            return true;
        foreach (var collider in circuito)
        {
            var bounds = collider.bounds;
            var origen = new Vector3(posicion.x, bounds.max.y + 1f, posicion.z);
            if (collider.Raycast(new Ray(origen, Vector3.down), out var hit, bounds.size.y + 2f) &&
                posicion.y >= hit.point.y - radio * 2f) return true;
        }
        return false;
    }

    ParticleSystem CrearEmisor(Vector3 centro, Vector3 volumen, int cantidad, float tamano)
    {
        var nube = new GameObject("Nevada");
        nube.transform.position = centro;
        var ps = nube.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startSpeed = 0f;
        main.startLifetime = 5f;
        main.startSize = new ParticleSystem.MinMaxCurve(tamano * .45f, tamano);
        main.maxParticles = cantidad;
        main.prewarm = true;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = volumen;
        var emission = ps.emission;
        emission.rateOverTime = cantidad / 5f;
        var viento = ps.velocityOverLifetime;
        viento.enabled = true;
        viento.space = ParticleSystemSimulationSpace.World;
        viento.x = new ParticleSystem.MinMaxCurve(.35f, .9f);
        viento.y = new ParticleSystem.MinMaxCurve(-3.8f, -2.5f);
        viento.z = new ParticleSystem.MinMaxCurve(-.25f, .35f);
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.alphaKeys = new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.92f, .12f),
            new GradientAlphaKey(.92f, .85f), new GradientAlphaKey(0, 1) };
        fade.color = gradient;
        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = materialNieve;
        renderer.maxParticleSize = .014f;
        ps.Play();
        return ps;
    }

    void CrearNevada(Transform course)
    {
        copo = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                copo.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((7.5f - Vector2.Distance(new Vector2(x,y), new Vector2(7.5f,7.5f))) / 2f)));
        copo.Apply();
        materialNieve = new Material(Shader.Find("Sprites/Default"));
        materialNieve.mainTexture = copo;
        var limites = new Bounds(ball.salida.position, Vector3.zero);
        foreach (var renderer in course.GetComponentsInChildren<MeshRenderer>())
            limites.Encapsulate(renderer.bounds);
        // Distribución global y una segunda capa de copos pequeños alrededor del tiro.
        CrearEmisor(limites.center + Vector3.up * 17f,
            limites.size + new Vector3(26, 42, 26), 26000, .32f);
        emisor = CrearEmisor(ball.salida.position + Vector3.up * 12f,
            new Vector3(46, 18, 46), 3100, .18f).transform;
    }

    Transform emisor;
    void LateUpdate()
    {
        if (emisor != null) emisor.position = ball.transform.position + Vector3.up * 12f;
        if (nievePista != null) nievePista.SetFloat("_Tiempo", Time.timeSinceLevelLoad);
    }

    void OnDestroy()
    {
        if (nievePista != null) Destroy(nievePista);
        if (materialNieve != null) Destroy(materialNieve);
        if (copo != null) Destroy(copo);
    }

    void Awake()
    {
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            Transform course = null;
            foreach (var node in root.GetComponentsInChildren<Transform>(true))
                if (node.Find("Salida") != null && node.Find("Hoyo") != null) { course = node; break; }
            if (course == null) continue;
            var clouds = FindAnyObjectByType<LowPolyClouds>();
            if (clouds != null) clouds.centro = course;
            ball.salida = course.Find("Salida");
            var cup = course.Find("Hoyo");
            var trigger = new GameObject("Hoyo jugable");
            trigger.transform.position = cup.position;
            centroHoyo = cup.position;
            radioHoyo = trigger.AddComponent<GolfHole>().radioHoyo;
            nievePista = new Material(Resources.Load<Shader>("IslandPutt/NievePista"));
            foreach (var mesh in course.GetComponentsInChildren<MeshFilter>())
            {
                if (mesh.name.StartsWith("Bandera")) continue;
                var collider = mesh.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh.sharedMesh;
                if (mesh.name.StartsWith("Cesped") || mesh.name.StartsWith("Paredes") || mesh.name.StartsWith("Copa"))
                    circuito.Add(collider);
                bool esCesped = mesh.name.StartsWith("Cesped");
                collider.sharedMaterial = esCesped ? green : wall;
                if (esCesped)
                {
                    // El césped tiene una sola submalla. El segundo material la dibuja encima.
                    var renderer = mesh.GetComponent<MeshRenderer>();
                    renderer.sharedMaterials = new[] { renderer.sharedMaterial, nievePista };
                }
            }
            ball.circuitoNieve = this;
            CrearNevada(course);
            return;
        }
        Debug.LogError("Falta la raíz IslaNieve en la escena de nieve.", this);
    }
}
