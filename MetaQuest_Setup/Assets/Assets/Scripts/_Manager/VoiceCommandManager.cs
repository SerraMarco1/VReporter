using UnityEngine;
using Oculus.Voice;
using Meta.WitAi;
using Meta.WitAi.Json;
using System.Collections;

public class VoiceCommandManager : MonoBehaviour
{
    [Header("Integrazione Meta Voice SDK")]
    public AppVoiceExperience voiceExperience;

    [Header("Feedback Sistema (VUI)")]
    public AudioSource voiceFeedbackSource;
    public AudioClip listeningBeepClip;

    [Header("Riferimenti al Sistema")]
    public VideoPanelManager videoPanelManager;
    public SnapZone snapZone;
    public HubStateManager hubStateManager;

    private float originalNarrationVolume = 1.0f;
    private bool isAlwaysListeningEnabled = true;

    // Gestione Finestra
    private bool isSystemAwake = false;
    private Coroutine awakeTimerCoroutine;
    [Tooltip("Secondi a disposizione per dire il comando dopo il Bip")]
    public float awakeWindowSeconds = 6.0f; 

    private void Awake()
    {
        if (voiceExperience == null) 
            voiceExperience = GetComponent<AppVoiceExperience>();
            
        if (voiceExperience == null)
            Debug.LogError("[VoiceCommandManager] ERRORE CRITICO: Componente AppVoiceExperience non trovato!");
    }

    private void OnEnable()
    {
        if (voiceExperience != null)
        {
            voiceExperience.VoiceEvents.OnPartialTranscription.AddListener(OnPartialTranscription);
            voiceExperience.VoiceEvents.OnFullTranscription.AddListener(OnFullTranscription);
            voiceExperience.VoiceEvents.OnResponse.AddListener(OnWitResponse); 
            voiceExperience.VoiceEvents.OnRequestCompleted.AddListener(OnRequestCompleted);
            voiceExperience.VoiceEvents.OnError.AddListener(OnVoiceError);
            voiceExperience.VoiceEvents.OnStoppedListening.AddListener(OnStoppedListeningHardware);
            Debug.Log("[VoiceCommandManager] Eventi Meta Voice SDK registrati correttamente.");
        }
    }

    private void OnDisable()
    {
        if (voiceExperience != null)
        {
            voiceExperience.VoiceEvents.OnPartialTranscription.RemoveListener(OnPartialTranscription);
            voiceExperience.VoiceEvents.OnFullTranscription.RemoveListener(OnFullTranscription);
            voiceExperience.VoiceEvents.OnResponse.RemoveListener(OnWitResponse);
            voiceExperience.VoiceEvents.OnRequestCompleted.RemoveListener(OnRequestCompleted);
            voiceExperience.VoiceEvents.OnError.RemoveListener(OnVoiceError);
            voiceExperience.VoiceEvents.OnStoppedListening.RemoveListener(OnStoppedListeningHardware);
            Debug.Log("[VoiceCommandManager] Eventi Meta Voice SDK rimossi.");
        }
    }

    private void Start()
    {
        Debug.Log("[VoiceCommandManager] Avvio del sistema VUI in modalità continua.");
        ShowInVR("Inizializzazione VUI (Ascolto Continuo NLU)...");
        Invoke(nameof(ActivateMicrophone), 1.5f); 
    }

    private void ActivateMicrophone()
    {
        if (isAlwaysListeningEnabled && voiceExperience != null && !voiceExperience.Active)
        {
            Debug.Log("[VoiceCommandManager] Tentativo di attivazione hardware del microfono...");
            voiceExperience.Activate();
            
            if (!isSystemAwake) 
                ShowInVR("Microfono Attivo. Pronuncia: Ehi sistema");
        }
    }

    private void RinfrescaFinestraAscolto()
    {
        if (awakeTimerCoroutine != null)
        {
            StopCoroutine(awakeTimerCoroutine);
        }
        awakeTimerCoroutine = StartCoroutine(AwakeWindowRoutine());
    }

