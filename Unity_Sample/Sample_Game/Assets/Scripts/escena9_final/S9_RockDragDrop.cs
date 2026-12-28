using UnityEngine;
using UnityEngine.InputSystem;   // el proyecto solo usa el nuevo Input System

// Ataud donde Velma se esconde: al acercarse brilla su contorno, mientras se mantiene F
// Velma esta adentro (sin controles) y al soltar F sale. Tambien se rompe con el hacha.
[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Rigidbody))]
public class S9_RockDragDrop : MonoBehaviour
{
    public float distanciaCerca = 1.0f;     // que tan cerca de la orilla del ataud debe estar Velma para esconderse
    public GameObject replacementPrefab;
    public float hachazoFuerza = 0.3f;      // impulso de cada pieza hacia el lado opuesto al golpe (masa pieza = 0.1)
    public float hachazoDispersion = 0.1f;  // impulso hacia afuera del centro de la caja (que se abra)
    public float hachazoArriba = 0.15f;     // impulso hacia arriba
    public float hachazoGiro = 0.01f;       // giro aleatorio de cada pieza
    [SerializeField] public GameObject player;
    private S9_VelmaWalk_3D velma3D;  // para esconder a Velma y bloquear sus controles
    private Collider rockCollider;
    private bool velmaOculta = false;   // true = Velma esta escondida en ESTE ataud
    private Vector3 posicionEntrada;    // donde estaba Velma al esconderse (ahi mismo sale)
    public Material outlineMaterial;  // RockOutline_Rojo: contorno palpitante cuando Velma esta cerca o adentro
    private Material outlineInstancia; // copia propia (cada ataud tiene su centro)
    private bool contornoVisible = false;
    private MeshRenderer[] rockRenderers;  // solo las mallas de la caja (un gltf como Coffin2 trae varias: madera + cruz)

