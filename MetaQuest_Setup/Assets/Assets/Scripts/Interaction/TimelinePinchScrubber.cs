using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Gestisce lo scrubbing della timeline VR tramite PINCH FISICO RAVVICINATO.
/// Legge i dati grezzi dei sensori Meta (OVRPlugin) per funzionare con qualsiasi setup
/// dell'Interaction SDK, ignorando le interazioni a distanza.
/// </summary>
public class TimelinePinchScrubber : MonoBehaviour
{
    [Header("Riferimenti Core")]
    public TimelineContentManager timelineManager;
    public Slider slider;
    
    [Tooltip("L'area fisica da toccare. Assegna qui lo Slider o il suo RectTransform.")]
    public RectTransform hitArea;

    [Header("Tolleranze Fisiche (Near Pinch)")]
    [Tooltip("Distanza max dal pannello per poter afferrare lo slider (es. 0.06 = 6 cm)")]
    public float distanzaMassimaAggancio = 0.06f;
    [Tooltip("Distanza di sicurezza prima che la mano perda la presa (es. 0.25 = 25 cm)")]
    public float distanzaMassimaTrascinamento = 0.25f;

    // Variabili di stato interno
    private bool isScrubbing = false;
    private bool usingLeftHand = false;
    private Transform trackingSpace;
    private OVRPlugin.HandState leftHandState = new OVRPlugin.HandState();
    private OVRPlugin.HandState rightHandState = new OVRPlugin.HandState();

    // =========================================================================================
    // VARIABILI OBSOLETE - Mantenute ESCLUSIVAMENTE per evitare errori di serializzazione nel Prefab.
    // =========================================================================================
    [HideInInspector] public Transform leftRayOrigin, rightRayOrigin;
    [HideInInspector] public bool supportaPinchMani, supportaInteractionSdkHands, supportaOVRPluginPinchFallback, supportaTriggerController;
    [HideInInspector] public float sogliaPinch, sogliaTrigger, hitPadding, moltiplicatorePaddingAggancio, moltiplicatorePaddingTrascinamento, distanzaMassimaAggancioDalPiano, distanzaMassimaTrascinamentoDalPiano, sensibilitaTrascinamentoMano, intervalloRicercaMani;

    private void Awake()
    {
        if (slider == null) slider = GetComponent<Slider>();
        if (hitArea == null && slider != null) hitArea = slider.GetComponent<RectTransform>();
        if (timelineManager == null) timelineManager = GetComponentInParent<TimelineContentManager>();

        CacheTrackingSpace();
        Debug.Log("[TimelinePinchScrubber Debug] Awake completato. Riferimenti agganciati.");
    }

    public void Initialize(TimelineContentManager manager, Slider assignedSlider)
    {
        timelineManager = manager;
        slider = assignedSlider;
        if (hitArea == null && slider != null) hitArea = slider.GetComponent<RectTransform>();
        Debug.Log("[TimelinePinchScrubber Debug] Inizializzazione programmatica completata.");
    }

    private void Update()
    {
        if (timelineManager == null || slider == null || hitArea == null || !slider.gameObject.activeInHierarchy)
        {
            if (isScrubbing)
            {
                Debug.Log("[TimelinePinchScrubber Debug] Reset di sicurezza automatico: Componenti disattivati durante lo scrub.");
                TerminaScrubbing();
            }
            return;
        }

        if (trackingSpace == null) CacheTrackingSpace();

        if (!isScrubbing)
        {
            CercaPinchPerAggancio();
        }
        else
        {
            EseguiScrubbing();
        }
    }

    private void CacheTrackingSpace()
    {
        OVRCameraRig cameraRig = FindFirstObjectByType<OVRCameraRig>();
        if (cameraRig != null)
        {
            trackingSpace = cameraRig.trackingSpace;
            Debug.Log($"[TimelinePinchScrubber Debug] Tracking Space intercettato: {trackingSpace.name}");
        }
    }

    private void CercaPinchPerAggancio()
    {
        // Controlla Mano Destra
        if (CheckHandPinch(OVRPlugin.Hand.HandRight, ref rightHandState, out Vector3 rightPos))
        {
            if (IsPuntoDentroAreaAttiva(rightPos, distanzaMassimaAggancio)) 
            { 
                IniziaScrubbing(false); 
                return; 
            }
        }
        
        // Controlla Mano Sinistra
        if (CheckHandPinch(OVRPlugin.Hand.HandLeft, ref leftHandState, out Vector3 leftPos))
        {
            if (IsPuntoDentroAreaAttiva(leftPos, distanzaMassimaAggancio)) 
            { 
                IniziaScrubbing(true); 
                return; 
            }
        }
    }

