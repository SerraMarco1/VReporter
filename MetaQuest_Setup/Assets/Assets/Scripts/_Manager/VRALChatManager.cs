using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;

public class VRALChatManager : MonoBehaviour
{
    [Header("Integrazione Moduli Core")]
    public CassetteManager cassetteManager;
    public VideoPanelManager videoPanelManager;
    public HubStateManager hubStateManager;

    [Header("Sorgente Audio Risposta AI")]
    [Tooltip("Assegna un AudioSource dedicato (posizionato sullo Schermo Centrale) configurato con Spatial Blend a 1 per la spazializzazione VR.")]
    public AudioSource aiChatAudioSource;

    [Header("Configurazione Rete (Watchdog)")]
    [Tooltip("Timeout massimo per l'elaborazione dell'LLM + TTS sul server.")]
    public int chatTimeoutSeconds = 15;

    [Header("Stato Corrente (Cache di Contesto)")]
    public bool isAiThinking = false;
    
    // Variabili di tracciamento per esporre lo stato della VUI alla scena
    [HideInInspector] public string ultimaRispostaTestuale;
    private AudioClip clipRispostaCorrente;

    // Strutture dati speculari ai modelli Pydantic del server FastAPI
    [Serializable]
    public class ChatRequestPayload
    {
        [JsonProperty("cassette_id")] public string cassette_id;
        [JsonProperty("categoria_nome")] public string categoria_nome;
        [JsonProperty("news_id")] public string news_id;
        [JsonProperty("domanda_utente")] public string domanda_utente;
    }

    [Serializable]
    public class ChatResponsePayload
    {
        [JsonProperty("risposta_testo")] public string risposta_testo;
        [JsonProperty("audio_url")] public string audio_url;
    }

    private void Start()
    {
        // Risoluzione difensiva dei riferimenti se non agganciati nell'Inspector
        if (cassetteManager == null) cassetteManager = FindFirstObjectByType<CassetteManager>();
        if (videoPanelManager == null) videoPanelManager = FindFirstObjectByType<VideoPanelManager>();
        if (hubStateManager == null) hubStateManager = FindFirstObjectByType<HubStateManager>();

        if (aiChatAudioSource == null)
        {
            aiChatAudioSource = gameObject.AddComponent<AudioSource>();
            aiChatAudioSource.playOnAwake = false;
            aiChatAudioSource.spatialBlend = 1.0f; // Configurazione spaziale nativa 3D
            Debug.LogWarning("[VRALChatManager Debug] AudioSource non assegnato. Creato componente interno spazializzato.");
        }
    }

    /// <summary>
    /// Punto di ingresso pubblico per avviare la conversazione AI contestuale.
    /// Può essere invocato direttamente dal VoiceCommandManager o da trigger di debug.
    /// </summary>
    public void InviaDomandaContestuale(string domanda, string cassetteId, string categoriaNome, string newsId)
    {
        if (isAiThinking)
        {
            Debug.LogWarning("[VRALChatManager Debug] Chiamata ignorata: L'LLM sta già elaborando una risposta precedente.");
            return;
        }

        if (string.IsNullOrWhiteSpace(domanda))
        {
            Debug.LogError("[VRALChatManager Debug] Errore: La stringa della domanda utente è vuota. Interruzione POST.");
            return;
        }

        Debug.Log($"[VRALChatManager Debug] Avvio pipeline conversazionale. Domanda: '{domanda}' | Contesto: {cassetteId} -> {categoriaNome} -> {newsId}");
        StartCoroutine(ExecuteChatPipelineRoutine(domanda, cassetteId, categoriaNome, newsId));
    }

