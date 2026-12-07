using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Piso del cementerio (escena9_final) en pixel art, al estilo de Assets/Images/tmp/Eszfab.png:
//  - colores planos (paleta tomada de la referencia), sin ruido por pixel
//  - pasto claro con manchas grandes de pasto oscuro de bordes limpios
//  - losetas de piedra en grupos, piedritas, huesos, calaveras y matas de pasto (dibujados a escala x3 / x2)
// La textura (4096x4096) cubre 160x160 unidades (~41 manzanas de 25x25; 25.6 px por unidad, como los sprites).
// S9_PisoTextura (en cada Plane del piso) toma una ventana de 25x25 en un punto aleatorio cada vez que
// la manzana aparece, asi cada manzana se ve unica. Es tileable (todo se envuelve en los bordes).
//
// Editor:  Tools > Escenario > Generar piso cementerio  (tambien corre solo si la textura es de otra version)
// CLI:     Unity.exe -batchmode -quit -projectPath <project> -executeMethod S9_PisoCementerio.Generar
[InitializeOnLoad]
public static class S9_PisoCementerio
{
    const string TexPath = "Assets/Images/piso_cementerio.png";
    const string MacroViejo = "Assets/Images/piso_cementerio_macro.png";   // version vieja (ruido), se borra
    const string MaterialPath = "Assets/Materiales/Grass.mat";
    const string Version = "piso_v4";      // se guarda en el importer: si cambia, se regenera solo

    const float AnchoMundo = 160f;         // unidades que cubre la textura
    const int Size = 4096;                 // pixeles de la textura (4096 / 160 = 25.6 px por unidad)
    const int Semilla = 7;                 // misma semilla = mismo piso

    // tamano de los detalles: cada pixel de la figura se dibuja como un bloque de Escala x Escala
    const int EscalaObjetos = 3;           // losetas, piedritas, huesos, calaveras
    const int EscalaPasto = 2;             // matas y brillos

    // cantidades: densidad por cada 50x50 unidades, se multiplica por el area de la textura
    static readonly int GruposLosetas = PorArea(14);
    static readonly int Piedritas = PorArea(90);
    static readonly int Huesos = PorArea(40);
    static readonly int Calaveras = PorArea(14);
    static readonly int Matas = PorArea(420);
    static readonly int Brillos = PorArea(200);

    static int PorArea(int cada50x50) => Mathf.RoundToInt(cada50x50 * (AnchoMundo * AnchoMundo) / (50f * 50f));

    // ---------- paleta (de la referencia) ----------
    static readonly Color32 PastoClaro   = C(101, 132, 92);
    static readonly Color32 PastoOscuro  = C(58, 89, 65);
    static readonly Color32 PastoSombra  = C(34, 58, 48);
    static readonly Color32 PastoBrillo  = C(151, 181, 138);
    static readonly Color32 Piedra       = C(134, 149, 152);
    static readonly Color32 PiedraOscura = C(95, 99, 103);
    static readonly Color32 PiedraClara  = C(172, 194, 195);
    static readonly Color32 Negro        = C(19, 20, 20);

    static Color32 C(byte r, byte g, byte b) => new Color32(r, g, b, 255);

    // ---------- figuras (fila de arriba = norte; '.' = nada) ----------
    // L = hueso/claro, S = piedra, D = piedra oscura, H = piedra clara, K = negro
    static readonly string[][] FigHuesos =
    {
        new[] { "L...L", "LLLLL", "L...L" },
        new[] { "LL...", "L.L..", "..L..", "..L.L", "...LL" },
        new[] { "...LL", "..L.L", "..L..", "L.L..", "LL..." },
        new[] { ".L.", "LLL", ".L.", ".L.", "LLL", ".L." },
    };
    static readonly string[][] FigCalaveras =
    {
        new[] { ".LLL.", "LLLLL", "LKLKL", "LLLLL", ".LSL." },
        new[] { ".LLL.", "LLLLL", "KLKLL", "LLLLS", ".LSL." },
    };
    static readonly string[][] FigPiedritas =
    {
        new[] { "HS", "SD" },
        new[] { ".HS", "HSD" },
        new[] { ".HH.", "HSSD", "SSDD" },
        new[] { "H", "S" },
        new[] { "HSS", "SSD" },
    };
    // T = mata (oscura sobre pasto claro, clara sobre pasto oscuro)
    static readonly string[][] FigMatas =
    {
        new[] { "T.T", ".T." },
        new[] { "T..T", ".TT." },
        new[] { "T.T.T", ".T.T." },
        new[] { ".T", "T." },
        new[] { "T.", ".T", "T." },
    };

