using UnityEngine;
using Oculus.Interaction;
using System.Collections;

public class CassetteIdentity : MonoBehaviour
{
    [Header("Dati Cassetta")]
    public string cassetteID = "comune_test";

    [HideInInspector] public Vector3 librarySlotPosition;
    [HideInInspector] public Quaternion librarySlotRotation;

    private SnapInteractor snapInteractor;
    private Grabbable grabbable;
    private Rigidbody rb;
    private IInteractable[] handInteractables;

    private void Awake()
    {
        librarySlotPosition = transform.position;
        librarySlotRotation = transform.rotation;
    }

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        grabbable = GetComponent<Grabbable>();
        snapInteractor = GetComponentInChildren<SnapInteractor>(true);

        // API NATIVA META: Recupera tutti i componenti di interazione (HandGrabInteractable / GrabInteractable)
        handInteractables = GetComponentsInChildren<IInteractable>(true);

        if (rb != null) rb.isKinematic = true;

        if (snapInteractor != null) snapInteractor.WhenStateChanged += HandleSnapStateChanged;
        if (grabbable != null) grabbable.WhenPointerEventRaised += HandleGrabEvent;
        
        Debug.Log($"[CassetteIdentity] Inizializzata cassetta: {cassetteID}. Registrati {handInteractables.Length} interactable di presa.");
    }

    private void OnDestroy()
    {
        if (snapInteractor != null) snapInteractor.WhenStateChanged -= HandleSnapStateChanged;
        if (grabbable != null) grabbable.WhenPointerEventRaised -= HandleGrabEvent;
    }

    /// <summary>
    /// Restituisce in tempo reale se la cassetta è tenuta in mano dall'utente tramite controllo di stato nativo di Meta SDK.
    /// </summary>
    public bool IsCurrentlyHeld()
    {
        if (handInteractables == null) return false;
        for (int i = 0; i < handInteractables.Length; i++)
        {
            if (handInteractables[i] != null && handInteractables[i].State == InteractableState.Select)
            {
                return true;
            }
        }
        return false;
    }

    private void HandleGrabEvent(PointerEvent evt)
    {
        if (evt.Type == PointerEventType.Select)
        {
            bool isInVCR = false;
            if (snapInteractor != null && snapInteractor.State == InteractorState.Select)
            {
                SnapInteractable zonaAgganciata = snapInteractor.Interactable;
                if (zonaAgganciata != null && zonaAgganciata.gameObject.GetComponentInParent<SnapZone>() != null)
                {
                    isInVCR = true;
                }
            }

            Debug.Log($"[CassetteIdentity] Grab Rilevato su {cassetteID}. IsInVCR: {isInVCR}");

            if (!isInVCR && rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
            }

            if (!isInVCR && snapInteractor != null && snapInteractor.State == InteractorState.Select)
            {
                StartCoroutine(SgancioMorbidoRoutine());
            }
        }
        else if (evt.Type == PointerEventType.Unselect || evt.Type == PointerEventType.Cancel)
        {
            Debug.Log($"[CassetteIdentity] Rilascio/Cancel Rilevato su {cassetteID}. Controllo punti rimasti: {grabbable.SelectingPointsCount}");
            if (grabbable != null && grabbable.SelectingPointsCount == 0)
            {
                if (snapInteractor == null || snapInteractor.State != InteractorState.Select)
                {
                    if (rb != null)
                    {
                        rb.isKinematic = false;
                        rb.useGravity = true;
                    }
                }
            }
        }
    }

    private IEnumerator SgancioMorbidoRoutine()
    {
        Debug.Log($"[CassetteIdentity] Esecuzione Sgancio Morbido per {cassetteID} dallo slot libreria.");
        snapInteractor.enabled = false;
        yield return null; 
        snapInteractor.enabled = true;
    }

    private void HandleSnapStateChanged(InteractorStateChangeArgs args)
    {
        if (args.NewState == InteractorState.Select)
        {
            SnapInteractable zonaAgganciata = snapInteractor.Interactable;
            if (zonaAgganciata != null)
            {
                if (zonaAgganciata.gameObject.GetComponentInParent<SnapZone>() == null)
                {
                    librarySlotPosition = zonaAgganciata.transform.position;
                    librarySlotRotation = zonaAgganciata.transform.rotation;
                    
                    Debug.Log($"[CassetteIdentity] {cassetteID} agganciata stabilmente a slot libreria: '{zonaAgganciata.gameObject.name}'. Posizione salvata.");
                    
                    if (rb != null)
                    {
                        rb.isKinematic = true;
                        rb.linearVelocity = Vector3.zero;
                        rb.angularVelocity = Vector3.zero;
                    }
                }
                else
                {
                    Debug.Log($"[CassetteIdentity] {cassetteID} inserita con successo nel lettore VCR.");
                }
            }
        }
    }
}