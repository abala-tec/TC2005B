using UnityEngine;

// Pone en este Plane una ventana de la textura gigante del piso (piso_cementerio.png, ancho_textura x ancho_textura unidades).
// En el juego, cada vez que la manzana aparece (al iniciar y cada vez que S9_Manzana la mueve hacia adelante),
// toma un punto ALEATORIO de la textura: cada manzana se ve unica.
// En el editor (sin Play) usa el desplazamiento del Inspector, para que se vea siempre igual.
// Usa un MaterialPropertyBlock (_BaseMap_ST): no modifica Grass.mat, que comparten las manzanas.
[ExecuteAlways]
[RequireComponent(typeof(MeshRenderer), typeof(MeshFilter))]
public class S9_PisoTextura : MonoBehaviour
{
    public float ancho_textura = 160f;              // unidades de mundo que cubre la textura
    public bool aleatorio = true;                   // en Play: punto aleatorio cada vez que la manzana aparece
    public Vector2 desplazamiento = Vector2.zero;   // punto de la textura (X, Z en unidades); en Play lo pone el azar

    static readonly int BaseMapST = Shader.PropertyToID("_BaseMap_ST");
    private Vector3 ultimaPosicion;                 // para detectar cuando S9_Manzana mueve la manzana

    void OnEnable()
    {
        if (Application.isPlaying && aleatorio) NuevoPunto();
        Aplicar();
        ultimaPosicion = transform.position;
    }

    void OnValidate() { Aplicar(); }

    void LateUpdate()
    {
        if (!Application.isPlaying || transform.position == ultimaPosicion) return;
        // la manzana salto adelante (leapfrog): es una manzana "nueva"
        ultimaPosicion = transform.position;
        if (aleatorio) NuevoPunto();
        Aplicar();
    }

    // punto aleatorio en la textura, alineado a sus pixeles (los pixeles no quedan cortados en la orilla)
    public void NuevoPunto()
    {
        float pixel = ancho_textura / AnchoEnPixeles();
        desplazamiento = new Vector2(
            Mathf.Round(Random.Range(0f, ancho_textura) / pixel) * pixel,
            Mathf.Round(Random.Range(0f, ancho_textura) / pixel) * pixel);
    }

    int AnchoEnPixeles()
    {
        var r = GetComponent<MeshRenderer>();
        var tex = r != null && r.sharedMaterial != null ? r.sharedMaterial.mainTexture : null;
        return tex != null && tex.width > 0 ? tex.width : 4096;
    }

    public void Aplicar()
    {
        var r = GetComponent<MeshRenderer>();
        var mf = GetComponent<MeshFilter>();
        if (r == null || mf == null || mf.sharedMesh == null || ancho_textura <= 0f) return;

        // posiciones en el mundo de uv (0,0), y cuanto avanza el mundo por cada unidad de u y de v
        EsquinasUV(mf.sharedMesh, out Vector3 p00, out Vector3 pu, out Vector3 pv);
        Vector3 origen = transform.TransformPoint(p00);
        Vector3 du = transform.TransformPoint(pu) - origen;
        Vector3 dv = transform.TransformPoint(pv) - origen;

        // coordenada de textura = (posicion mundo XZ + desplazamiento) / ancho  (el norte +Z queda arriba)
        var st = new Vector4(
            du.x / ancho_textura,
            dv.z / ancho_textura,
            (origen.x + desplazamiento.x) / ancho_textura,
            (origen.z + desplazamiento.y) / ancho_textura);

        var mpb = new MaterialPropertyBlock();
        r.GetPropertyBlock(mpb);
        mpb.SetVector(BaseMapST, st);
        r.SetPropertyBlock(mpb);
    }

    // p00 = punto con uv (0,0); pu = uv (1,0); pv = uv (0,1)  (coordenadas locales de la malla)
    static void EsquinasUV(Mesh mesh, out Vector3 p00, out Vector3 pu, out Vector3 pv)
    {
        if (mesh.isReadable && mesh.vertexCount >= 3)
        {
            var vs = mesh.vertices;
            var uvs = mesh.uv;
            if (uvs.Length == vs.Length)
            {
                int i0 = 0, iu = 0, iv = 0;
                for (int i = 1; i < uvs.Length; i++)
                {
                    if (uvs[i].x + uvs[i].y < uvs[i0].x + uvs[i0].y) i0 = i;
                    if (uvs[i].x - uvs[i].y > uvs[iu].x - uvs[iu].y) iu = i;
                    if (uvs[i].y - uvs[i].x > uvs[iv].y - uvs[iv].x) iv = i;
                }
                float su = uvs[iu].x - uvs[i0].x, sv = uvs[iv].y - uvs[i0].y;
                if (su > 0.0001f && sv > 0.0001f)
                {
                    Vector3 eu = (vs[iu] - vs[i0]) / su;
                    Vector3 ev = (vs[iv] - vs[i0]) / sv;
                    p00 = vs[i0] - uvs[i0].x * eu - uvs[i0].y * ev;
                    pu = p00 + eu;
                    pv = p00 + ev;
                    return;
                }
            }
        }
        // Plane de Unity (10x10): uv (0,0) en la esquina (+5, +5), u hacia -X, v hacia -Z
        p00 = new Vector3(5, 0, 5);
        pu = new Vector3(-5, 0, 5);
        pv = new Vector3(5, 0, -5);
    }
}
