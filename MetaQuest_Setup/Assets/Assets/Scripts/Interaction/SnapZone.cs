using System.Collections;
using UnityEngine;
using Oculus.Interaction;

public class SnapZone : MonoBehaviour
{
    [Header("Componenti Meta SDK")]
    public SnapInteractable snapZone;
    
    [Header("Animazione")]
    public Transform endPosition;
    public float insertSpeed = 2f;
    public float ejectDuration = 0.65f;
    [Range(0.1f, 1f)]
    public float ejectParkedFraction = 0.55f;
    public float pickupRestoreDistance = 0.12f;

    [Header("Logica di Sistema")]
    public CassetteManager cassetteManager;

    private Vector3 initialSnapLocalPos;
    private CassetteIdentity currentCassette;
    private Coroutine slideRoutine;
    private Coroutine pickupRestoreRoutine;
    private CassetteIdentity parkedEjectedCassette;
    private bool isEjecting;
    private bool isFullyInserted = false;

    public bool HasCassette => isFullyInserted || parkedEjectedCassette != null || isEjecting;

    void Start()
    {
        if (snapZone == null)
        {
            Debug.LogError("[SnapZone] ERRORE CRITICO: snapZone non assegnata nell'Inspector.");
            enabled = false;
            return;
        }

        initialSnapLocalPos = snapZone.transform.localPosition;
        snapZone.WhenStateChanged += HandleSnapStateChanged;
        snapZone.WhenSelectingInteractorAdded.Action += HandleInteractorAdded;
        snapZone.WhenSelectingInteractorRemoved.Action += HandleInteractorRemoved;
        Debug.Log("[SnapZone] Inizializzazione completata. In ascolto di eventi Meta SDK.");
    }

    private void OnDestroy()
    {
        if (snapZone != null)
        {
            snapZone.WhenStateChanged -= HandleSnapStateChanged;
            snapZone.WhenSelectingInteractorAdded.Action -= HandleInteractorAdded;
            snapZone.WhenSelectingInteractorRemoved.Action -= HandleInteractorRemoved;
        }
    }

    private void Update()
    {
        if (snapZone != null)
        {
            bool deveEssereAttivo = !HasCassette;
            if (snapZone.enabled != deveEssereAttivo)
            {
                snapZone.enabled = deveEssereAttivo;
                Debug.Log($"[SnapZone] Update: Stato interattore modificato. Disponibile per Grab: {deveEssereAttivo}");
            }
        }
    }

    private void HandleInteractorAdded(IInteractorView interactor)
    {
        Component interactorComponent = interactor as Component;
        if (interactorComponent != null)
            {
            currentCassette = interactorComponent.GetComponentInParent<CassetteIdentity>();
            if (currentCassette != null)
            {
                parkedEjectedCassette = null;
                isFullyInserted = false;
                if (pickupRestoreRoutine != null) StopCoroutine(pickupRestoreRoutine);
                Debug.Log($"[SnapZone] EVENTO SDK: Cassetta intercettata nel canale d'ingresso. ID: '{currentCassette.cassetteID}'");
            }
        }
    }

    private void HandleInteractorRemoved(IInteractorView interactor)
    {
        // DETERMINISTICO: Se la cassetta sta completando l'inserimento o è in espulsione,
        // ignoriamo gli sganci spuri generati dallo spostamento delle mesh di Meta SDK.
        if (isEjecting || isFullyInserted || slideRoutine != null) 
        {
            Debug.Log("[SnapZone] Sgancio interattore ignorato protetto (Cassetta in movimento/stabile).");
            return; 
        }

        bool hadCassette = currentCassette != null;
        currentCassette = null;

        if (hadCassette && cassetteManager != null)
        {
            Debug.Log("[SnapZone] Reset: Cassetta rimossa manualmente prima dell'inserimento.");
            cassetteManager.OnCassetteRemoved();
        }
    }

    private void HandleSnapStateChanged(InteractableStateChangeArgs args)
    {
        if (isEjecting) return;

        if (args.NewState == InteractableState.Select)
        {
            if (slideRoutine != null) StopCoroutine(slideRoutine);
            slideRoutine = StartCoroutine(SlideCassetteIn());
        }
        else if (args.PreviousState == InteractableState.Select && args.NewState != InteractableState.Select)
        {
            if (!HasCassette && slideRoutine == null)
            {
                snapZone.transform.localPosition = initialSnapLocalPos;
            }
        }
    }

    public bool EjectCurrentCassette()
    {
        if (isEjecting || parkedEjectedCassette != null) return false;

        CassetteIdentity cassetteToEject = currentCassette != null ? currentCassette : FindInsertedCassetteCandidate();
        if (cassetteToEject == null) return false;

        if (slideRoutine != null) StopCoroutine(slideRoutine);
        slideRoutine = StartCoroutine(EjectCassetteRoutine(cassetteToEject));
        return true;
    }

