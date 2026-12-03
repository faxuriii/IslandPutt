using UnityEngine;

public class MolinoDesierto : MonoBehaviour
{
    [SerializeField] float gradosPorSegundo = 36f;
    [SerializeField] PhysicsMaterial pared;
    Rigidbody rotor;
    Quaternion orientacionInicial;
    float angulo;

    void Awake()
    {
        var modelo = Instantiate(Resources.Load<GameObject>("IslandPutt/Molino"), transform, false);
        foreach (var pieza in modelo.GetComponentsInChildren<Transform>())
        {
            if (pieza.name == "Cube.003")
            {
                rotor = pieza.gameObject.AddComponent<Rigidbody>();
                rotor.isKinematic = true;
                rotor.interpolation = RigidbodyInterpolation.Interpolate;
                rotor.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                orientacionInicial = pieza.rotation;
                // Dos brazos cruzados dejan libres los espacios entre aspas.
                CrearBrazo(pieza, 6.88f, 1.06f);
                CrearBrazo(pieza, 1.06f, 6.88f);
            }
            else if (pieza.name == "Cylinder")
            {
                foreach (var malla in pieza.GetComponentsInChildren<MeshFilter>())
                {
                    var cuerpo = malla.gameObject.AddComponent<MeshCollider>();
                    cuerpo.sharedMesh = malla.sharedMesh;
                    cuerpo.sharedMaterial = pared;
                }
            }
        }
        CerrarLaterales();
        if (rotor == null) Debug.LogError("No se encontraron las aspas del molino.", this);
    }

    void CerrarLaterales()
    {
        var rocas = new System.Collections.Generic.List<MeshFilter>();
        foreach (var raiz in gameObject.scene.GetRootGameObjects())
        {
            foreach (var malla in raiz.GetComponentsInChildren<MeshFilter>())
            {
                if (malla.sharedMesh == null || !malla.TryGetComponent<MeshRenderer>(out _)) continue;
                for (var nodo = malla.transform; nodo != null; nodo = nodo.parent)
                {
                    if (!nodo.name.StartsWith("Roca_")) continue;
                    rocas.Add(malla);
                    break;
                }
            }
        }

        foreach (int lado in new[] { -1, 1 })
        {
            // Una superficie continua solapa torre y bordillo, sin juntas entre piedras.
            var barrera = gameObject.AddComponent<BoxCollider>();
            barrera.center = new Vector3(lado * 1.85f, .34f, 0);
            barrera.size = new Vector3(1.30f, .90f, .52f);
            barrera.sharedMaterial = pared;
            for (int i = 0; i < 3 && rocas.Count > 0; i++)
            {
                var origen = rocas[(i + (lado > 0 ? 3 : 0)) % rocas.Count];
                var mesh = origen.GetComponent<MeshCollider>()?.sharedMesh ?? origen.sharedMesh;
                var roca = new GameObject("Roca del molino", typeof(MeshFilter), typeof(MeshRenderer));
                roca.GetComponent<MeshFilter>().sharedMesh = mesh;
                roca.GetComponent<MeshRenderer>().sharedMaterials = origen.GetComponent<MeshRenderer>().sharedMaterials;
                var t = roca.transform;
                t.SetParent(transform, false);
                var bounds = mesh.bounds;
                float altura = i == 1 ? 1.05f : .84f;
                t.localScale = new Vector3(.72f / bounds.size.x, altura / bounds.size.y, .76f / bounds.size.z);
                var centro = new Vector3(lado * (1.45f + i * .39f), altura * .5f - .13f, 0);
                t.localPosition = centro - Vector3.Scale(bounds.center, t.localScale);
            }
        }
        if (rocas.Count == 0) Debug.LogError("Faltan las rocas del desierto.", this);
    }

    void CrearBrazo(Transform pieza, float ancho, float alto)
    {
        // Compensa la escala no uniforme de la pieza exportada.
        Vector3 escala = pieza.localScale;
        var brazo = pieza.gameObject.AddComponent<BoxCollider>();
        brazo.center = new Vector3(0, 0, -.25f / escala.z);
        brazo.size = new Vector3(ancho / Mathf.Abs(escala.x), alto / Mathf.Abs(escala.y), .17f / Mathf.Abs(escala.z));
        brazo.sharedMaterial = pared;
    }

    void FixedUpdate()
    {
        if (rotor == null) return;
        angulo = Mathf.Repeat(angulo + gradosPorSegundo * Time.fixedDeltaTime, 360f);
        rotor.MoveRotation(Quaternion.AngleAxis(angulo, transform.forward) * orientacionInicial);
    }
}
