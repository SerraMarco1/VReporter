using System;
using UnityEngine;
using UnityEngine.UI;

public class FloatingPanelTabManager : MonoBehaviour
{
    [Header("Tab Selettori Principali (Panel Iniziale)")]
    [SerializeField] private Toggle tabAiutoToggle;
    [SerializeField] private Toggle tabImpostazioniToggle;
    [SerializeField] private Toggle tabMediaToggle; // NUOVO: Bottone ingresso Browser Media

    [Header("Pulsanti Indietro (Ritorno a Menu Iniziale)")]
    [SerializeField] private Toggle backFromAiutoToggle;
    [SerializeField] private Toggle backFromImpostazioniToggle;
    [SerializeField] private Toggle backFromMediaToggle; // NUOVO: Bottone uscita Browser Media

    [Header("Radici delle Viste UI GameObject")]
    [SerializeField] private GameObject inizialePanelRoot;
    [SerializeField] private GameObject aiutoPanelRoot;
    [SerializeField] private GameObject impostazioniPanelRoot;
    [SerializeField] private GameObject mediaPanelRoot; // NUOVO: Pannello Scorrimento Media Notizia

    [Header("Ottimizzazione Debounce")]
    [SerializeField] private float debounceSeconds = 0.25f;

    private float _lastTabSwitchTime = -999f;

    private void Start()
    {
        ValidateReferences();
        SubscribeEvents();
        
        // Stato Iniziale di Default all'avvio dell'Hub (Menu iniziale attivo, tutto il resto spento)
        SetViewStates(true, false, false, false);
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
    }

    private void ValidateReferences()
    {
        if (tabAiutoToggle == null) Debug.LogError("[FloatingPanelTabManager Critical] Riferimento tabAiutoToggle mancante!");
        if (tabImpostazioniToggle == null) Debug.LogError("[FloatingPanelTabManager Critical] Riferimento tabImpostazioniToggle mancante!");
        if (tabMediaToggle == null) Debug.LogError("[FloatingPanelTabManager Critical] Riferimento tabMediaToggle mancante!");
        if (backFromAiutoToggle == null) Debug.LogError("[FloatingPanelTabManager Critical] Riferimento backFromAiutoToggle mancante!");
        if (backFromImpostazioniToggle == null) Debug.LogError("[FloatingPanelTabManager Critical] Riferimento backFromImpostazioniToggle mancante!");
        if (backFromMediaToggle == null) Debug.LogError("[FloatingPanelTabManager Critical] Riferimento backFromMediaToggle mancante!");
        if (inizialePanelRoot == null) Debug.LogError("[FloatingPanelTabManager Critical] Riferimento inizialePanelRoot mancante!");
        if (aiutoPanelRoot == null) Debug.LogError("[FloatingPanelTabManager Critical] Riferimento aiutoPanelRoot mancante!");
        if (impostazioniPanelRoot == null) Debug.LogError("[FloatingPanelTabManager Critical] Riferimento impostazioniPanelRoot mancante!");
        if (mediaPanelRoot == null) Debug.LogError("[FloatingPanelTabManager Critical] Riferimento mediaPanelRoot mancante!");
    }

    private void SubscribeEvents()
    {
        if (tabAiutoToggle != null) tabAiutoToggle.onValueChanged.AddListener(OnTabAiutoToggleChanged);
        if (tabImpostazioniToggle != null) tabImpostazioniToggle.onValueChanged.AddListener(OnTabImpostazioniToggleChanged);
        if (tabMediaToggle != null) tabMediaToggle.onValueChanged.AddListener(OnTabMediaToggleChanged);
        if (backFromAiutoToggle != null) backFromAiutoToggle.onValueChanged.AddListener(OnBackFromAiutoToggleChanged);
        if (backFromImpostazioniToggle != null) backFromImpostazioniToggle.onValueChanged.AddListener(OnBackFromImpostazioniToggleChanged);
        if (backFromMediaToggle != null) backFromMediaToggle.onValueChanged.AddListener(OnBackFromMediaToggleChanged);
        Debug.Log("[FloatingPanelTabManager] Iscrizione a tutti gli eventi UI Toggle di navigazione (incluso Tab Media) completata.");
    }

    private void UnsubscribeEvents()
    {
        if (tabAiutoToggle != null) tabAiutoToggle.onValueChanged.RemoveListener(OnTabAiutoToggleChanged);
        if (tabImpostazioniToggle != null) tabImpostazioniToggle.onValueChanged.RemoveListener(OnTabImpostazioniToggleChanged);
        if (tabMediaToggle != null) tabMediaToggle.onValueChanged.RemoveListener(OnTabMediaToggleChanged);
        if (backFromAiutoToggle != null) backFromAiutoToggle.onValueChanged.RemoveListener(OnBackFromAiutoToggleChanged);
        if (backFromImpostazioniToggle != null) backFromImpostazioniToggle.onValueChanged.RemoveListener(OnBackFromImpostazioniToggleChanged);
        if (backFromMediaToggle != null) backFromMediaToggle.onValueChanged.RemoveListener(OnBackFromMediaToggleChanged);
    }

