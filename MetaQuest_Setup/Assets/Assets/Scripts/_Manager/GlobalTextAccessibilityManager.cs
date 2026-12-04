using System;
using UnityEngine;
using TMPro;

public class GlobalTextAccessibilityManager : MonoBehaviour
{
    public static GlobalTextAccessibilityManager Instance { get; private set; }
    public static event Action<TMP_FontAsset, float> OnAccessibilitySettingsChanged;

    [Header("Configurazione Font Asset (SDF per VR)")]
    [SerializeField] private TMP_FontAsset fontStandard;
    [SerializeField] private TMP_FontAsset fontDislessia;

    [Header("Configurazione Moltiplicatori di Scala")]
    [SerializeField] private float[] moltiplicatoriScala = { 0.75f, 0.90f, 1.0f, 1.25f, 1.55f };
    [SerializeField] private string[] nomiTaglie = { "Molto Piccolo", "Piccolo", "Normale", "Grande", "Molto Grande" };
    [SerializeField] private int indiceTagliaDefault = 2;

    private int _currentScaleIndex;
    private bool _isDyslexiaModeActive;

    public TMP_FontAsset CurrentFont => _isDyslexiaModeActive ? fontDislessia : fontStandard;
    public float CurrentScaleMultiplier => moltiplicatoriScala[_currentScaleIndex];

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            _currentScaleIndex = indiceTagliaDefault;
            
            // INTERCETTORE PROATTIVO: Monitora globalmente la creazione o modifica di QUALSIASI testo nel gioco
            TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnAnyTextChangedGlobally);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnAnyTextChangedGlobally);
        }
    }

    /// <summary>
    /// Cattura all'istante ogni componente di testo (Canvas 2D o Spaziale 3D) non appena viene istanziato 
    /// o configurato con un testo dai manager di gioco.
    /// </summary>
    private void OnAnyTextChangedGlobally(UnityEngine.Object obj)
    {
        if (obj is TMP_Text textComponent)
        {
            if (textComponent.gameObject.name == "Label_Stato_Taglia") return;

            // Se il testo (anche se appena istanziato sotto la timeline) non ha il listener, lo iniettiamo a runtime
            if (!textComponent.TryGetComponent<VRTextAccessibilityListener>(out var listener))
            {
                textComponent.gameObject.AddComponent<VRTextAccessibilityListener>();
            }
        }
    }

    public string GetCurrentSizeName()
    {
        return nomiTaglie[_currentScaleIndex];
    }

    public void TriggerAumentaTaglia()
    {
        if (_currentScaleIndex < moltiplicatoriScala.Length - 1)
        {
            _currentScaleIndex++;
            NotificaModificaAccessibilita();
        }
    }

    public void TriggerDiminuisciTaglia()
    {
        if (_currentScaleIndex > 0)
        {
            _currentScaleIndex--;
            NotificaModificaAccessibilita();
        }
    }

    public void TriggerSwitchDislessia(bool attiva)
    {
        _isDyslexiaModeActive = attiva;
        NotificaModificaAccessibilita();
    }

    public void NotificaModificaAccessibilita()
    {
        OnAccessibilitySettingsChanged?.Invoke(CurrentFont, CurrentScaleMultiplier);
    }
}