    private void OnPartialTranscription(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        
        Debug.Log($"[VoiceCommandManager] Trascrizione Parziale: {text}");
        ShowInVR($"[Ascolto]: {text}");

        if (isSystemAwake) 
        {
            RinfrescaFinestraAscolto();
            return; 
        }

        string lowerText = text.ToLowerInvariant();
        if (lowerText.Contains("ehi sistema") || lowerText.Contains("hey sistema") || lowerText.Contains("sistema"))
        {
            WakeUpSystem();
        }
    }

    private void WakeUpSystem()
    {
        if (isSystemAwake) return;
        
        Debug.Log("[VoiceCommandManager] Scatto Wake Phrase rilevato da trascrizione parziale.");
        isSystemAwake = true;
        TriggerListeningFeedback();
        ShowInVR("WAKE PHRASE RICONOSCIUTA! Comando...");
        RinfrescaFinestraAscolto();
    }

    private IEnumerator AwakeWindowRoutine()
    {
        Debug.Log($"[VoiceCommandManager] Apertura finestra di ascolto comandi per {awakeWindowSeconds} secondi.");
        yield return new WaitForSeconds(awakeWindowSeconds);
        
        if (isSystemAwake)
        {
            Debug.Log("[VoiceCommandManager] Finestra temporale scaduta senza comandi validi. Ritorno in standby.");
            isSystemAwake = false;
            RestoreVolume();
            ShowInVR("Timeout comando. Torno in attesa di 'Ehi sistema'.");
        }
    }

    private void OnFullTranscription(string text)
    {
        Debug.Log($"[VoiceCommandManager] Trascrizione Finale Consolidata: '{text}'");
    }