    private void IniziaScrubbing(bool isLeft)
    {
        isScrubbing = true;
        usingLeftHand = isLeft;
        
        if (timelineManager != null)
        {
            // Il manager della timeline chiama già internamente videoPanelManager.BeginScrub(),
            // che imposta isScrubbing su true e mette in pausa video e traccia audio TTS.
            timelineManager.BeginMediaScrub();
            Debug.Log("[TimelinePinchScrubber Debug] Chiamata protetta BeginMediaScrub eseguita tramite incapsulamento.");
        }
        else
        {
            Debug.LogError("[TimelinePinchScrubber Debug] Impossibile avviare lo scrub: timelineManager è nullo.");
        }
        
        Debug.Log($"[TimelinePinchScrubber Debug] PINCH CORRETTO - Mano: {(isLeft ? "Sinistra" : "Destra")}. Stato scrubbing locale: ATTIVO.");
    }

    private void TerminaScrubbing()
    {
        if (!isScrubbing) return;
        isScrubbing = false;

        Debug.Log("[TimelinePinchScrubber Debug] PINCH RILASCIATO - Fine scrubbing hardware. Invio seek finale di precisione.");

        if (timelineManager != null)
        {
            if (timelineManager.videoPanelManager != null && slider != null)
            {
                // Sblocca il flusso video ed esegue il seek preciso sul frame finale rilasciato dall'utente stile YouTube
                timelineManager.videoPanelManager.SbloccaERilasciaScrubbing(slider.value);
            }
            
            // Chiude la sessione e pulisce gli stati multimediali in sicurezza
            timelineManager.EndMediaScrub();
        }
    }

    private void EseguiScrubbing()
    {
        Vector3 currentPos = Vector3.zero;
        bool isPinching = false;

        if (usingLeftHand)
        {
            isPinching = CheckHandPinch(OVRPlugin.Hand.HandLeft, ref leftHandState, out currentPos);
        }
        else
        {
            isPinching = CheckHandPinch(OVRPlugin.Hand.HandRight, ref rightHandState, out currentPos);
        }

        // Se l'utente rilascia le dita o si allontana troppo, interrompiamo il tracciamento
        if (!isPinching || !IsPuntoDentroAreaAttiva(currentPos, distanzaMassimaTrascinamento))
        {
            Debug.Log($"[TimelinePinchScrubber Debug] Interruzione tracciamento: Pinch perso o mano fuori tolleranza ({distanzaMassimaTrascinamento}m).");
            TerminaScrubbing();
            return;
        }

        AggiornaValoreSlider(currentPos);
    }

    private bool CheckHandPinch(OVRPlugin.Hand handType, ref OVRPlugin.HandState handState, out Vector3 worldPos)
    {
        worldPos = Vector3.zero;
        
        if (OVRPlugin.GetHandState(OVRPlugin.Step.Render, handType, ref handState))
        {
            bool isTracked = (handState.Status & OVRPlugin.HandStatus.HandTracked) != 0;
            bool hasValidInput = (handState.Status & OVRPlugin.HandStatus.InputStateValid) != 0;

            if (isTracked && hasValidInput)
            {
                float pinchStrength = handState.PinchStrength[(int)OVRPlugin.HandFinger.Index];
                bool isPinching = (handState.Pinches & OVRPlugin.HandFingerPinch.Index) != 0 || pinchStrength > 0.5f;

                if (isPinching)
                {
                    Vector3 localPos = handState.PointerPose.Position.FromFlippedZVector3f();
                    worldPos = trackingSpace != null ? trackingSpace.TransformPoint(localPos) : localPos;
                    return true;
                }
            }
        }
        return false;
    }

    private bool IsPuntoDentroAreaAttiva(Vector3 worldPos, float maxDistance)
    {
        Vector3 planeNormal = hitArea.forward;
        float signedDistance = Vector3.Dot(worldPos - hitArea.position, planeNormal);
        
        if (Mathf.Abs(signedDistance) > maxDistance) return false;

        Vector3 projectedPoint = worldPos - planeNormal * signedDistance;
        Vector3 localPoint = hitArea.InverseTransformPoint(projectedPoint);

        Rect rect = hitArea.rect;
        
        float paddingX = 60f; 
        float paddingY = 90f; 

        return localPoint.x >= rect.xMin - paddingX &&
               localPoint.x <= rect.xMax + paddingX &&
               localPoint.y >= rect.yMin - paddingY &&
               localPoint.y <= rect.yMax + paddingY;
    }

    private void AggiornaValoreSlider(Vector3 worldPos)
    {
        Vector3 planeNormal = hitArea.forward;
        float signedDistance = Vector3.Dot(worldPos - hitArea.position, planeNormal);
        Vector3 projectedPoint = worldPos - planeNormal * signedDistance;
        Vector3 localPoint = hitArea.InverseTransformPoint(projectedPoint);

        float normalized = Mathf.InverseLerp(hitArea.rect.xMin, hitArea.rect.xMax, localPoint.x);
        float targetTime = Mathf.Lerp(slider.minValue, slider.maxValue, Mathf.Clamp01(normalized));

        slider.value = targetTime;

        // Invia il tempo logico filtrato dal throttling a 10Hz per non saturare il Quest 3
        if (timelineManager != null && timelineManager.videoPanelManager != null)
        {
            timelineManager.videoPanelManager.CalcolaScrubbingCadenzato(targetTime);
        }
        else if (timelineManager != null)
        {
            timelineManager.UpdateMediaScrub(targetTime);
        }
    }
}