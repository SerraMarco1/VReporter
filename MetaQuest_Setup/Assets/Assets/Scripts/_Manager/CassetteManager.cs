using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;

public class CassetteManager : MonoBehaviour
{
    [Header("Integrazione Sistema")]
    public HubStateManager hubStateManager;

    [Header("Interfaccia Olografica UX")]
    [Tooltip("Assegna qui il GameObject 'Canvas_LoadingIndicator' posizionato sopra il lettore VCR.")]
    public GameObject loadingIndicatorObject;

    [Header("Impostazioni Rete")]
    [Tooltip("L'indirizzo IP locale del computer che fa da server FastAPI.")]
    public string serverIP = "127.0.0.1";
    public string serverPort = "5000";
    public int requestTimeoutSeconds = 10;

    [Header("Stato Corrente")]
    public bool isCassetteInserted = false;
    public CassetteDataModel currentData;

    private Coroutine activeFetchCoroutine;

    [HideInInspector] public string currentCassetteId;

    public void OnCassetteInserted(string cassetteID)
    {
        if (string.IsNullOrWhiteSpace(cassetteID))
        {
            currentCassetteId = cassetteID;

            Debug.LogError("[CassetteManager Debug] Errore critico: Ricevuto ID cassetta vuoto o nullo. Richiesta HTTP interrotta.");
            return;
        }

        Debug.Log($"[CassetteManager Debug] Innesto rilevato. Avvio OnCassetteInserted per il Comune: '{cassetteID}'");

        // Attivazione immediata del feedback visivo olografico sopra il VCR
        if (loadingIndicatorObject != null)
        {
            loadingIndicatorObject.SetActive(true);
            Debug.Log("[CassetteManager Debug] UX Alert: Indicatore olografico di caricamento ATTIVATO.");
        }
        else
        {
            Debug.LogWarning("[CassetteManager Debug] Avviso: loadingIndicatorObject non referenziato nell'Inspector.");
        }

        if (hubStateManager != null)
        {
            hubStateManager.SendMessage("ShowStatusMessage", hubStateManager.loadingStatusMessage, SendMessageOptions.DontRequireReceiver);
        }
        
        if (activeFetchCoroutine != null)
        {
            StopCoroutine(activeFetchCoroutine);
            Debug.Log("[CassetteManager Debug] Interrotta coroutine di fetch precedente per sovrascrittura rapida.");
        }

        activeFetchCoroutine = StartCoroutine(FetchDataFromServer(cassetteID));
    }

    public void OnCassetteRemoved()
    {
        Debug.Log("[CassetteManager Debug] Espulsione/Rimozione cassetta. Avvio ripulitura moduli multimediali e spegnimento indicatori.");

        // Spegnimento preventivo dell'indicatore di caricamento in caso di estrazione brusca
        if (loadingIndicatorObject != null)
        {
            loadingIndicatorObject.SetActive(false);
            Debug.Log("[CassetteManager Debug] Indicatore olografico DISATTIVATO a seguito della rimozione.");
        }

        VideoPanelManager videoManager = FindFirstObjectByType<VideoPanelManager>();
        if (videoManager != null)
        {
            videoManager.StopAllCoroutines();
            if (videoManager.videoPlayer != null) videoManager.videoPlayer.Stop();
            if (videoManager.narrationAudioSource != null) videoManager.narrationAudioSource.Stop();
            if (videoManager.testoTitolo != null) videoManager.testoTitolo.text = "In attesa di dati...";
            if (videoManager.testoNotizia != null) videoManager.testoNotizia.text = "";
            if (videoManager.mediaDisplay != null) 
            {
                videoManager.mediaDisplay.texture = null;
                videoManager.mediaDisplay.color = Color.black;
            }
        }

        ModelSpawnManager modelManager = FindFirstObjectByType<ModelSpawnManager>();
        if (modelManager != null) modelManager.PulisciTavolino();

        TimelineContentManager timelineManager = FindFirstObjectByType<TimelineContentManager>();
        if (timelineManager != null && timelineManager.timelineRoot != null) timelineManager.timelineRoot.SetActive(false);

        CategoryPanelGenerator categoryManager = FindFirstObjectByType<CategoryPanelGenerator>();
        if (categoryManager != null) categoryManager.ClearPanel();

        ClearCurrentCassetteState(true, hubStateManager != null ? hubStateManager.defaultStatusMessage : "Inserisci una cassetta");
        
        System.GC.Collect();
        AsyncOperation unloadOp = Resources.UnloadUnusedAssets();
        unloadOp.completed += (op) => {
            Debug.Log("[CassetteManager Debug] GARBAGE COLLECTION VRAM COMPLETATA. Memoria Quest 3 purificata con successo.");
        };
    }

    private IEnumerator FetchDataFromServer(string cassetteID)
    {
        string url = $"http://{serverIP}:{serverPort}/api/cassetta/{cassetteID}";
        Debug.Log($"[CassetteManager Debug] Invio richiesta di rete asincrona HTTP GET: {url}");
        
        using (UnityWebRequest webRequest = UnityWebRequest.Get(url))
        {
            webRequest.timeout = requestTimeoutSeconds;
            yield return webRequest.SendWebRequest();

            // DISATTIVAZIONE HARDWARE: Il download è terminato (con successo o errore), spegniamo lo spinner
            if (loadingIndicatorObject != null)
            {
                loadingIndicatorObject.SetActive(false);
                Debug.Log("[CassetteManager Debug] HTTP Stream Concluso. Indicatore olografico DISATTIVATO.");
            }

            if (webRequest.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"[CassetteManager Debug] CRITICAL NETWORK ERROR: {webRequest.error} | Check IP Server locale: {serverIP}");
                ClearCurrentCassetteState(true, "Errore di connessione al Server");
            }
            else
            {
                string jsonResponse = webRequest.downloadHandler.text;
                Debug.Log($"[CassetteManager Debug] Payload scaricato con successo ({jsonResponse.Length} caratteri). Avvio parsing relazionale JSON.");
                
                try
                {
                    currentData = JsonConvert.DeserializeObject<CassetteDataModel>(jsonResponse);
                    
                    if (currentData == null)
                    {
                        Debug.LogError("[CassetteManager Debug] Eccezione Strutturale: Parsing completato ma l'oggetto CassetteDataModel compilato è NULL.");
                        ClearCurrentCassetteState(true, "Dati cassetta non validi");
                        yield break;
                    }

                    Debug.Log($"[CassetteManager Debug] Iniezione Dati Completata. Comune: '{currentData.Comune}' | Categorie Valide Filtrate dal Server: {currentData.Categorie?.Count ?? 0}");

                    isCassetteInserted = true;
                    
                    if (hubStateManager != null)
                    {
                        hubStateManager.TransitionToCassettaInserita(currentData);
                    }
                    else
                    {
                        Debug.LogError("[CassetteManager Debug] Connessione HubStateManager fallita nell'isola operativa. UI congelata.");
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[CassetteManager Debug] ERRORE PARSING JSON DESERIALIZZAZIONE: {e.Message}\nCheck campi nulli o formati non supportati.");
                    ClearCurrentCassetteState(true, "Errore lettura dati cassetta");
                }
            }
        }
    }

    private void ClearCurrentCassetteState(bool transitionHub, string statusMessage = null)
    {
        isCassetteInserted = false;
        currentData = null;

        currentCassetteId = null;

        if (transitionHub && hubStateManager != null)
        {
            hubStateManager.TransitionToDefault(statusMessage);
        }
    }
}