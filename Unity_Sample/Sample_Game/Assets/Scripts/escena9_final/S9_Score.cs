using System.Runtime.Serialization;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public class S9_Score : MonoBehaviour
{
    static public S9_Score instancia;
    public GameObject[] corazones;
    public GameObject levelUI;
    public GameObject deadScreen;
    private int lcnt;
    

    void Start()
    {
        instancia = this;
        lcnt = 0;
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
        instancia.deadScreen.SetActive(true);
        return true;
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
