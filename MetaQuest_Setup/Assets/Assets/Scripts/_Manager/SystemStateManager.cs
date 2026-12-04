using UnityEngine;
using UnityEngine.SceneManagement; // Fondamentale per gestire le scene
using System.Collections;

public class SystemStateManager : MonoBehaviour
{
    [Header("Impostazioni Transizione")]
    [Tooltip("Quanto tempo impiega lo schermo a diventare nero")]
    public float fadeDuration = 1.0f;
    
    [Tooltip("Inserisci il nome esatto della Scena da caricare")]
    public string sceneToLoad = "01_DefaultScene";

    // Riferimento al fader di Meta
    private OVRScreenFade screenFader;

    private void Start()
    {
        // Cerchiamo OVRScreenFade nella scena (sul CenterEyeAnchor)
        screenFader = FindFirstObjectByType<OVRScreenFade>();
        
        if (screenFader == null)
        {
            Debug.LogWarning("OVRScreenFade non trovato in BootScene! Aggiungilo al CenterEyeAnchor.");
        }
    }

    // Questa funzione è ancora chiamata dal tuo bottone
    public void TransitionToDefaultState()
    {
        Debug.Log("Transizione asincrona alla Scena Hub avviata.");
        StartCoroutine(LoadNextSceneRoutine());
    }

    // Coroutine per il caricamento asincrono mascherato
    private IEnumerator LoadNextSceneRoutine()
    {
        if (string.IsNullOrWhiteSpace(sceneToLoad))
        {
            Debug.LogError("[SystemStateManager] Nessuna scena di destinazione configurata.");
            yield break;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneToLoad))
        {
            Debug.LogError($"[SystemStateManager] La scena '{sceneToLoad}' non e' inclusa nei Build Settings.");
            yield break;
        }

        // 1. DISSOLVENZA A NERO
        if (screenFader != null)
        {
            screenFader.fadeTime = fadeDuration; 
            screenFader.FadeOut();               
            
            // Aspettiamo che lo schermo sia completamente nero
            yield return new WaitForSeconds(fadeDuration); 
        }

        // 2. CARICAMENTO ASINCRONO DELLA NUOVA SCENA
        // Questo carica la scena in background senza bloccare il visore
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneToLoad);
        if (asyncLoad == null)
        {
            Debug.LogError($"[SystemStateManager] LoadSceneAsync ha restituito null per '{sceneToLoad}'.");
            yield break;
        }

        // Aspettiamo finché l'operazione non è completata al 100%
        while (!asyncLoad.isDone)
        {
            yield return null; // Salta al frame successivo e continua ad aspettare
        }
        
        // Quando il caricamento e' finito, Unity distruggera' automaticamente
        // questa scena e avviera' la scena configurata.
    }
}
