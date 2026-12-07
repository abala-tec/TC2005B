using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Genera manzanas (pantallas del beat 'em up) de forma procedural y avanza hacia la derecha.
// Solo hay 2 manzanas: la actual y la siguiente. Al cruzar, la vieja salta adelante (leapfrog).
// Cada manzana necesita los hijos: "Plane" y "entrada" (pared en su borde izquierdo, sirve de puerta).
public class S9_Manzana : MonoBehaviour
{
    public Transform[] manzanas = new Transform[2];
    public GameObject moldePared;               // se clonan para generar el escenario (moldePared: un tramo de muro, ej. wall_piojosa)
    public GameObject moldePiedra;
    public GameObject moldeEnemigo;
    public Transform jugador;
    public int numParedes = 8;
    [Range(1, 3)] public int maxPiezasPared = 3;   // una pared = 1 a N tramos del molde puestos en fila (nunca se escala)
    public float separacionParedes = 2f;        // hueco minimo entre paredes: Velma (1.2 + 2*margenJugador) siempre pasa
    public int numPiedras = 3;
    public int numEnemigos = 3;
    public float tamano = 25f;                  // largo de una manzana (igual al Plane y al Grid)
    public float margenJugador = 0.35f;         // engorda las paredes en el BFS: Velma mide ~1.2 de ancho

    [Header("Animacion de aparicion")]
    public float duracion = 1.2f;
    public float temblor = 0.08f;               // cuanto tiemblan las paredes al salir del suelo

    private int actual = 0;                     // indice de la manzana donde esta el jugador
    private bool abierta = false;               // ya se mataron todos y la puerta esta abierta
    private bool abriendo = false;              // la puerta se esta hundiendo en el suelo
    private List<S9_EnemigoCilindro> enemigos = new List<S9_EnemigoCilindro>();
    private Vector3 mitadPiedra;                // medio tamano de la piedra (para CheckBox)
    private Vector3 centroPiedra;               // centro de su malla respecto a su pivote (el gltf tiene el pivote abajo)
    private Vector3 centroCollider;             // centro de su collider respecto a su pivote (lo que ve el grid)
    private Vector3 tamPieza;                   // tamano de un tramo de pared tal como esta en la escena (x = largo, y = alto, z = grosor)
    private Vector3 centroPieza;                // centro de su malla respecto a su pivote, en sus ejes locales
    private float pisoPieza;                    // cuanto queda abajo del pivote su parte mas baja (para apoyarlo en y = 0)
    private int capaPared;                      // capa "Paredes": la que ve el grid (S9_Grid.capaParedes)

    void Start()
    {
        // un tramo de pared: se mide con la escala que le pusieron en la escena (el alto tapa los ojos del enemigo, y = 2)
        Bounds bp = Medidas(moldePared);
        Transform tp = moldePared.transform;
        tamPieza = bp.size;
        centroPieza = Quaternion.Inverse(tp.rotation) * (bp.center - tp.position);
        pisoPieza = bp.min.y - tp.position.y;
        capaPared = LayerMask.NameToLayer("Paredes");

        // la piedra/caja conserva el tamano que tiene en la escena; solo se apoya en el piso (y = 0)
        Bounds b = Medidas(moldePiedra);        // antes de apagarla: apagada mide 0
        Vector3 pp = moldePiedra.transform.position;
        moldePiedra.transform.position = new Vector3(pp.x, pp.y - b.min.y, pp.z);
        mitadPiedra = b.extents * 0.95f;        // 0.95: tocar el borde de una pared no cuenta como encimarse
        centroPiedra = b.center - pp;
        centroCollider = moldePiedra.GetComponent<Collider>().bounds.center - pp;

        moldePared.SetActive(false);
        moldePiedra.SetActive(false);
        moldeEnemigo.SetActive(false);

        manzanas[1].position = manzanas[0].position + Vector3.right * tamano;
        Generar(manzanas[0]);
    }

    void Update()
    {
        Transform siguiente = manzanas[1 - actual];

        // todos muertos: se abre la entrada de la siguiente manzana
        if (!abierta && !abriendo && enemigos.TrueForAll(e => e.muerto))
            StartCoroutine(Abrir(siguiente.Find("entrada")));

        // el jugador ya cruzo (con el cuerpo completo) a la siguiente manzana
        if (abierta && jugador.position.x > siguiente.position.x + 2f)
        {
            siguiente.Find("entrada").gameObject.SetActive(true);   // se cierra detras del jugador

            Transform vieja = manzanas[actual];
            Limpiar(vieja);
            vieja.position = siguiente.position + Vector3.right * tamano;  // su entrada (cerrada) es la nueva puerta

            actual = 1 - actual;
            abierta = false;
            Generar(siguiente);
        }
    }

    void Generar(Transform m)
    {
        S9_Grid grid = S9_Grid.Instancia;
        grid.plano = m.Find("Plane");
        float margenOriginal = grid.margen;
        grid.margen = margenJugador;            // el BFS valida con el tamano de Velma, no del enemigo

        Vector3 inicio = m.position + new Vector3(2f, 0f, tamano / 2f);
        Vector3 fin = m.position + new Vector3(tamano - 2f, 0f, tamano / 2f);
        List<Transform> paredes = new List<Transform>();
        bool hayCamino = false;

        // genera obstaculos al azar hasta que el BFS encuentre camino de izq a der
        for (int intento = 0; intento < 20 && !hayCamino; intento++)
        {
            Transform contenido = NuevoContenido(m);
            paredes.Clear();
            for (int i = 0; i < numParedes; i++)
            {
                int piezas = Random.Range(1, maxPiezasPared + 1);   // largo = 1, 2 o 3 tramos
                float largo = piezas * tamPieza.x;
                Vector3 mitad = new Vector3(largo, tamPieza.y, tamPieza.z) / 2f;
                // como lapidas en un cementerio: separada de las demas; si no cabe en 30 intentos, se omite
                for (int intentoW = 0; intentoW < 30; intentoW++)
                {
                    Vector3 p = PosPared(m, largo, out Quaternion rot);
                    if (Physics.CheckBox(p, mitad + Vector3.one * separacionParedes, rot, grid.capaParedes)) continue;
                    Transform pared = CrearPared(piezas, new Vector3(p.x, m.position.y, p.z), rot, contenido);
                    paredes.Add(pared);
                    Physics.SyncTransforms();   // la siguiente pared debe ver esta
                    break;
                }
            }
            for (int i = 0; i < numPiedras; i++)
            {
                for (int intentoP = 0; intentoP < 30; intentoP++)
                {
                    // centro en multiplos de 0.5 (la celda) + lado entero = bordes alineados al grid, igual que las paredes
                    float x = Mathf.Round(Random.Range(3f, tamano - 3f) * 2f) / 2f;
                    float z = Mathf.Round(Random.Range(2f, tamano - 2f) * 2f) / 2f;
                    Vector3 p = m.position + new Vector3(x, moldePiedra.transform.position.y, z);
                    p = grid.Alinear(p + centroCollider) - centroCollider;   // el collider queda en medio de sus casillas
                    if (Physics.CheckBox(p + centroPiedra, mitadPiedra, moldePiedra.transform.rotation, grid.capaParedes)) continue;   // encima de pared/piedra
                    Transform piedra = Crear(moldePiedra, p, moldePiedra.transform.rotation, contenido).transform;
                    piedra.position += Vector3.up * -Medidas(piedra.gameObject).min.y;   // su parte mas baja justo en y = 0
                    // en medio de sus casillas, medido con el collider del clon (el que ve el grid)
                    Physics.SyncTransforms();
                    Vector3 cc = piedra.GetComponent<Collider>().bounds.center;
                    piedra.position += grid.Alinear(cc) - cc;
                    Physics.SyncTransforms();   // la siguiente piedra tampoco debe caer sobre esta
                    break;
                }
            }

            Physics.SyncTransforms();           // sin esto CheckBox no ve los objetos recien creados
            grid.calculaGrid();
            hayCamino = grid.BuscarCamino(grid.MundoACelda(inicio), grid.MundoACelda(fin)) != null;
        }

        // muy mala suerte: manzana sin obstaculos, siempre tiene camino
        if (!hayCamino)
        {
            NuevoContenido(m);
            paredes.Clear();
            Physics.SyncTransforms();
            grid.calculaGrid();
        }

        // enemigos en celdas libres, lejos de la entrada y alcanzables por Velma (si no, el juego se traba)
        enemigos.Clear();
        for (int i = 0; i < numEnemigos; i++)
        {
            for (int intento = 0; intento < 50; intento++)
            {
                Vector2Int c = grid.GetRandomCelda();
                Vector3 p = grid.CeldaAMundo(c);
                if (p.x < m.position.x + 8f || grid.BuscarCamino(grid.MundoACelda(inicio), c) == null) continue;

                p.y = moldeEnemigo.transform.position.y;
                GameObject g = Instantiate(moldeEnemigo, p, moldeEnemigo.transform.rotation, m.Find("contenido"));
                S9_EnemigoCilindro e = g.GetComponent<S9_EnemigoCilindro>();
                e.enabled = false;              // apagado mientras sale del suelo: su FSM arranca (Start) ya afuera
                g.SetActive(true);
                enemigos.Add(e);
                break;
            }
        }

        grid.margen = margenOriginal;
        grid.calculaGrid();
        StartCoroutine(Aparecer(paredes, new List<S9_EnemigoCilindro>(enemigos)));
    }

    // posicion al azar para una pared (rotada 0 o 90 grados) sin salirse de la manzana ni tapar entrada/salida
    // regresa el centro de la caja de la pared (a media altura), que es lo que revisa CheckBox
    Vector3 PosPared(Transform m, float largo, out Quaternion rot)
    {
        bool girada = Random.value < 0.5f;
        rot = Quaternion.Euler(0f, girada ? 90f : 0f, 0f);
        float grosor = tamPieza.z;
        float medioX = (girada ? grosor : largo) / 2f;
        float medioZ = (girada ? largo : grosor) / 2f;
        // a lo largo: centro en multiplos de 0.5 (la celda del grid)
        float x = Mathf.Round(Random.Range(3f + medioX, tamano - 3f - medioX) * 2f) / 2f;
        float z = Mathf.Round(Random.Range(1f + medioZ, tamano - 1f - medioZ) * 2f) / 2f;
        Vector3 p = m.position + new Vector3(x, tamPieza.y / 2f, z);   // apoyada en el piso (y = 0)
        // a lo ancho: justo en el centro de una casilla, no en la linea entre dos. Como el grosor de la pared
        // es menor que una casilla, asi bloquea una sola casilla de ancho (y no dos)
        Vector3 c = S9_Grid.Instancia.CentroDeCelda(p);
        if (girada) p.x = c.x; else p.z = c.z;
        return p;
    }

    // una pared = 'piezas' copias del molde en fila sobre su eje X local, sin escalar, dentro de un vacio "pared"
    // el vacio queda en el piso, al centro de la fila: es lo que se anima al salir del suelo
    Transform CrearPared(int piezas, Vector3 pos, Quaternion rot, Transform padre)
    {
        Transform pared = new GameObject("pared").transform;
        pared.SetParent(padre, false);
        pared.SetPositionAndRotation(pos, rot);
        pared.gameObject.layer = capaPared;

        Quaternion rotMolde = moldePared.transform.rotation;
        for (int i = 0; i < piezas; i++)
        {
            // de vez en cuando el tramo va al reves (girado 180): el mismo modelo no se ve tan repetido
            Quaternion q = (Random.value < 0.5f ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity) * rotMolde;
            Vector3 centro = new Vector3((i - (piezas - 1) / 2f) * tamPieza.x, 0f, 0f);   // centro de este tramo en la fila
            Vector3 c = q * centroPieza;
            Transform t = Instantiate(moldePared, pared).transform;
            t.localRotation = q;
            t.localPosition = new Vector3(centro.x - c.x, -pisoPieza, centro.z - c.z);  // su parte mas baja justo en y = 0
            t.localScale = moldePared.transform.localScale;
            t.gameObject.SetActive(true);
            // la capa "Paredes" en todos los hijos: el grid (CheckBox) y la piedra que cae solo ven esa capa
            foreach (Transform h in t.GetComponentsInChildren<Transform>(true)) h.gameObject.layer = capaPared;
        }
        return pared;
    }

    // caja que envuelve todas las mallas del objeto (un modelo gltf puede tener varias, ej. Coffin2: madera + cruz)
    static Bounds Medidas(GameObject g)
    {
        MeshRenderer[] rs = g.GetComponentsInChildren<MeshRenderer>();   // solo mallas: sin lineas/indicadores
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    GameObject Crear(GameObject molde, Vector3 pos, Quaternion rot, Transform padre)
    {
        GameObject g = Instantiate(molde, pos, rot, padre);
        g.SetActive(true);
        return g;
    }

    Transform NuevoContenido(Transform m)
    {
        Limpiar(m);
        Transform c = new GameObject("contenido").transform;
        c.SetParent(m, false);
        return c;
    }

    // Destroy es diferido: se apaga y se saca de la manzana para que CheckBox y Find ya no lo vean
    void Limpiar(Transform m)
    {
        Transform c = m.Find("contenido");
        if (c == null) return;
        c.gameObject.SetActive(false);
        c.SetParent(null);
        Destroy(c.gameObject);
    }

    // la puerta se hunde en el suelo (misma animacion que al aparecer, al reves) y luego se apaga
    IEnumerator Abrir(Transform entrada)
    {
        abriendo = true;
        Vector3 pos = entrada.position;
        Renderer r = entrada.GetComponentInChildren<Renderer>();
        float alto = r != null ? r.bounds.size.y : tamPieza.y;
        yield return SalirDelSuelo(new List<Transform> { entrada }, temblor, alto, true);
        entrada.gameObject.SetActive(false);
        entrada.position = pos;                 // lista para cerrarse detras del jugador
        abriendo = false;
        abierta = true;
    }

    // solo visual: las posiciones finales ya las valido el BFS
    IEnumerator Aparecer(List<Transform> paredes, List<S9_EnemigoCilindro> nuevos)
    {
        S9_SoundControl.play_moving_stone();
        S9_Score.LevelUp();
        StartCoroutine(SalirDelSuelo(paredes, temblor));                              // paredes tiemblan
        yield return SalirDelSuelo(nuevos.ConvertAll(e => e.transform), 0f);         // enemigos no
        foreach (S9_EnemigoCilindro e in nuevos) e.enabled = true;                   // su FSM arranca ya afuera
    }

    // sube los objetos desde abajo del piso hasta su posicion final; temblor = 0 para que no tiemblen
    // hundir = true hace lo contrario: de su posicion actual baja 'alto' hasta quedar bajo el piso
    IEnumerator SalirDelSuelo(List<Transform> objs, float temblor, float alto = -1f, bool hundir = false)
    {
        if (alto < 0f) alto = tamPieza.y;
        Vector3[] fin = new Vector3[objs.Count];
        for (int i = 0; i < objs.Count; i++) fin[i] = objs[i].position;

        for (float t = 0f; t < duracion; t += Time.deltaTime)
        {
            float k = t / duracion;
            for (int i = 0; i < objs.Count; i++)
            {
                Vector3 tiembla = Random.insideUnitSphere * temblor;
                tiembla.y = 0f;
                objs[i].position = fin[i] + Vector3.down * alto * (hundir ? k : 1f - k) + tiembla;
            }
            yield return null;
        }

        for (int i = 0; i < objs.Count; i++) objs[i].position = fin[i] + (hundir ? Vector3.down * alto : Vector3.zero);
    }
}