    // un gltf trae sus mallas como hijos en la capa Default: toda la caja en la capa del padre (Cajas)
    // para que el grid (CheckBox) y el hachazo la vean aunque el collider este en un hijo
    void Awake()
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = gameObject.layer;
    }

    void Start()
    {
        velma3D = player.GetComponent<S9_VelmaWalk_3D>();
        rockCollider = GetComponent<Collider>();
        rockRenderers = GetComponentsInChildren<MeshRenderer>();
        GetComponent<Rigidbody>().isKinematic = true;   // el ataud no se mueve
        if (outlineMaterial != null) outlineInstancia = new Material(outlineMaterial);

        // si la version rota es un molde dentro de la escena, se esconde (solo se clona al hachazo)
        if (replacementPrefab != null && replacementPrefab.scene.IsValid()) replacementPrefab.SetActive(false);
    }

    // prende/apaga el contorno: agrega o quita el material extra del renderer de la piedra
    // (un material extra vuelve a dibujar la misma malla con el shader del contorno)
    private void MostrarContorno(bool value)
    {
        if (outlineInstancia == null || value == contornoVisible) return;   // solo cuando cambia
        contornoVisible = value;

        foreach (Renderer r in rockRenderers)
        {
            var mats = new System.Collections.Generic.List<Material>(r.sharedMaterials);
            mats.Remove(outlineInstancia);
            if (value) mats.Add(outlineInstancia);
            r.sharedMaterials = mats.ToArray();
        }
    }

    void LateUpdate()
    {
        // el shader agranda la malla desde su centro: se lo pasamos
        if (contornoVisible)
        {
            // un solo centro para todas las mallas: el contorno crece parejo alrededor de toda la caja
            Bounds b = rockRenderers[0].bounds;
            foreach (Renderer r in rockRenderers) b.Encapsulate(r.bounds);
            outlineInstancia.SetVector("_Center", b.center);
        }
    }

    void OnDestroy()
    {
        if (outlineInstancia != null) Destroy(outlineInstancia);
    }

    // distancia (en X,Z) de Velma a la orilla del ataud, no a su centro: el ataud es mas largo que ancho
    private bool VelmaCerca()
    {
        Vector3 p = player.transform.position;
        Vector3 d = rockCollider.ClosestPoint(p) - p;
        d.y = 0f;
        return d.magnitude <= distanciaCerca;
    }

    // mete a Velma al ataud: queda en su centro (casilla bloqueada del grid), agachada y sin controles
    private void Ocultar()
    {
        velmaOculta = true;
        posicionEntrada = player.transform.position;
        velma3D.Atrapar(true);   // primero sin collider: asi no choca con el ataud al entrar

        Vector3 centro = rockCollider.bounds.center;
        player.transform.position = new Vector3(centro.x, posicionEntrada.y, centro.z);
    }

    // saca a Velma por donde entro y le regresa los controles
    private void Salir()
    {
        velmaOculta = false;
        player.transform.position = posicionEntrada;   // antes de prender su collider: si no, el ataud la avienta
        velma3D.Atrapar(false);
        velma3D.DisableControls(false);
    }

    static Vector3 CentroMallas(GameObject g)
    {
        MeshRenderer[] rs = g.GetComponentsInChildren<MeshRenderer>();
        if (rs.Length == 0) return g.transform.position;
        Bounds b = rs[0].bounds;
        foreach (MeshRenderer r in rs) b.Encapsulate(r.bounds);
        return b.center;
    }

    public bool RecibirHachazo(Vector3 pos)
    {
        if (!gameObject.activeInHierarchy) return false;   // ya se rompio en este mismo frame: no se rompe dos veces

        if (replacementPrefab != null)
        {
            // la version rota conserva SU rotacion y escala (ajustadas en la escena para verse igual a la caja):
            // la caja y su version rota pueden venir de modelos con escalas distintas (Coffin2 0.023 vs Coffin2_roto 2.34)
            GameObject newObject = Instantiate(replacementPrefab, transform.position, replacementPrefab.transform.rotation);
            newObject.transform.SetParent(transform.parent, true);
            newObject.transform.localScale = replacementPrefab.transform.lossyScale;
            newObject.SetActive(true);   // el molde de la version rota esta apagado en la escena

            // encimada exacto sobre la caja: mismo centro de sus mallas
            newObject.transform.position += CentroMallas(gameObject) - CentroMallas(newObject);

            // direccion del golpe: de Velma hacia la caja (en el suelo XZ), las piezas salen hacia el lado opuesto a Velma
            Vector3 dirGolpe = transform.position - pos;
            dirGolpe.y = 0f;
            dirGolpe = dirGolpe.sqrMagnitude > 0.0001f ? dirGolpe.normalized : transform.forward;

            // las piezas estan kinematic (la caja rota se queda armada); el hachazo las suelta para que caigan
            foreach (Rigidbody pieza in newObject.GetComponentsInChildren<Rigidbody>())
            {
                pieza.isKinematic = false;

                // cada pieza: empuje en la direccion del golpe + un poco hacia afuera del centro (se abre) + un poco hacia arriba
                Vector3 haciaAfuera = (pieza.worldCenterOfMass - transform.position).normalized;
                Vector3 impulso = dirGolpe * hachazoFuerza
                                + haciaAfuera * hachazoDispersion
                                + Vector3.up * hachazoArriba;
                pieza.AddForce(impulso * Random.Range(0.8f, 1.2f), ForceMode.Impulse);
                pieza.AddTorque(Random.insideUnitSphere * hachazoGiro, ForceMode.Impulse);   // que giren al salir
            }
        }

        // destruye el model anterior. Destroy es diferido (hasta el final del frame) y su collider seguiria
        // bloqueando casillas: se apaga ya, y el grid se recalcula sin el (las piezas rotas estan en Default: no bloquean)
        gameObject.SetActive(false);
        Physics.SyncTransforms();
        S9_Grid.Instancia.calculaGrid();
        Destroy(gameObject);

        return true;
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        bool fPresionada = keyboard != null && keyboard.fKey.isPressed;

        if (velmaOculta)
        {
            if (!fPresionada) Salir();
            return;   // el contorno sigue prendido mientras esta adentro
        }

        // atrapada = ya esta escondida en otro ataud
        bool cerca = !velma3D.atrapada && !velma3D.muerta && VelmaCerca();
        MostrarContorno(cerca);
        if (cerca && fPresionada) Ocultar();
    }
}
