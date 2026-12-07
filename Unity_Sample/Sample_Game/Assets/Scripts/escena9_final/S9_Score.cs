using System.Runtime.Serialization;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public class S9_Score : MonoBehaviour
{
    static public S9_Score instancia;
    public GameObject[] corazones;
    public GameObject levelUI;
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