    private void OnWitResponse(WitResponseNode response)
    {
        string rawText = response["text"]?.Value ?? "";
        Debug.Log($"[VoiceCommandManager VUI] Risposta NLU ricevuta. Testo rilevato: '{rawText}'");

        string cleanedText = rawText.ToLowerInvariant().Replace(".", "").Replace(",", "").Replace("?", "").Replace("!", "").Trim();
        if (string.IsNullOrEmpty(cleanedText))
        {
            Debug.Log("[VoiceCommandManager VUI] Trascrizione vuota o non valida. Ignoro.");
            return; 
        }

        // BI-PASS DI SICUREZZA: Controlla se la frase finale contiene la wakeword anche se la parziale ha fallito
        bool contieneWakeWord = cleanedText.Contains("ehi sistema") || cleanedText.Contains("hey sistema") || cleanedText.Contains("sistema");
        
        if (!isSystemAwake && !contieneWakeWord)
        {
            Debug.Log("[VoiceCommandManager VUI] Richiesta scartata: Il sistema è addormentato e la stringa non contiene la wake word.");
            return;
        }

        // Forza il risveglio immediato se l'utente ha parlato velocemente (Auto-Wake)
        if (!isSystemAwake && contieneWakeWord)
        {
            Debug.Log("[VoiceCommandManager VUI] Auto-Wake attivato da stringa finale consolidata.");
            isSystemAwake = true;
            TriggerListeningFeedback();
        }

        // Isola il vero comando togliendo la wake phrase iniziale
        string coreText = cleanedText;
        string[] wakePhrases = { "ehi sistema", "hey sistema", "sistema" };
        foreach (string wake in wakePhrases)
        {
            if (coreText.StartsWith(wake))
            {
                coreText = coreText.Substring(wake.Length).Trim();
                break;
            }
        }

        if (string.IsNullOrEmpty(coreText))
        {
            Debug.Log("[VoiceCommandManager VUI] Identificata solo la wake phrase isolata. Resto sveglio in attesa del comando.");
            RinfrescaFinestraAscolto();
            return;
        }

        Debug.Log($"[VoiceCommandManager VUI] Stringa core depurata pronta per esecuzione: '{coreText}'");

        // Estrazione Intento da Wit.ai
        string intentName = "";
        var intents = response["intents"];
        if (intents != null && intents.Count > 0)
        {
            intentName = intents[0]["name"].Value;
        }

        // Fallback algoritmico locale deterministico se il cloud fallisce l'intento ma ha il testo corretto
        if (string.IsNullOrEmpty(intentName))
        {
            if (coreText.Contains("pausa") || coreText.Contains("ferma") || coreText.Contains("stop")) intentName = "Intent_Pausa";
            else if (coreText.Contains("avvia") || coreText.Contains("play") || coreText.Contains("riprendi") || coreText.Contains("continua")) intentName = "Intent_Avvia";
            else if (coreText.Contains("avanti") || coreText.Contains("salta")) intentName = "Intent_Avanti";
            else if (coreText.Contains("indietro") || coreText.Contains("torna")) intentName = "Intent_Indietro";
            else if (coreText.Contains("silenzia") || coreText.Contains("silenzio") || coreText.Contains("muto") || coreText.Contains("zitto") || coreText.Contains("audio off")) intentName = "Intent_Silenzia";
            else if (coreText.Contains("audio") || coreText.Contains("voce") || coreText.Contains("parla") || coreText.Contains("attiva")) intentName = "Intent_AttivaAudio";
            else if (coreText.Contains("espelli") || coreText.Contains("togli") || coreText.Contains("rimuovi")) intentName = "Intent_Espelli";
        }

        // ESECUZIONE COMANDI FISICI HARDWARE
        if (!string.IsNullOrEmpty(intentName))
        {
            Debug.Log($"[VoiceCommandManager VUI] Esecuzione intento hardware deterministico: {intentName}");
            ShowInVR($"ESEGUITO: {intentName}");
            ExecuteIntent(intentName);

            isSystemAwake = false;
            if (awakeTimerCoroutine != null) StopCoroutine(awakeTimerCoroutine);
            RestoreVolume();
            return;
        }

        // STRADAMENTO PIPELINE CONVERSAZIONALE RAG / LLM
        Debug.Log("[VoiceCommandManager VUI] Nessun intento hardware mappato. Tratto la stringa come query aperta per il RAG.");

        VRALChatManager chatManager = FindFirstObjectByType<VRALChatManager>();
        TimelineContentManager timelineManager = FindFirstObjectByType<TimelineContentManager>();
        CassetteManager cassManager = FindFirstObjectByType<CassetteManager>();

        bool haNotiziaAttiva = videoPanelManager != null && videoPanelManager.HasActivePlayback;

        if (chatManager != null && haNotiziaAttiva && timelineManager != null && cassManager != null)
        {
            string cassetteId = cassManager.currentCassetteId;
            
            // Fallback per recuperare l'ID se non salvato in cache
            if (string.IsNullOrEmpty(cassetteId) && snapZone != null && snapZone.endPosition != null)
            {
                CassetteIdentity[] tutteLeCassette = FindObjectsByType<CassetteIdentity>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                float minimaDistanza = 0.08f; 
                foreach (var cassetta in tutteLeCassette)
                {
                    if (cassetta != null && !string.IsNullOrEmpty(cassetta.cassetteID))
                    {
                        float dist = Vector3.Distance(cassetta.transform.position, snapZone.endPosition.position);
                        if (dist < minimaDistanza)
                        {
                            minimaDistanza = dist;
                            cassetteId = cassetta.cassetteID;
                        }
                    }
                }
                if (!string.IsNullOrEmpty(cassetteId)) cassManager.currentCassetteId = cassetteId; 
            }

            string categoryName = timelineManager.currentCategoryName;
            string newsId = timelineManager.GetActiveNewsId();

            if (!string.IsNullOrEmpty(cassetteId) && !string.IsNullOrEmpty(categoryName) && !string.IsNullOrEmpty(newsId))
            {
                Debug.Log($"[VoiceCommandManager VUI] Iniezione query nel VRALChatManager. Testo: '{coreText}'");
                ShowInVR("Domanda accettata. Interrogazione assistente olografico...");
                chatManager.InviaDomandaContestuale(coreText, cassetteId, categoryName, newsId);

                isSystemAwake = false;
                if (awakeTimerCoroutine != null) StopCoroutine(awakeTimerCoroutine);
                RestoreVolume();
                return;
            }
        }

        // Gestione errori di contesto non caricato
        string messaggioErrore = "Spiacente, non ho compreso la richiesta o la notizia non è attiva.";
        if (videoPanelManager != null && !videoPanelManager.HasActivePlayback)
        {
            messaggioErrore = "Contesto assente. Seleziona una notizia prima di fare domande.";
        }
        else if (chatManager != null && chatManager.isAiThinking)
        {
            messaggioErrore = "Sto già elaborando un testo. Attendi la risposta dell'ologramma.";
        }

        Debug.LogWarning($"[VoiceCommandManager VUI] Fallimento instradamento comandi: {messaggioErrore}");
        ShowInVR(messaggioErrore);
        isSystemAwake = false;
        if (awakeTimerCoroutine != null) StopCoroutine(awakeTimerCoroutine);
        RestoreVolume();
    }

