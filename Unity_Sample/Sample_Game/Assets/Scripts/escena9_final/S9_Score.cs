using System.Runtime.Serialization;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class S9_Score : MonoBehaviour
{
    static public S9_Score instancia;
    public GameObject[] corazones;
    public GameObject levelUI;
    public GameObject deadScreen;       // grafico de YOU DIED (desactivado hasta que Velma muere)
    public GameObject continueButton;   // boton Continue (desactivado hasta que Velma muere)
    private int lcnt;
    

    void Start()
    {
        instancia = this;
        lcnt = 0;

        // el boton Continue reinicia la escena
        continueButton.GetComponent<Button>().onClick.AddListener(Continuar);
    }

    public static void quitarCorazon()
    {
        foreach (GameObject c in instancia.corazones) {
            if (c.activeSelf)
            {
                c.SetActive(false);
                break;
            }
        }
    }

    // true = ya no queda ningun corazon activo (Velma muere)
    public static bool SinCorazones()
    {
        foreach (GameObject c in instancia.corazones)
            if (c.activeSelf) return false;
        return true;
    }

    // Velma murio: muestra YOU DIED + boton Continue y suena el sonido de dark souls
    public static void GameOver()
    {
        instancia.deadScreen.SetActive(true);
        instancia.continueButton.SetActive(true);
        S9_SoundControl.play_death_sound();
    }

    // boton Continue: vuelve a cargar la escena (todo regresa a como estaba al inicio)
    public void Continuar()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public static void LevelUp()
    {
        TextMeshProUGUI txtMesh = instancia.levelUI.GetComponent<TextMeshProUGUI>();
        if (txtMesh != null)
        {
            instancia.lcnt++;
            txtMesh.text = instancia.lcnt.ToString();
        }
        
    }

}
