using UnityEngine;
using UnityEngine.Rendering.Universal;

// Niebla baja sobre el suelo del cementerio (shader Custom/NieblaSuelo).
// Por cada Plane crea una malla con 'capas' quads horizontales apilados, del piso hasta 'altura'.
// La malla se cuelga de la manzana (padre del Plane): cuando la manzana salta adelante (leapfrog), la niebla va con ella.
// El ruido del shader esta en coordenadas de mundo, asi que las dos manzanas se ven como una sola niebla.
public class S9_Niebla : MonoBehaviour
{
    public Material material;                   // material con el shader Custom/NieblaSuelo
    public Transform[] planos;                  // vacio = usa los "Plane" de las manzanas de S9_Manzana

    [Header("Niebla")]
    public Color color = new Color(0.75f, 0.8f, 0.85f, 1f);
    [Tooltip("Unidades por segundo. Positivo = de derecha a izquierda")]
    [Range(-5f, 5f)] public float velocidad = 0.4f;
    [Range(0f, 1f)] public float densidad = 0.6f;
    [Range(0.01f, 1f)] public float escala = 0.15f;     // tamano de los bancos (mas chico = bancos mas grandes)
    [Range(0.1f, 5f)] public float altura = 1.2f;       // hasta donde sube la niebla sobre el piso
    [Range(0.01f, 2f)] public float suavizado = 0.5f;   // que tan suave se funde contra paredes/piedras

    [Header("Malla")]
    [Range(2, 24)] public int capas = 10;               // mas capas = niebla mas "volumetrica" (mas costo)

    Material mat;                               // copia: no se modifica el .mat del proyecto al jugar

    void Start()
    {
        mat = new Material(material);

        // el shader compara con la profundidad de la escena para fundirse con los objetos
        Camera cam = Camera.main;
        if (cam != null) cam.GetUniversalAdditionalCameraData().requiresDepthTexture = true;

        if (planos == null || planos.Length == 0)
        {
            S9_Manzana manzana = FindFirstObjectByType<S9_Manzana>();
            planos = new Transform[manzana.manzanas.Length];
            for (int i = 0; i < planos.Length; i++) planos[i] = manzana.manzanas[i].Find("Plane");
        }

        foreach (Transform p in planos) CrearNiebla(p);
        Aplicar();
    }

    // cada frame: se pueden mover los sliders en Play y se ve el cambio
    void Update()
    {
        Aplicar();
    }

    void Aplicar()
    {
        if (mat == null) return;
        mat.SetColor("_Color", color);
        mat.SetFloat("_Velocidad", velocidad);
        mat.SetFloat("_Densidad", densidad);
        mat.SetFloat("_Escala", escala);
        mat.SetFloat("_Altura", altura);
        mat.SetFloat("_Suavizado", suavizado);
        mat.SetFloat("_Capas", capas);
    }

    void CrearNiebla(Transform plano)
    {
        Bounds b = plano.GetComponent<Renderer>().bounds;
        mat.SetFloat("_Suelo", b.max.y);        // la cara de arriba del piso

        GameObject g = new GameObject("niebla");
        g.transform.SetParent(plano.parent, false);
        g.transform.position = new Vector3(b.center.x, b.max.y, b.center.z);
        g.transform.rotation = Quaternion.identity;
        g.layer = gameObject.layer;

        g.AddComponent<MeshFilter>().sharedMesh = Malla(b.size.x, b.size.z);
        MeshRenderer r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    // 'capas' quads horizontales de ancho x largo; la primera un poco arriba del piso (no parpadea contra el)
    // y la ultima justo debajo de 'altura' (ahi el shader ya la deja casi transparente)
    Mesh Malla(float ancho, float largo)
    {
        Vector3[] v = new Vector3[capas * 4];
        int[] tri = new int[capas * 6];
        float x = ancho / 2f, z = largo / 2f;

        for (int c = 0; c < capas; c++)
        {
            float y = Mathf.Lerp(0.03f, altura * 0.95f, c / (float)(capas - 1));
            int i = c * 4;
            v[i + 0] = new Vector3(-x, y, -z);
            v[i + 1] = new Vector3(-x, y,  z);
            v[i + 2] = new Vector3( x, y,  z);
            v[i + 3] = new Vector3( x, y, -z);

            int t = c * 6;
            tri[t + 0] = i; tri[t + 1] = i + 1; tri[t + 2] = i + 2;
            tri[t + 3] = i; tri[t + 4] = i + 2; tri[t + 5] = i + 3;
        }

        Mesh m = new Mesh { name = "NieblaCapas" };
        m.vertices = v;
        m.triangles = tri;
        m.RecalculateBounds();
        return m;
    }
}