    private void ExecuteIntent(string intentName)
    {
        switch (intentName)
        {
            case "Intent_Avvia":
                if (videoPanelManager != null) videoPanelManager.PlayMedia();
                break;
            case "Intent_Pausa":
                if (videoPanelManager != null) videoPanelManager.PauseMedia();
                break;
            case "Intent_Silenzia":
                if (videoPanelManager != null) videoPanelManager.MuteAudio();
                break;
            case "Intent_AttivaAudio":
                if (videoPanelManager != null) videoPanelManager.UnmuteAudio();
                break;
            case "Intent_Avanti":
                if (videoPanelManager != null) videoPanelManager.SeekRelative(10f);
                break;
            case "Intent_Indietro":
                if (videoPanelManager != null) videoPanelManager.SeekRelative(-10f);
                break;
            case "Intent_Espelli":
                if (snapZone != null) snapZone.EjectCurrentCassette();
                break;
        }
    }

    private void TriggerListeningFeedback()
    {
        if (videoPanelManager != null && videoPanelManager.narrationAudioSource != null)
        {
            originalNarrationVolume = videoPanelManager.narrationAudioSource.volume;
            videoPanelManager.narrationAudioSource.volume = originalNarrationVolume * 0.3f; // Audio Ducking [cite: 467, 590, 804]
            Debug.Log("[VoiceCommandManager] Audio ducking attivato (-70% volume narrazione).");
        }

        if (voiceFeedbackSource != null && listeningBeepClip != null)
        {
            voiceFeedbackSource.PlayOneShot(listeningBeepClip);
        }
    }

    private void RestoreVolume()
    {
        if (videoPanelManager != null && videoPanelManager.narrationAudioSource != null)
        {
            videoPanelManager.narrationAudioSource.volume = originalNarrationVolume;
            Debug.Log("[VoiceCommandManager] Volume narrazione ripristinato.");
        }
    }

    private void OnRequestCompleted()
    {
        Debug.Log("[VoiceCommandManager] Chiamata conclusa su Wit.ai. Predisposizione riavvio cattura.");
        StartCoroutine(ReactivateRoutine());
    }

    private void OnVoiceError(string error, string message)
    {
        if (error != "Timeout") 
            Debug.LogError($"[VoiceCommandManager SDK Error] Errore: {error} | Dettaglio: {message}");
            
        StartCoroutine(ReactivateRoutine());
    }

    private void OnStoppedListeningHardware()
    {
        Debug.Log("[VoiceCommandManager] Il microfono ha interrotto la cattura hardware.");
        StartCoroutine(ReactivateRoutine());
    }

    private IEnumerator ReactivateRoutine()
    {
        yield return new WaitForSeconds(0.2f);
        if (isAlwaysListeningEnabled) ActivateMicrophone();
    }

    private void ShowInVR(string message)
    {
        if (hubStateManager != null)
        {
            hubStateManager.ShowStatusMessage(message);
        }
    }
}