    // ---------- estado de la generacion ----------
    static Color32[] px;
    static bool[] oscuro;       // pasto oscuro debajo
    static bool[] ocupado;      // ya hay un objeto
    static System.Random rnd;

    static S9_PisoCementerio()
    {
        EditorApplication.delayCall += () =>
        {
            if (!Application.isBatchMode && NecesitaGenerar()) Generar();
        };
    }

    static bool NecesitaGenerar()
    {
        if (AssetDatabase.LoadAssetAtPath<Material>(MaterialPath) == null) return false;
        var imp = AssetImporter.GetAtPath(TexPath);
        return imp == null || imp.userData != Version;
    }

    [MenuItem("Tools/Escenario/Generar piso cementerio")]
    public static void Generar()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat == null)
        {
            Debug.LogError($"[S9_PisoCementerio] Material no encontrado: {MaterialPath}");
            return;
        }

        rnd = new System.Random(Semilla);
        px = new Color32[Size * Size];
        oscuro = new bool[Size * Size];
        ocupado = new bool[Size * Size];

        PintarPasto();
        int losetas = PonerLosetas();
        int piedras = Esparcir(FigPiedritas, Piedritas, EscalaObjetos, true);
        int huesos = Esparcir(FigHuesos, Huesos, EscalaObjetos, true);
        int calaveras = Esparcir(FigCalaveras, Calaveras, EscalaObjetos, true);
        int matas = Esparcir(FigMatas, Matas, EscalaPasto, false);
        int brillos = PonerBrillos();

        // textura
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(TexPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(TexPath, ImportAssetOptions.ForceUpdate);

        var imp = (TextureImporter)AssetImporter.GetAtPath(TexPath);
        imp.textureType = TextureImporterType.Default;
        imp.sRGBTexture = true;
        imp.alphaSource = TextureImporterAlphaSource.None;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.filterMode = FilterMode.Point;
        imp.mipmapEnabled = true;
        imp.maxTextureSize = Size;
        // BC7: colores planos casi sin perdida y 4x menos memoria que sin comprimir (64 MB -> 16 MB)
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.userData = Version;
        imp.SaveAndReimport();

        // material: textura sola, sin detail map, mate. Tiling 0.5 = la mitad por Plane
        // (S9_PisoTextura lo reemplaza por manzana para alinear al mundo)
        var texAsset = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
        var tiling = Vector2.one * (25f / AnchoMundo);
        mat.SetTexture("_BaseMap", texAsset);
        mat.SetTexture("_MainTex", texAsset);
        mat.SetTextureScale("_BaseMap", tiling);
        mat.SetTextureScale("_MainTex", tiling);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetColor("_Color", Color.white);
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Smoothness", 0.05f);
        mat.SetFloat("_Glossiness", 0.05f);
        mat.SetTexture("_DetailAlbedoMap", null);
        mat.SetFloat("_DetailAlbedoMapScale", 1f);
        mat.DisableKeyword("_DETAIL_MULX2");
        EditorUtility.SetDirty(mat);

        if (AssetImporter.GetAtPath(MacroViejo) != null) AssetDatabase.DeleteAsset(MacroViejo);
        AssetDatabase.SaveAssets();

        int planes = AplicarAPisos(mat);

        Debug.Log($"[S9_PisoCementerio] {TexPath} ({Size}px = {AnchoMundo}x{AnchoMundo} unidades): {losetas} losetas, " +
                  $"{piedras} piedritas, {huesos} huesos, {calaveras} calaveras, {matas} matas, {brillos} brillos " +
                  $"(escala x{EscalaObjetos} / x{EscalaPasto}) -> {MaterialPath}; S9_PisoTextura en {planes} Plane(s).");
    }

    // agrega S9_PisoTextura a cada piso (renderer con Grass.mat) de las escenas abiertas
    static int AplicarAPisos(Material mat)
    {
        int n = 0;
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (r.sharedMaterial != mat || EditorUtility.IsPersistent(r)) continue;
            var pt = r.GetComponent<S9_PisoTextura>();
            if (pt == null) pt = Undo.AddComponent<S9_PisoTextura>(r.gameObject);
            if (pt.ancho_textura != AnchoMundo)
            {
                Undo.RecordObject(pt, "Ancho textura piso");
                pt.ancho_textura = AnchoMundo;
                EditorSceneManager.MarkSceneDirty(r.gameObject.scene);
            }
            pt.Aplicar();
            n++;
        }
        return n;
    }

    // ---------- pasto: claro con manchas grandes oscuras de borde limpio ----------

    static void PintarPasto()
    {
        int celdas = Mathf.RoundToInt(AnchoMundo / 4f);   // manchas de ~4 unidades
        var grande = new RuidoTileable(rnd, celdas);
        var medio = new RuidoTileable(rnd, celdas * 3);   // le quita lo redondo a los bordes
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float u = (float)x / Size, v = (float)y / Size;
            float n = 0.8f * grande.Valor(u, v) + 0.2f * medio.Valor(u, v);
            bool o = n > 0.58f;
            oscuro[y * Size + x] = o;
            px[y * Size + x] = o ? PastoOscuro : PastoClaro;
        }
    }

    // ---------- losetas de piedra en grupos (planas, como en la referencia) ----------

    static int PonerLosetas()
    {
        const int lado = 6, paso = 7;   // en pixeles de figura: loseta 6x6 con 1 de pasto entre ellas
        int e = EscalaObjetos, total = 0;
        for (int g = 0; g < GruposLosetas; g++)
        {
            int cols = rnd.Next(1, 4), filas = rnd.Next(1, 5);
            int w = (cols * paso + 1) * e, h = (filas * paso + 1) * e;
            for (int intento = 0; intento < 30; intento++)
            {
                int x0 = rnd.Next(Size), y0 = rnd.Next(Size);
                if (!Libre(x0 - e, y0 - e, w, h)) continue;

                for (int fy = 0; fy < filas; fy++)
                for (int fx = 0; fx < cols; fx++)
                {
                    if (rnd.NextDouble() < 0.2) continue;   // huecos: no todas las losetas estan
                    DibujarLoseta(x0 + fx * paso * e, y0 + fy * paso * e, lado, e);
                    total++;
                }
                Ocupar(x0 - e, y0 - e, w, h);
                break;
            }
        }
        return total;
    }

    static void DibujarLoseta(int x0, int y0, int lado, int e)
    {
        var quitar = new HashSet<(int, int)>();
        // esquinas despostilladas
        (int x, int y, int dx, int dy)[] esquinas = { (0, 0, 1, 1), (lado - 1, 0, -1, 1), (0, lado - 1, 1, -1), (lado - 1, lado - 1, -1, -1) };
        foreach (var q in esquinas)
        {
            double r = rnd.NextDouble();
            if (r < 0.45) quitar.Add((q.x, q.y));
            if (r < 0.15) { quitar.Add((q.x + q.dx, q.y)); quitar.Add((q.x, q.y + q.dy)); }
        }
        // grieta diagonal de pasto
        if (rnd.NextDouble() < 0.35)
        {
            int cx = rnd.Next(1, lado - 2), cy = rnd.Next(1, lado - 2), d = rnd.Next(2) == 0 ? 1 : -1;
            for (int i = 0; i < 3; i++) quitar.Add((cx + i * d, cy + i));
        }
        for (int y = 0; y < lado; y++)
        for (int x = 0; x < lado; x++)
            if (!quitar.Contains((x, y))) Bloque(x0 + x * e, y0 + y * e, e, Piedra);
    }

    // ---------- objetos sueltos ----------

    static int Esparcir(string[][] figuras, int cantidad, int e, bool conSombra)
    {
        int puestos = 0;
        for (int i = 0; i < cantidad; i++)
        {
            var fig = figuras[rnd.Next(figuras.Length)];
            int w = (fig[0].Length + 2) * e, h = (fig.Length + 3) * e;
            for (int intento = 0; intento < 20; intento++)
            {
                int x0 = rnd.Next(Size), y0 = rnd.Next(Size);
                if (!Libre(x0 - e, y0 - 2 * e, w, h)) continue;
                DibujarFigura(fig, x0, y0, e, conSombra);
                Ocupar(x0 - e, y0 - 2 * e, w, h);
                puestos++;
                break;
            }
        }
        return puestos;
    }

    // (x0, y0) = esquina de abajo a la izquierda en pixeles; la fila 0 del string es la de arriba (norte)
    static void DibujarFigura(string[] fig, int x0, int y0, int e, bool conSombra)
    {
        int h = fig.Length;
        var celdas = new HashSet<(int, int)>();   // celdas de la figura (en pixeles de figura)
        for (int fila = 0; fila < h; fila++)
        for (int col = 0; col < fig[fila].Length; col++)
        {
            char c = fig[fila][col];
            if (c == '.') continue;
            int cx = col, cy = h - 1 - fila;
            int x = x0 + cx * e, y = y0 + cy * e;
            Bloque(x, y, e, ColorDe(c, x, y));
            celdas.Add((cx, cy));
        }
        if (!conSombra) return;
        // sombra de 1 pixel de figura debajo de cada columna del objeto
        foreach (var (cx, cy) in celdas)
        {
            if (celdas.Contains((cx, cy - 1))) continue;
            int x = x0 + cx * e, y = y0 + (cy - 1) * e;
            Bloque(x, y, e, oscuro[Wrap(y) * Size + Wrap(x)] ? PastoSombra : PastoOscuro);
        }
    }

    static Color32 ColorDe(char c, int x, int y)
    {
        switch (c)
        {
            case 'L': return PiedraClara;
            case 'S': return Piedra;
            case 'D': return PiedraOscura;
            case 'H': return PiedraClara;
            case 'K': return Negro;
            case 'T': return oscuro[Wrap(y) * Size + Wrap(x)] ? PastoClaro : PastoOscuro;
            default: return PastoClaro;
        }
    }

    // brillos: 2 pixeles de figura de pasto brillante sobre pasto claro
    static int PonerBrillos()
    {
        int e = EscalaPasto, puestos = 0;
        for (int i = 0; i < Brillos; i++)
        {
            int x = rnd.Next(Size), y = rnd.Next(Size);
            if (oscuro[Wrap(y) * Size + Wrap(x)] || !Libre(x, y, 2 * e, e)) continue;
            Bloque(x, y, e, PastoBrillo);
            Bloque(x + e, y, e, PastoBrillo);
            Ocupar(x, y, 2 * e, e);
            puestos++;
        }
        return puestos;
    }

    // ---------- utilidades (todo se envuelve: textura tileable) ----------

    static int Wrap(int v) => ((v % Size) + Size) % Size;

    static void Bloque(int x0, int y0, int e, Color32 c)
    {
        for (int y = 0; y < e; y++)
        for (int x = 0; x < e; x++)
            px[Wrap(y0 + y) * Size + Wrap(x0 + x)] = c;
    }

    static bool Libre(int x0, int y0, int w, int h)
    {
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
            if (ocupado[Wrap(y0 + y) * Size + Wrap(x0 + x)]) return false;
        return true;
    }

    static void Ocupar(int x0, int y0, int w, int h)
    {
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
            ocupado[Wrap(y0 + y) * Size + Wrap(x0 + x)] = true;
    }

    // ruido de valor que se repite en u,v = 0..1 (la reja se envuelve)
    class RuidoTileable
    {
        readonly float[,] reja;
        readonly int n;

        public RuidoTileable(System.Random rnd, int celdas)
        {
            n = celdas;
            reja = new float[n, n];
            for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                reja[i, j] = (float)rnd.NextDouble();
        }

        public float Valor(float u, float v)
        {
            float fx = u * n, fy = v * n;
            int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
            float tx = Suave(fx - x0), ty = Suave(fy - y0);
            float a = reja[x0 % n, y0 % n], b = reja[(x0 + 1) % n, y0 % n];
            float c = reja[x0 % n, (y0 + 1) % n], d = reja[(x0 + 1) % n, (y0 + 1) % n];
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }

        static float Suave(float t) => t * t * (3f - 2f * t);
    }
}