    private IEnumerator ExecuteChatPipelineRoutine(string domanda, string cassetteId, string categoriaNome, string newsId)
    {
        isAiThinking = true;

        // 1. MISURA DI COMFORT UX: Se la notizia è in riproduzione, mettiamola in pausa per far spazio all'interazione vocale
        if (videoPanelManager != null && videoPanelManager.HasActivePlayback && !videoPanelManager.IsPlaybackPaused)
        {
            videoPanelManager.PauseMedia();
            Debug.Log("[VRALChatManager Debug] Riproduzione notizia principale messa in PAUSA per consentire l'ascolto dell'AI.");
        }

        // 2. FEEDBACK VISIVO: Notifichiamo l'utente tramite i messaggi di stato dell'Hub
        InviaMessaggioStatoHub("Elaborazione approfondimento AI...");

        // 3. COMPOSIZIONE E SERIALIZZAZIONE PAYLOAD JSON (Newtonsoft.Json)
        ChatRequestPayload payload = new ChatRequestPayload
        {
            cassette_id = cassetteId,
            categoria_nome = categoriaNome,
            news_id = newsId,
            domanda_utente = domanda
        };

        string jsonBody = JsonConvert.SerializeObject(payload);
        string urlEndpoint = $"http://{cassetteManager.serverIP}:{cassetteManager.serverPort}/api/chat/notizia";

        // 4. PREPARAZIONE DELLA CHIAMATA HTTP POST ASINCRONA
        using (UnityWebRequest webRequest = new UnityWebRequest(urlEndpoint, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
            webRequest.uploadHandler = new UploadHandlerRaw(bodyRaw);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");
            webRequest.timeout = chatTimeoutSeconds;

            yield return webRequest.SendWebRequest();

            // 5. GESTIONE ERRORI DI RETE HARDWARE
            if (webRequest.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"[VRALChatManager Debug] CRITICAL NETWORK ERROR durante la chat: {webRequest.error}");
                InviaMessaggioStatoHub("Errore di connessione con l'AI.");
                ResetChatState();
                yield break;
            }

            // 6. PARSING DELLA RISPOSTA LLM
            string jsonResponse = webRequest.downloadHandler.text;
            ChatResponsePayload responseData = null;

            try
            {
                responseData = JsonConvert.DeserializeObject<ChatResponsePayload>(jsonResponse);
            }
            catch (Exception e)
            {
                Debug.LogError($"[VRALChatManager Debug] Errore parsing JSON risposta della chat: {e.Message}");
                InviaMessaggioStatoHub("Errore di lettura dati dall'AI.");
                ResetChatState();
                yield break;
            }

            if (responseData == null || string.IsNullOrEmpty(responseData.risposta_testo))
            {
                Debug.LogError("[VRALChatManager Debug] Risposta LLM vuota o corrotta.");
                InviaMessaggioStatoHub("Nessuna risposta ricevuta dall'AI.");
                ResetChatState();
                yield break;
            }

            // Aggiornamento della cache locale dei testi
            ultimaRispostaTestuale = responseData.risposta_testo;
            Debug.Log($"[VRALChatManager Debug] Risposta LLM Ricevuta: '{ultimaRispostaTestuale}'");
            
            // Mostriamo la risposta anche come sottotitolo/stato visivo nell'Hub
            InviaMessaggioStatoHub(ultimaRispostaTestuale);

            // 7. DOWNLOAD E STREAMING DEL FILE AUDIO NEURALE MP3
            if (!string.IsNullOrEmpty(responseData.audio_url))
            {
                yield return StartCoroutine(DownloadAndPlayChatVoiceRoutine(responseData.audio_url));
            }
            else
            {
                Debug.LogWarning("[VRALChatManager Debug] URL Audio assente nel payload. Riproduzione vocale saltata.");
                ResetChatState();
            }
        }
    }

    private IEnumerator DownloadAndPlayChatVoiceRoutine(string urlAudio)
    {
        Debug.Log($"[VRALChatManager Debug] Avvio download asincrono MP3 della chat: {urlAudio}");

        using (UnityWebRequest audioRequest = UnityWebRequestMultimedia.GetAudioClip(urlAudio, AudioType.MPEG))
        {
            // Abilitiamo lo streaming in background per conformità con le Range Requests del server
            ((DownloadHandlerAudioClip)audioRequest.downloadHandler).streamAudio = true;

            yield return audioRequest.SendWebRequest();

            if (audioRequest.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"[VRALChatManager Debug] Errore scaricamento audio TTS della chat: {audioRequest.error}");
                ResetChatState();
                yield break;
            }

            // ANTI-CRASH E PULIZIA RAM: Liberiamo la clip precedente prima di instanziare la nuova
            if (clipRispostaCorrente != null)
            {
                clipRispostaCorrente.UnloadAudioData();
                Destroy(clipRispostaCorrente);
            }

            clipRispostaCorrente = DownloadHandlerAudioClip.GetContent(audioRequest);

            if (aiChatAudioSource != null && clipRispostaCorrente != null)
            {
                aiChatAudioSource.Stop();
                aiChatAudioSource.clip = clipRispostaCorrente;
                aiChatAudioSource.Play();
                Debug.Log("[VRALChatManager Debug] Riproduzione vocale dell'AI avviata nell'AudioSource centrale.");
                
                // Attendiamo la fine della riproduzione vocale prima di sbloccare ufficialmente lo stato di ascolto
                yield return new WaitForSeconds(clipRispostaCorrente.length);
            }
        }

        ResetChatState();
    }

    private void ResetChatState()
    {
        isAiThinking = false;
        Debug.Log("[VRALChatManager Debug] Pipeline conclusa. Reset dello stato 'AiThinking' completato.");
    }

    private void InviaMessaggioStatoHub(string messaggio)
    {
        if (hubStateManager != null)
        {
            hubStateManager.ShowStatusMessage(messaggio);
        }
        else if (videoPanelManager != null)
        {
            videoPanelManager.ShowStatusMessage(messaggio);
        }
    }
}