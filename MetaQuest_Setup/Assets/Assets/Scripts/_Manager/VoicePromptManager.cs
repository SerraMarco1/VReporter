using UnityEngine;

public class VoicePromptManager : MonoBehaviour
{
    private enum PromptState { None, InsertCassette, SelectCategory }

    [Header("Integrazione Sistema")]
    public HubStateManager hubStateManager;
    public VideoPanelManager videoPanelManager;

    [Header("Voce Guida")]
    public AudioSource promptAudioSource;
    public AudioClip insertCassettePrompt;
    public AudioClip selectCategoryPrompt;

    [Header("Tempi")]
    public float promptIntervalSeconds = 15f;
    public float startupDelaySeconds = 1f;

    private PromptState currentPromptState = PromptState.None;
    private float nextPromptTime;

    private void Start()
    {
        if (hubStateManager == null) hubStateManager = FindFirstObjectByType<HubStateManager>();
        if (videoPanelManager == null) videoPanelManager = FindFirstObjectByType<VideoPanelManager>();

        // FIX DEFINITIVO: Creiamo un AudioSource indipendente e sicuro per i prompt di sistema.
        // Impedisce i blocchi se nell'Inspector era stato assegnato lo stesso del video.
        if (promptAudioSource == null || (videoPanelManager != null && promptAudioSource == videoPanelManager.narrationAudioSource))
        {
            promptAudioSource = gameObject.AddComponent<AudioSource>();
            promptAudioSource.playOnAwake = false;
            promptAudioSource.spatialBlend = 0f; // Audio in testa (2D, voce di sistema)
        }

        currentPromptState = DetermineState();
        ScheduleNext(startupDelaySeconds);
    }

    private void Update()
{
    PromptState nextState = DetermineState();

    // Appena la macchina a stati cambia (es. la cassetta viene espulsa o inserita)
    if (nextState != currentPromptState)
    {
        // LOG DI SICUREZZA: Scatta una sola volta al cambio di stato, non ad ogni frame!
        if (nextState == PromptState.None && videoPanelManager.HasActivePlayback)
        {
            Debug.Log("[VoicePromptManager Debug] Contenuto attivo rilevato in playlist. Voce guida disattivata temporaneamente.");
        }

        currentPromptState = nextState;
        // Diamo 1 secondo esatto di respiro al sistema prima di far parlare la voce guida
        ScheduleNext(1.0f);
    }

    if (Time.unscaledTime >= nextPromptTime && currentPromptState != PromptState.None)
    {
        PlayCurrentPrompt();
        ScheduleNext(promptIntervalSeconds);
    }
}

    private PromptState DetermineState()
    {
        if (hubStateManager == null || videoPanelManager == null) 
        {
            return PromptState.None;
        }

        // Se siamo nello stato iniziale, suggerisci di inserire la cassetta
        if (hubStateManager.currentState == HubState.Default)
        {
            return PromptState.InsertCassette;
        }

        if (hubStateManager.currentState == HubState.CassettaInserita)
        {
            // FIX CRITICO: Se la pulsantiera o il video panel hanno un contenuto multimediale 
            // attivo in timeline (anche se temporaneamente in PAUSA), la voce guida deve tacere.
            if (videoPanelManager.HasActivePlayback)
            {
                return PromptState.None;
            }

            return PromptState.SelectCategory;
        }

        return PromptState.None;
    }

    private void PlayCurrentPrompt()
    {
        if (promptAudioSource == null) return;

        AudioClip clip = null;
        if (currentPromptState == PromptState.InsertCassette) clip = insertCassettePrompt;
        else if (currentPromptState == PromptState.SelectCategory) clip = selectCategoryPrompt;

        if (clip != null)
        {
            promptAudioSource.Stop();
            promptAudioSource.PlayOneShot(clip);
            Debug.Log($"[VoicePromptManager] Riproduzione voce guida: {clip.name}");
        }
    }

    private void ScheduleNext(float delay)
    {
        nextPromptTime = Time.unscaledTime + Mathf.Max(0f, delay);
    }
}