    private void OnTabAiutoToggleChanged(bool isOn)
    {
        if (!isOn) return;
        Debug.Log("[FloatingPanelTabManager Debug] Toggle ON: Ingresso in Menu Aiuto.");
        if (tabAiutoToggle != null) tabAiutoToggle.SetIsOnWithoutNotify(false);
        TentativoDebouncedSwitch(() => SetViewStates(false, true, false, false), "Aiuto Subpanel");
    }

    private void OnTabImpostazioniToggleChanged(bool isOn)
    {
        if (!isOn) return;
        Debug.Log("[FloatingPanelTabManager Debug] Toggle ON: Ingresso in Menu Impostazioni.");
        if (tabImpostazioniToggle != null) tabImpostazioniToggle.SetIsOnWithoutNotify(false);
        TentativoDebouncedSwitch(() => SetViewStates(false, false, true, false), "Impostazioni Subpanel");
    }

    private void OnTabMediaToggleChanged(bool isOn)
    {
        if (!isOn) return;
        Debug.Log("[FloatingPanelTabManager Debug] Toggle ON: Ingresso in Browser Media Disponibili.");
        if (tabMediaToggle != null) tabMediaToggle.SetIsOnWithoutNotify(false);
        TentativoDebouncedSwitch(() => SetViewStates(false, false, false, true), "Media Browser Subpanel");
    }

    private void OnBackFromAiutoToggleChanged(bool isOn)
    {
        if (!isOn) return;
        Debug.Log("[FloatingPanelTabManager Debug] Toggle ON: Click di Ritorno da Aiuto.");
        if (backFromAiutoToggle != null) backFromAiutoToggle.SetIsOnWithoutNotify(false);
        TentativoDebouncedSwitch(() => SetViewStates(true, false, false, false), "Ritorno a Menu Iniziale");
    }

    private void OnBackFromImpostazioniToggleChanged(bool isOn)
    {
        if (!isOn) return;
        Debug.Log("[FloatingPanelTabManager Debug] Toggle ON: Click di Ritorno da Impostazioni.");
        if (backFromImpostazioniToggle != null) backFromImpostazioniToggle.SetIsOnWithoutNotify(false);
        TentativoDebouncedSwitch(() => SetViewStates(true, false, false, false), "Ritorno a Menu Iniziale");
    }

    private void OnBackFromMediaToggleChanged(bool isOn)
    {
        if (!isOn) return;
        Debug.Log("[FloatingPanelTabManager Debug] Toggle ON: Click di Ritorno da Browser Media.");
        if (backFromMediaToggle != null) backFromMediaToggle.SetIsOnWithoutNotify(false);
        TentativoDebouncedSwitch(() => SetViewStates(true, false, false, false), "Ritorno a Menu Iniziale");
    }

    private void TentativoDebouncedSwitch(Action switchAction, string destinationName)
    {
        if (Time.unscaledTime - _lastTabSwitchTime < debounceSeconds)
        {
            Debug.Log($"[FloatingPanelTabManager] Input filtrato da hardware debounce per: {destinationName}");
            return;
        }

        _lastTabSwitchTime = Time.unscaledTime;
        switchAction.Invoke();
        Debug.Log($"[FloatingPanelTabManager] Switch completato con successo verso: {destinationName} a {Time.unscaledTime}s");
    }

    private void SetViewStates(bool inizialeActive, bool aiutoActive, bool impostazioniActive, bool mediaActive)
    {
        if (inizialePanelRoot != null && inizialePanelRoot.activeSelf != inizialeActive)
            inizialePanelRoot.SetActive(inizialeActive);

        if (aiutoPanelRoot != null && aiutoPanelRoot.activeSelf != aiutoActive)
            aiutoPanelRoot.SetActive(aiutoActive);

        if (impostazioniPanelRoot != null && impostazioniPanelRoot.activeSelf != impostazioniActive)
            impostazioniPanelRoot.SetActive(impostazioniActive);

        if (mediaPanelRoot != null && mediaPanelRoot.activeSelf != mediaActive)
            mediaPanelRoot.SetActive(mediaActive);
            
        Debug.Log($"[FloatingPanelTabManager Matrix] Refresh Viste UI -> Iniziale: {inizialeActive} | Aiuto: {aiutoActive} | Impostazioni: {impostazioniActive} | MediaDisponibili: {mediaActive}");
    }
}