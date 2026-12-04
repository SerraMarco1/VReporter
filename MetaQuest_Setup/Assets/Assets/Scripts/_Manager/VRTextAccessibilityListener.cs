using UnityEngine;
using TMPro;
using UnityEngine.UI;

[RequireComponent(typeof(TMP_Text))]
public class VRTextAccessibilityListener : MonoBehaviour
{
    private TMP_Text _textComponent;
    private float _originalFontSize;
    private bool _isInitialized;

    private TMP_FontAsset _targetFont;
    private float _targetSize;
    private bool _isApplyingProperties;

    private void Awake()
    {
        _textComponent = GetComponent<TMP_Text>();
        _originalFontSize = _textComponent.fontSize;
        
        _targetSize = _originalFontSize;
        _targetFont = _textComponent.font;
        
        _isInitialized = true;
    }

    private void OnEnable()
    {
        GlobalTextAccessibilityManager.OnAccessibilitySettingsChanged += OnGlobalAccessibilityChanged;
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTMProComponentChanged);

        // Allineamento immediato con i parametri globali correnti al momento della nascita/attivazione
        if (GlobalTextAccessibilityManager.Instance != null)
        {
            UpdateTargetValues(GlobalTextAccessibilityManager.Instance.CurrentFont, GlobalTextAccessibilityManager.Instance.CurrentScaleMultiplier);
        }
    }

    private void OnDisable()
    {
        GlobalTextAccessibilityManager.OnAccessibilitySettingsChanged -= OnGlobalAccessibilityChanged;
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTMProComponentChanged);
    }

    private void OnGlobalAccessibilityChanged(TMP_FontAsset newFont, float scaleMultiplier)
    {
        UpdateTargetValues(newFont, scaleMultiplier);
    }

    private void OnTMProComponentChanged(Object obj)
    {
        // Se un fattore esterno o uno script di setup sovrascrive questo testo, ri-applichiamo le regole di accessibilità
        if (obj == _textComponent)
        {
            EnforceAccessibility();
        }
    }

    private void UpdateTargetValues(TMP_FontAsset newFont, float scaleMultiplier)
    {
        if (!_isInitialized || _textComponent == null) return;

        _targetSize = _originalFontSize * scaleMultiplier;
        if (newFont != null)
        {
            _targetFont = newFont;
        }

        EnforceAccessibility();
    }

    private void EnforceAccessibility()
    {
        if (!_isInitialized || _textComponent == null || _isApplyingProperties) return;

        // Previene loop infiniti di auto-rilevamento durante la scrittura delle proprietà
        _isApplyingProperties = true;

        bool propertyHasChanged = false;

        if (_textComponent.enableAutoSizing)
        {
            _textComponent.enableAutoSizing = false;
            propertyHasChanged = true;
        }

        if (Mathf.Abs(_textComponent.fontSize - _targetSize) > 0.01f)
        {
            _textComponent.fontSize = _targetSize;
            _textComponent.fontSizeMin = _targetSize;
            _textComponent.fontSizeMax = _targetSize;
            propertyHasChanged = true;
        }

        if (_targetFont != null && _textComponent.font != _targetFont)
        {
            _textComponent.font = _targetFont;
            propertyHasChanged = true;
        }

        if (propertyHasChanged)
        {
            _textComponent.ForceMeshUpdate();

            // FIX CANVAS COMPLETO: Costringe i pulsanti categoria (Canvas 2D) a ridisegnarsi adattandosi alla nuova taglia
            if (_textComponent.rectTransform != null)
            {
                _textComponent.SetAllDirty();
                LayoutRebuilder.MarkLayoutForRebuild(_textComponent.rectTransform);
            }
        }

        _isApplyingProperties = false;
    }
}