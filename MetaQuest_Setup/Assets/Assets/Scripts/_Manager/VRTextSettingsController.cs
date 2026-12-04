using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class VRTextSettingsController : MonoBehaviour
{
    [Header("Navigazione Sotto-Pannelli UI")]
    [SerializeField] private Toggle textCategoryToggle;
    [SerializeField] private Toggle backToSettingsToggle;
    [SerializeField] private GameObject settingsMainGrid;
    [SerializeField] private GameObject textPanelRoot;

    [Header("Controlli Dimensione Testo")]
    [SerializeField] private Toggle btnDiminuisciTaglia;
    [SerializeField] private Toggle btnAumentaTaglia;
    [SerializeField] private TextMeshProUGUI labelStatoTaglia;

    [Header("Controlli Modalità Dislessia")]
    [SerializeField] private Toggle dyslexiaModeToggle;

    private void Start()
    {
        ValidateReferences();
        SubscribeEvents();
        UpdateLabelStato();

        if (textPanelRoot != null) textPanelRoot.SetActive(false);
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
    }

    private void ValidateReferences()
    {
        if (textCategoryToggle == null) Debug.LogError("[VRTextSettingsController Critical] textCategoryToggle non assegnato!");
        if (backToSettingsToggle == null) Debug.LogError("[VRTextSettingsController Critical] backToSettingsToggle non assegnato!");
        if (settingsMainGrid == null) Debug.LogError("[VRTextSettingsController Critical] settingsMainGrid non assegnato!");
        if (textPanelRoot == null) Debug.LogError("[VRTextSettingsController Critical] textPanelRoot non assegnato!");
        if (btnDiminuisciTaglia == null) Debug.LogError("[VRTextSettingsController Critical] btnDiminuisciTaglia non assegnato!");
        if (btnAumentaTaglia == null) Debug.LogError("[VRTextSettingsController Critical] btnAumentaTaglia non assegnato!");
        if (labelStatoTaglia == null) Debug.LogError("[VRTextSettingsController Critical] labelStatoTaglia non assegnato!");
        if (dyslexiaModeToggle == null) Debug.LogError("[VRTextSettingsController Critical] dyslexiaModeToggle non assegnato!");
    }

    private void SubscribeEvents()
    {
        if (textCategoryToggle != null) textCategoryToggle.onValueChanged.AddListener(OnTextCategoryToggleChanged);
        if (backToSettingsToggle != null) backToSettingsToggle.onValueChanged.AddListener(OnBackToSettingsToggleChanged);
        
        if (btnDiminuisciTaglia != null) btnDiminuisciTaglia.onValueChanged.AddListener(OnBtnDiminuisciClicked);
        if (btnAumentaTaglia != null) btnAumentaTaglia.onValueChanged.AddListener(OnBtnAumentaClicked);
        if (dyslexiaModeToggle != null) dyslexiaModeToggle.onValueChanged.AddListener(OnDyslexiaToggleChanged);
        
        Debug.Log("[VRTextSettingsController] Iscrizione a tutti gli eventi dei Toggle completata.");
    }

    private void UnsubscribeEvents()
    {
        if (textCategoryToggle != null) textCategoryToggle.onValueChanged.RemoveListener(OnTextCategoryToggleChanged);
        if (backToSettingsToggle != null) backToSettingsToggle.onValueChanged.RemoveListener(OnBackToSettingsToggleChanged);
        
        if (btnDiminuisciTaglia != null) btnDiminuisciTaglia.onValueChanged.RemoveListener(OnBtnDiminuisciClicked);
        if (btnAumentaTaglia != null) btnAumentaTaglia.onValueChanged.RemoveListener(OnBtnAumentaClicked);
        if (dyslexiaModeToggle != null) dyslexiaModeToggle.onValueChanged.RemoveListener(OnDyslexiaToggleChanged);
    }

    // --- NAVIGAZIONE INTERFACCIA ---

    private void OnTextCategoryToggleChanged(bool isOn)
    {
        if (!isOn) return;
        if (textCategoryToggle != null) textCategoryToggle.SetIsOnWithoutNotify(false);
        
        SetSubPanelViewState(false, true);
        UpdateLabelStato();
        Debug.Log("[VRTextSettingsController Debug] Sotto-pannello testo aperto.");
    }

    private void OnBackToSettingsToggleChanged(bool isOn)
    {
        if (!isOn) return;
        if (backToSettingsToggle != null) backToSettingsToggle.SetIsOnWithoutNotify(false);
        
        SetSubPanelViewState(true, false);
        Debug.Log("[VRTextSettingsController Debug] Ritorno alla griglia impostazioni.");
    }

    private void SetSubPanelViewState(bool mainGridActive, bool textPanelActive)
    {
        if (settingsMainGrid != null) settingsMainGrid.SetActive(mainGridActive);
        if (textPanelRoot != null) textPanelRoot.SetActive(textPanelActive);
    }

    // --- INTERFACCIA VERSO IL MANAGER GLOBALE ---

    private void OnBtnDiminuisciClicked(bool isOn)
    {
        if (!isOn) return;
        if (btnDiminuisciTaglia != null) btnDiminuisciTaglia.SetIsOnWithoutNotify(false);

        if (GlobalTextAccessibilityManager.Instance != null)
        {
            GlobalTextAccessibilityManager.Instance.TriggerDiminuisciTaglia();
            UpdateLabelStato();
        }
    }

    private void OnBtnAumentaClicked(bool isOn)
    {
        if (!isOn) return;
        if (btnAumentaTaglia != null) btnAumentaTaglia.SetIsOnWithoutNotify(false);

        if (GlobalTextAccessibilityManager.Instance != null)
        {
            GlobalTextAccessibilityManager.Instance.TriggerAumentaTaglia();
            UpdateLabelStato();
        }
    }

    private void OnDyslexiaToggleChanged(bool isActive)
    {
        if (GlobalTextAccessibilityManager.Instance != null)
        {
            GlobalTextAccessibilityManager.Instance.TriggerSwitchDislessia(isActive);
        }
    }

    private void UpdateLabelStato()
    {
        if (labelStatoTaglia != null && GlobalTextAccessibilityManager.Instance != null)
        {
            labelStatoTaglia.text = $"Taglia: {GlobalTextAccessibilityManager.Instance.GetCurrentSizeName()}";
        }
    }
}