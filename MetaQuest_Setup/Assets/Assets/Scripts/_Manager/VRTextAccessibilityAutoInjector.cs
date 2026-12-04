using UnityEngine;
using TMPro;

public class VRTextAccessibilityAutoInjector : MonoBehaviour
{
    private void Awake()
    {
        EseguiIniezioneAutomaticaComponenti();
    }

    private void Start()
    {
        // Seconda scansione di sicurezza per intercettare elementi inizializzati tardi da altri manager
        EseguiIniezioneAutomaticaComponenti();
    }

    public void EseguiIniezioneAutomaticaComponenti()
    {
        TMP_Text[] tuttiITestiDellaScena = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        
        int testiTrovati = tuttiITestiDellaScena.Length;

        for (int i = 0; i < testiTrovati; i++)
        {
            TMP_Text testoCorrente = tuttiITestiDellaScena[i];
            
            if (testoCorrente == null) continue;
            if (testoCorrente.gameObject.name == "Label_Stato_Taglia") continue;

            VRTextAccessibilityListener listenerEsistente = testoCorrente.GetComponent<VRTextAccessibilityListener>();

            if (listenerEsistente == null)
            {
                testoCorrente.gameObject.AddComponent<VRTextAccessibilityListener>();
            }
        }
    }
}