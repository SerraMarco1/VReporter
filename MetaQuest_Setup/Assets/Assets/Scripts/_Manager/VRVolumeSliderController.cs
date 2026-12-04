using UnityEngine;
using UnityEngine.UI;

public class VRVolumeSliderController : MonoBehaviour
{
    [Header("Componenti UI")]
    [SerializeField] private Slider volumeSlider;

    private VideoPanelManager _videoPanelManager;

    private void Start()
    {
        _videoPanelManager = FindFirstObjectByType<VideoPanelManager>();

        if (volumeSlider == null)
        {
            Debug.LogError("[VRVolumeSliderController Critical] Slider del volume non assegnato nell'Inspector!");
            return;
        }

        if (_videoPanelManager == null || _videoPanelManager.narrationAudioSource == null)
        {
            Debug.LogError("[VRVolumeSliderController Critical] Impossibile trovare VideoPanelManager o la sorgente audio di narrazione nella scena!");
            return;
        }

        // Configurazione hardware dello Slider (Range standard 0.0f - 1.0f)
        volumeSlider.minValue = 0f;
        volumeSlider.maxValue = 1f;
        volumeSlider.wholeNumbers = false;
        
        // Allineiamo lo slider al volume corrente impostato nel sistema
        volumeSlider.value = _videoPanelManager.narrationAudioSource.volume;

        // Iscrizione all'evento nativo di trascinamento UI
        volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        Debug.Log($"[VRVolumeSliderController] Inizializzato. Volume iniziale della narrazione sincronizzato a: {volumeSlider.value * 100}%");
    }

    private void OnDestroy()
    {
        if (volumeSlider != null)
        {
            volumeSlider.onValueChanged.RemoveListener(OnVolumeChanged);
        }
    }

    private void OnVolumeChanged(float value)
    {
        if (_videoPanelManager != null && _videoPanelManager.narrationAudioSource != null)
        {
            // Modifica diretta e in tempo reale del guadagno della sorgente spazializzata
            _videoPanelManager.narrationAudioSource.volume = value;
            Debug.Log($"[VRVolumeSliderController Debug] Interazione Slider -> Volume modificato hardware: {value * 100:F0}%");
        }
    }
}