    private IEnumerator SlideCassetteIn()
    {
        // BLINDAGGIO: Memorizzazione locale immodificabile dagli eventi esterni
        CassetteIdentity cassettaTarget = currentCassette;
        if (cassettaTarget == null)
        {
            Debug.LogError("[SnapZone] Errore Fatale Coroutine: currentCassette è nullo all'avvio dell'animazione.");
            slideRoutine = null;
            yield break;
        }

        string idCassettaProtetto = cassettaTarget.cassetteID;
        float progress = 0;
        Vector3 startPos = snapZone.transform.position;
        Vector3 targetPos = endPosition.position;

        Debug.Log($"[SnapZone] Avvio Lerp fisico di inserimento per ID: {idCassettaProtetto}");

        while (progress < 1)
        {
            progress += Time.deltaTime * insertSpeed;
            snapZone.transform.position = Vector3.Lerp(startPos, targetPos, progress);
            yield return null;
        }

        // Ancoraggio e congelamento rigido della cassetta target
        cassettaTarget.transform.position = endPosition.position;
        cassettaTarget.transform.rotation = endPosition.rotation;

        Rigidbody cassetteRb = cassettaTarget.GetComponent<Rigidbody>();
        if (cassetteRb != null)
        {
            cassetteRb.linearVelocity = Vector3.zero;
            cassetteRb.angularVelocity = Vector3.zero;
            cassetteRb.isKinematic = true;
            cassetteRb.useGravity = false;
        }

        SnapInteractor cassetteSnapInteractor = cassettaTarget.GetComponentInChildren<SnapInteractor>(true);
        if (cassetteSnapInteractor != null)
        {
            cassetteSnapInteractor.enabled = false;
        }

        isFullyInserted = true;
        slideRoutine = null;
        snapZone.transform.localPosition = initialSnapLocalPos;

        Debug.Log($"[SnapZone] Animazione conclusa e hardware congelato. Trasmetto ID sicuro '{idCassettaProtetto}' al CassetteManager.");
        
        if (cassetteManager != null)
        {
            cassetteManager.OnCassetteInserted(idCassettaProtetto);
        }
        else
        {
            Debug.LogError("[SnapZone] Riferimento a CassetteManager mancante nell'Inspector!");
        }
    }

    private IEnumerator EjectCassetteRoutine(CassetteIdentity cassette)
    {
        isEjecting = true;
        isFullyInserted = false; 
        currentCassette = cassette;

        if (cassetteManager != null) cassetteManager.OnCassetteRemoved();

        Transform cassetteTransform = cassette.transform;
        Rigidbody cassetteRigidbody = cassette.GetComponent<Rigidbody>();
        SnapInteractor cassetteSnapInteractor = cassette.GetComponentInChildren<SnapInteractor>(true);

        if (cassetteSnapInteractor != null) cassetteSnapInteractor.enabled = false;

        if (cassetteRigidbody != null)
        {
            cassetteRigidbody.linearVelocity = Vector3.zero;
            cassetteRigidbody.angularVelocity = Vector3.zero;
            cassetteRigidbody.useGravity = false;
            cassetteRigidbody.isKinematic = true;
        }

        Vector3 startPosition = endPosition.position; 
        Vector3 entryPosition = GetInitialSnapWorldPosition();
        Vector3 targetPosition = Vector3.Lerp(startPosition, entryPosition, Mathf.Clamp01(ejectParkedFraction));
        Quaternion targetRotation = snapZone.transform.rotation;
        float duration = Mathf.Max(0.05f, ejectDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            cassetteTransform.SetPositionAndRotation(Vector3.Lerp(startPosition, targetPosition, t), Quaternion.Slerp(cassetteTransform.rotation, targetRotation, t));
            yield return null;
        }

        cassetteTransform.SetPositionAndRotation(targetPosition, targetRotation);
        snapZone.transform.localPosition = initialSnapLocalPos;

        currentCassette = null;
        parkedEjectedCassette = cassette;
        isEjecting = false;
        slideRoutine = null;

        if (pickupRestoreRoutine != null) StopCoroutine(pickupRestoreRoutine);
        pickupRestoreRoutine = StartCoroutine(RestoreCassetteAfterPickupRoutine(cassette, cassetteRigidbody, cassetteSnapInteractor, targetPosition));
    }

    private IEnumerator RestoreCassetteAfterPickupRoutine(CassetteIdentity cassette, Rigidbody cassetteRigidbody, SnapInteractor cassetteSnapInteractor, Vector3 parkedPosition)
    {
        float restoreDistance = Mathf.Max(0.03f, pickupRestoreDistance);
        while (cassette != null && Vector3.Distance(cassette.transform.position, parkedPosition) < restoreDistance) yield return null;

        Debug.Log("[SnapZone] Cassetta prelevata. Ripristino magnetizzazione.");

        if (cassetteRigidbody != null)
        {
            cassetteRigidbody.linearVelocity = Vector3.zero;
            cassetteRigidbody.angularVelocity = Vector3.zero;
            cassetteRigidbody.useGravity = false;
            cassetteRigidbody.isKinematic = false;
        }

        if (cassetteSnapInteractor != null) cassetteSnapInteractor.enabled = true;
        if (parkedEjectedCassette == cassette) parkedEjectedCassette = null;
        pickupRestoreRoutine = null;
    }

    private Vector3 GetInitialSnapWorldPosition()
    {
        Transform snapTransform = snapZone.transform;
        return snapTransform.parent != null ? snapTransform.parent.TransformPoint(initialSnapLocalPos) : initialSnapLocalPos;
    }

    private CassetteIdentity FindInsertedCassetteCandidate()
    {
        if (snapZone == null) return null;
        Vector3 referencePosition = endPosition != null ? endPosition.position : snapZone.transform.position;
        CassetteIdentity[] cassettes = FindObjectsByType<CassetteIdentity>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        CassetteIdentity nearestCassette = null;
        float nearestDistance = 0.05f;

        foreach (CassetteIdentity cassette in cassettes)
        {
            if (cassette == null) continue;
            float distance = Vector3.Distance(cassette.transform.position, referencePosition);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestCassette = cassette;
            }
        }
        return nearestCassette;
    }
}