using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TimelineContentManager : MonoBehaviour
{
    [Header("Riferimenti UI Timeline")]
    public GameObject timelineRoot;
    public Transform timelineContainer;
    public GameObject timelineSegmentPrefab;
    public Slider timelineSlider;
    public TimelinePinchScrubber timelinePinchScrubber;
    public TextMeshProUGUI sliderTimeLabel;

    [Header("Integrazione Transizioni Visive")]
    public EnvironmentTransitionManager environmentTransitionManager;

    [Header("Integrazione Moduli")]
    public VideoPanelManager videoPanelManager;
    public ModelSpawnManager modelSpawnManager;

    [Header("Colori Timeline")]
    public Color colorNotiziaAttiva = Color.green;
    public Color colorNotiziaDefault = Color.white;
    public Color colorMarcatoreDefault = new Color(0.85f, 0.9f, 0.95f, 0.35f);
    public Color colorMarcatoreAttivo = new Color(0.1f, 0.85f, 1f, 0.9f);

    [Header("Comportamento")]
    public bool usaDurataPerMarcatori = false;
    public float larghezzaMinimaMarcatore = 1f;

    private readonly List<GameObject> instantiatedSegments = new List<GameObject>();
    private readonly List<NotiziaModel> currentNotizie = new List<NotiziaModel>();

    private int currentActiveIndex = -1;
    private bool isMediaScrubbing;

    [HideInInspector] public string currentCategoryName;

    private void Start()
    {
        if (timelineRoot == null) Debug.LogError("[TimelineContentManager] ERRORE CRITICO: timelineRoot non assegnato!");
        if (timelineContainer == null) Debug.LogError("[TimelineContentManager] ERRORE CRITICO: timelineContainer non assegnato!");
        if (timelineSegmentPrefab == null) Debug.LogError("[TimelineContentManager] ERRORE CRITICO: timelineSegmentPrefab non assegnato!");
        if (timelineSlider == null) Debug.LogError("[TimelineContentManager] ERRORE CRITICO: timelineSlider non assegnato.");
        if (environmentTransitionManager == null) Debug.LogError("[TimelineContentManager] ERRORE CRITICO: environmentTransitionManager non assegnato!");

        ConfigureSceneSlider();
        SetSliderVisible(false);

        if (videoPanelManager != null)
        {
            videoPanelManager.OnAudioDurationLoaded += HandleDynamicAudioDuration;
        }
    }

    private void OnDestroy()
    {
        if (videoPanelManager != null)
        {
            videoPanelManager.OnAudioDurationLoaded -= HandleDynamicAudioDuration;
        }
    }

    private void HandleDynamicAudioDuration(float actualDuration)
    {
        if (currentActiveIndex >= 0 && currentActiveIndex < currentNotizie.Count)
        {
            NotiziaModel activeNotizia = currentNotizie[currentActiveIndex];
            if (activeNotizia.Timeline == null) activeNotizia.Timeline = new TimelineModel();

            activeNotizia.Timeline.Durata = actualDuration;

            if (usaDurataPerMarcatori && currentActiveIndex < instantiatedSegments.Count)
            {
                GameObject segment = instantiatedSegments[currentActiveIndex];
                if (segment != null)
                {
                    ConfigureMarkerLayout(segment, activeNotizia);
                    if (timelineContainer != null)
                    {
                        LayoutRebuilder.ForceRebuildLayoutImmediate(timelineContainer.GetComponent<RectTransform>());
                    }
                }
            }
        }
    }

    private void Update()
    {
        if (isMediaScrubbing || videoPanelManager == null || timelineSlider == null) return;

        bool hasScrubbableContent = currentActiveIndex >= 0 && videoPanelManager.HasScrubbableContent;
        SetSliderVisible(hasScrubbableContent);

        if (!hasScrubbableContent) return;

        float duration = Mathf.Max(1f, videoPanelManager.CurrentTimelineDuration);
        float time = Mathf.Clamp(videoPanelManager.CurrentTimelineTime, 0f, duration);

        timelineSlider.minValue = 0f;
        timelineSlider.maxValue = duration;
        timelineSlider.SetValueWithoutNotify(time);

        UpdateSliderLabel(time, duration);
    }

    public void SetupCategoryContents(string categoryName, List<NotiziaModel> notizie)
    {
        currentCategoryName = categoryName;

        if (notizie == null || notizie.Count == 0)
        {
            ResetContent();
            return;
        }

        currentNotizie.Clear();
        currentNotizie.AddRange(notizie);

        // Generiamo i bottoni grafici immediatamente per dare feedback visivo tattile all'utente
        ClearTimelineButtons();
        if (timelineRoot != null) timelineRoot.SetActive(true);
        GenerateNewsButtons(currentNotizie);

        // Avviamo la transizione protetta al buio per la prima notizia del pacchetto
        RiproduciNotizia(0);
    }

    public string GetActiveNewsId()
    {
        if (currentActiveIndex >= 0 && currentActiveIndex < currentNotizie.Count)
        {
            return currentNotizie[currentActiveIndex].Testuali?.Id;
        }
        return null;
    }

    /// <summary>
    /// Restituisce il modello dati completo della notizia correntemente attiva sulla timeline.
    /// Consente al modulo di navigazione dei media di leggere il pool dei contenuti multimediali.
    /// </summary>
    public NotiziaModel ActiveNews
    {
        get
        {
            if (currentActiveIndex >= 0 && currentActiveIndex < currentNotizie.Count)
            {
                Debug.Log($"[TimelineContentManager Debug] Accesso hardware ActiveNews: restituito modello dati per index #{currentActiveIndex} (ID: {currentNotizie[currentActiveIndex].Testuali?.Id ?? "Nullo"}).");
                return currentNotizie[currentActiveIndex];
            }
            Debug.LogWarning("[TimelineContentManager Debug] Accesso ActiveNews fallito: non vi sono notizie attive sulla timeline corrente.");
            return null;
        }
    }

    public void ResetContent()
    {
        ClearTimelineButtons();
        currentNotizie.Clear();
        currentActiveIndex = -1;
        isMediaScrubbing = false;
        currentCategoryName = null;

        if (timelineRoot != null) timelineRoot.SetActive(false);
        if (videoPanelManager != null) videoPanelManager.ResetPanel();
        if (modelSpawnManager != null) modelSpawnManager.PulisciTavolino();
        if (environmentTransitionManager != null) environmentTransitionManager.ResetToDefaultEnvironment();
        SetSliderVisible(false);
    }

    public void RiproduciNotizia(int index)
    {
        RiproduciNotizia(currentNotizie, index);
    }

    public void RiproduciNotizia(List<NotiziaModel> notizie, int index)
    {
        if (notizie == null || index < 0 || index >= notizie.Count) return;
        
        // Evitiamo doppi inserimenti o ricaricamenti se la notizia è già quella attiva
        if (index == currentActiveIndex && videoPanelManager != null && videoPanelManager.HasActivePlayback)
        {
            UpdateNewsButtonVisualState(index);
            return;
        }

        NotiziaModel notiziaSelezionata = notizie[index];
        if (notiziaSelezionata == null) return;

        // Eseguiamo il caricamento e il cambio di panorama SOLO nel buio profondo della dissolvenza Meta
        RunAfterEnvironmentTransition(notiziaSelezionata, () =>
        {
            ApplyActiveNewsLogic(notizie, index);
        });
    }

    public void PlayNextNews()
    {
        if (currentNotizie.Count == 0) return;
        int nextIndex = Mathf.Clamp(currentActiveIndex + 1, 0, currentNotizie.Count - 1);
        RiproduciNotizia(nextIndex);
    }

    public void PlayPreviousNews()
    {
        if (currentNotizie.Count == 0) return;
        int previousIndex = Mathf.Clamp(currentActiveIndex - 1, 0, currentNotizie.Count - 1);
        RiproduciNotizia(previousIndex);
    }

    public void BeginMediaScrub()
    {
        if (videoPanelManager == null || timelineSlider == null || !videoPanelManager.HasScrubbableContent) return;
        isMediaScrubbing = true;
        videoPanelManager.BeginScrub();
    }

    public void UpdateMediaScrub(float time)
    {
        if (videoPanelManager == null || timelineSlider == null || !videoPanelManager.HasScrubbableContent) return;

        float duration = Mathf.Max(1f, videoPanelManager.CurrentTimelineDuration);
        float clampedTime = Mathf.Clamp(time, 0f, duration);

        timelineSlider.minValue = 0f;
        timelineSlider.maxValue = duration;
        timelineSlider.SetValueWithoutNotify(clampedTime);

        videoPanelManager.CalcolaScrubbingCadenzato(clampedTime);
        UpdateSliderLabel(clampedTime, duration);
    }

    public void EndMediaScrub()
    {
        if (videoPanelManager != null) videoPanelManager.SbloccaERilasciaScrubbing(timelineSlider.value);
        isMediaScrubbing = false;
    }

    /// <summary>
    /// Esegue l'attivazione dei contenuti multimediali della notizia corrente.
    /// PASSO 2: Sgancia l'automatismo sferico forzando l'ambiente neutro in avvio,
    /// lasciando l'attivazione dei media immersivi alla selezione manuale dell'utente.
    /// </summary>
    /// <summary>
    /// Gestisce la transizione ambientale protetta.
    /// PASSO 2 CORRETTO: Mantiene la firma originaria con la callback onReady per evitare errori di compilazione,
    /// ma forza la sfera a caricare l'ambiente neutro di fallback (targetUrl = null).
    /// </summary>
    private void RunAfterEnvironmentTransition(NotiziaModel notizia, System.Action onReady)
    {
        Debug.Log("[TimelineContentManager Debug] Esecuzione Passo 2: Sgancio automatismi sferici. Forzatura ambiente neutro globale.");
        
        // Impostando i parametri a null/false, costringiamo l'EnvironmentTransitionManager 
        // a caricare la default360Texture pulendo lo stato precedente.
        string targetUrl = null;
        bool is180 = false;
        bool isVideo360 = false;

        if (environmentTransitionManager != null)
        {
            environmentTransitionManager.TransitionToEnvironment(targetUrl, is180, isVideo360, onReady);
        }
        else
        {
            onReady?.Invoke();
        }
    }

    private void GenerateNewsButtons(List<NotiziaModel> notizie)
    {
        ConfigureSceneSlider();
        if (timelineContainer == null || timelineSegmentPrefab == null) return;

        for (int i = 0; i < notizie.Count; i++)
        {
            GameObject segment = Instantiate(timelineSegmentPrefab, timelineContainer);
            string title = GetNewsTimelineLabel(notizie[i], i);
            segment.name = $"Btn_Notizia_{i}_{title}";
            instantiatedSegments.Add(segment);

            ConfigureMarkerLayout(segment, notizie[i]);
            ConfigureMarkerVisual(segment, title, i);
        }
    }

    private void ConfigureSceneSlider()
    {
        if (timelineSlider == null) return;

        timelineSlider.minValue = 0f;
        timelineSlider.maxValue = 1f;
        timelineSlider.wholeNumbers = false;
        timelineSlider.direction = Slider.Direction.LeftToRight;
        timelineSlider.interactable = false;

        ColorBlock colors = timelineSlider.colors;
        colors.disabledColor = colors.normalColor;
        timelineSlider.colors = colors;

        if (timelinePinchScrubber == null) timelinePinchScrubber = timelineSlider.GetComponent<TimelinePinchScrubber>();
        if (timelinePinchScrubber != null) timelinePinchScrubber.Initialize(this, timelineSlider);
    }

    private void ConfigureMarkerLayout(GameObject segment, NotiziaModel notizia)
    {
        if (!usaDurataPerMarcatori || segment == null) return;

        LayoutElement layoutElement = segment.GetComponent<LayoutElement>();
        if (layoutElement == null) layoutElement = segment.AddComponent<LayoutElement>();

        float duration = 1f;
        if (notizia != null && notizia.Timeline != null && notizia.Timeline.Durata > 0) duration = notizia.Timeline.Durata;

        layoutElement.flexibleWidth = Mathf.Max(larghezzaMinimaMarcatore, duration);
    }

    private void ConfigureMarkerVisual(GameObject segment, string title, int index)
    {
        Image segmentImage = segment.GetComponent<Image>();
        if (segmentImage != null) segmentImage.color = colorMarcatoreDefault;

        TextMeshProUGUI label = segment.GetComponentInChildren<TextMeshProUGUI>();
        if (label != null)
        {
            label.text = title;
            label.enableAutoSizing = true;
            label.fontSizeMin = 10f;
            label.fontSizeMax = 18f;
            label.color = Color.white;
        }

        Button btn = segment.GetComponent<Button>();
        if (btn != null)
        {
            int capturedIndex = index;
            btn.onClick.AddListener(() => RiproduciNotizia(capturedIndex));
        }
    }

    /// <summary>
    /// Applica la logica dei contenuti multimediali nel cockpit 2D dopo che la transizione è completata.
    /// PASSO 2 CORRETTO: Inibisce l'auto-iniezione della RenderTexture sulla sfera e blocca
    /// l'avvio automatico di video360 o panorami, passandoli come null al VideoPanelManager.
    /// </summary>
    private void ApplyActiveNewsLogic(List<NotiziaModel> notizie, int index)
    {
        currentActiveIndex = index;
        isMediaScrubbing = false;
        UpdateNewsButtonVisualState(index);
        ResetSliderValue();

        NotiziaModel notiziaCorrente = notizie[index];
        if (videoPanelManager != null && notiziaCorrente != null)
        {
            Debug.Log($"[TimelineContentManager Debug] Configurazione cockpit notizia: {notiziaCorrente.Testuali?.Titolo}");
            videoPanelManager.UpdateTextData(notiziaCorrente.Testuali);

            List<string> video2D = notiziaCorrente.Contenuti?.Video2D;
            List<string> immagini2D = notiziaCorrente.Contenuti?.Immagini2D;
            string audioNarrazione = notiziaCorrente.Contenuti?.AudioNarrazione;
            float durataNotizia = notiziaCorrente.Timeline != null ? notiziaCorrente.Timeline.Durata : 0f;

            // Sganciamo l'avvio sferico automatico: passiamo null per video360Url e panorama180Url.
            // La sfera rimarrà neutra e la playlist gestirà unicamente i media 2D sullo schermo centrale.
            Debug.Log("[TimelineContentManager Debug] Disattivazione iniezione automatica VRAM immersiva. Sfera preservata in stato neutro.");
            videoPanelManager.StartMediaPlaylist(video2D, immagini2D, audioNarrazione, durataNotizia, null, null);
        }

        if (modelSpawnManager != null && notiziaCorrente?.Contenuti?.Modelli3D != null && notiziaCorrente.Contenuti.Modelli3D.Count > 0)
        {
            Debug.Log($"[TimelineContentManager Debug] Rilevati modelli 3D per la notizia. Avvio generazione asincrona.");
            modelSpawnManager.GeneraLayoutModelli(notiziaCorrente.Contenuti.Modelli3D);
        }
        else if (modelSpawnManager != null)
        {
            modelSpawnManager.PulisciTavolino();
        }
    }

    private void SetSliderVisible(bool visible)
    {
        if (timelineSlider != null) timelineSlider.gameObject.SetActive(visible);
        if (sliderTimeLabel != null) sliderTimeLabel.gameObject.SetActive(visible);
    }

    private void ResetSliderValue()
    {
        if (timelineSlider == null) return;
        timelineSlider.minValue = 0f;
        timelineSlider.maxValue = 1f;
        timelineSlider.SetValueWithoutNotify(0f);
        UpdateSliderLabel(0f, 0f);
    }

    private void UpdateNewsButtonVisualState(int activeIndex)
    {
        for (int i = 0; i < instantiatedSegments.Count; i++)
        {
            Image img = instantiatedSegments[i] != null ? instantiatedSegments[i].GetComponent<Image>() : null;
            if (img != null) img.color = (i == activeIndex) ? colorMarcatoreAttivo : colorMarcatoreDefault;
        }
    }

    private void UpdateSliderLabel(float timeValue, float duration)
    {
        if (sliderTimeLabel == null) return;
        if (duration <= 0f)
        {
            sliderTimeLabel.text = "00:00 / 00:00";
            return;
        }
        sliderTimeLabel.text = $"{FormatTime(timeValue)} / {FormatTime(duration)}";
    }

    private string FormatTime(float seconds)
    {
        int totalSeconds = Mathf.Max(0, Mathf.RoundToInt(seconds));
        return $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }

    private string GetNewsTimelineLabel(NotiziaModel notizia, int index)
    {
        if (!string.IsNullOrWhiteSpace(notizia?.Testuali?.Titolo)) return notizia.Testuali.Titolo;
        if (!string.IsNullOrWhiteSpace(notizia?.Timeline?.TitoloSezione)) return notizia.Timeline.TitoloSezione;
        return $"Notizia {index + 1}";
    }

    private void ClearTimelineButtons()
    {
        foreach (GameObject segment in instantiatedSegments) if (segment != null) Destroy(segment);
        instantiatedSegments.Clear();
        ResetSliderValue();
    }
}