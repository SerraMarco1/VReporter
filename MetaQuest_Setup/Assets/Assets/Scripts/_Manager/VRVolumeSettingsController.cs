using UnityEngine;
using UnityEngine.UI;

public class VRVolumeSettingsController : MonoBehaviour
{
    [Header("Navigazione Sotto-Pannelli UI")]
    [SerializeField] private Toggle volumeCategoryToggle;
    [SerializeField] private Toggle backToSettingsToggle;
    [SerializeField] private GameObject settingsMainGrid;
    [SerializeField] private GameObject volumePanelRoot;

    [Header("I 3 Slider del Volume")]
    [SerializeField] private Slider sliderGenerale;
    [SerializeField] private Slider sliderNarrazione;
    [SerializeField] private Slider sliderVoceSistema;

    // Riferimenti ai manager di sistema per recuperare le sorgenti audio
    private VideoPanelManager _videoPanelManager;
    private VoicePromptManager _voicePromptManager;
    private VRALChatManager _vralChatManager;

    private void Start()
    {
        ResolveSystemReferences();
        InitializeSlidersConfiguration();
        SubscribeEvents();

        // Stato iniziale: mostra la griglia principale delle impostazioni, nascondi i volumi
        SetSubPanelViewState(true, false);
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
    }

    private void ResolveSystemReferences()
    {
        _videoPanelManager = FindFirstObjectByType<VideoPanelManager>();
        _voicePromptManager = FindFirstObjectByType<VoicePromptManager>();
        _vralChatManager = FindFirstObjectByType<VRALChatManager>();

        if (_videoPanelManager == null) Debug.LogError("[VRVolumeSettingsController Critical] VideoPanelManager non trovato nella scena!");
        if (_voicePromptManager == null) Debug.LogError("[VRVolumeSettingsController Critical] VoicePromptManager non trovato nella scena!");
        if (_vralChatManager == null) Debug.LogError("[VRVolumeSettingsController Critical] VRALChatManager non trovato nella scena!");
    }

    private void InitializeSlidersConfiguration()
    {
        // 1. Configurazione Slider Generale (AudioListener globale di Unity)
        ConfigureSlider(sliderGenerale, AudioListener.volume);
        Debug.Log($"[VRVolumeSettingsController] Sincronizzato Slider Generale al {AudioListener.volume * 100:F0}%");

        // 2. Configurazione Slider Narrazione Notizia
        if (_videoPanelManager != null && _videoPanelManager.narrationAudioSource != null)
        {
            ConfigureSlider(sliderNarrazione, _videoPanelManager.narrationAudioSource.volume);
            Debug.Log($"[VRVolumeSettingsController] Sincronizzato Slider Narrazione al {_videoPanelManager.narrationAudioSource.volume * 100:F0}%");
        }

        // 3. Configurazione Slider Voce Sistema (Prendiamo come riferimento la voce guida)
        if (_voicePromptManager != null && _voicePromptManager.promptAudioSource != null)
        {
            ConfigureSlider(sliderVoceSistema, _voicePromptManager.promptAudioSource.volume);
            Debug.Log($"[VRVolumeSettingsController] Sincronizzato Slider Voce Sistema al {_voicePromptManager.promptAudioSource.volume * 100:F0}%");
        }
    }

    private void ConfigureSlider(Slider slider, float initialValue)
    {
        if (slider == null) return;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.value = initialValue;
    }

    private void SubscribeEvents()
    {
        if (volumeCategoryToggle != null) volumeCategoryToggle.onValueChanged.AddListener(OnVolumeCategoryToggleChanged);
        if (backToSettingsToggle != null) backToSettingsToggle.onValueChanged.AddListener(OnBackToSettingsToggleChanged);
        
        if (sliderGenerale != null) sliderGenerale.onValueChanged.AddListener(OnSliderGeneraleChanged);
        if (sliderNarrazione != null) sliderNarrazione.onValueChanged.AddListener(OnSliderNarrazioneChanged);
        if (sliderVoceSistema != null) sliderVoceSistema.onValueChanged.AddListener(OnSliderVoceSistemaChanged);
    }

    private void UnsubscribeEvents()
    {
        if (volumeCategoryToggle != null) volumeCategoryToggle.onValueChanged.RemoveListener(OnVolumeCategoryToggleChanged);
        if (backToSettingsToggle != null) backToSettingsToggle.onValueChanged.RemoveListener(OnBackToSettingsToggleChanged);
        
        if (sliderGenerale != null) sliderGenerale.onValueChanged.RemoveListener(OnSliderGeneraleChanged);
        if (sliderNarrazione != null) sliderNarrazione.onValueChanged.RemoveListener(OnSliderNarrazioneChanged);
        if (sliderVoceSistema != null) sliderVoceSistema.onValueChanged.RemoveListener(OnSliderVoceSistemaChanged);
    }

    // --- LOGICA DI NAVIGAZIONE INTERNA INTERFACCIA ---

    private void OnVolumeCategoryToggleChanged(bool isOn)
    {
        if (!isOn) return;
        if (volumeCategoryToggle != null) volumeCategoryToggle.SetIsOnWithoutNotify(false);
        
        Debug.Log("[VRVolumeSettingsController Debug] Apertura sotto-pannello dei 3 Slider.");
        SetSubPanelViewState(false, true);
    }

    private void OnBackToSettingsToggleChanged(bool isOn)
    {
        if (!isOn) return;
        if (backToSettingsToggle != null) backToSettingsToggle.SetIsOnWithoutNotify(false);
        
        Debug.Log("[VRVolumeSettingsController Debug] Ritorno alla griglia principale delle impostazioni.");
        SetSubPanelViewState(true, false);
    }

    private void SetSubPanelViewState(bool mainGridActive, bool volumePanelActive)
    {
        if (settingsMainGrid != null) settingsMainGrid.SetActive(mainGridActive);
        if (volumePanelRoot != null) volumePanelRoot.SetActive(volumePanelActive);
    }

    // --- LOGICA DI MODIFICA HARDWARE DEI VOLUMI ---

    private void OnSliderGeneraleChanged(float value)
    {
        // Modifica del master volume globale di Unity
        AudioListener.volume = value;
        Debug.Log($"[VRVolumeSettingsController Audio Master] Modificato volume generale di sistema a: {value * 100:F0}%");
    }

    private void OnSliderNarrazioneChanged(float value)
    {
        if (_videoPanelManager != null && _videoPanelManager.narrationAudioSource != null)
        {
            _videoPanelManager.narrationAudioSource.volume = value;
            Debug.Log($"[VRVolumeSettingsController Audio 3D] Modificato volume della narrazione notizia a: {value * 100:F0}%");
        }
    }

    private void OnSliderVoceSistemaChanged(float value)
    {
        // Aggiornamento simultaneo di entrambe le sorgenti che compongono la VUI/Voce di Sistema
        if (_voicePromptManager != null && _voicePromptManager.promptAudioSource != null)
        {
            _voicePromptManager.promptAudioSource.volume = value;
        }

        if (_vralChatManager != null && _vralChatManager.aiChatAudioSource != null)
        {
            _vralChatManager.aiChatAudioSource.volume = value;
        }

        Debug.Log($"[VRVolumeSettingsController Audio 2D/AI] Modificato volume delle voci guida e risposte LLM a: {value * 100:F0}%");
    }
}