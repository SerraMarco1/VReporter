using UnityEngine;
using Oculus.Interaction;

/// <summary>
/// Gestisce il fail-safe del pannello informazioni, assicurandosi che resti fermo a mezz'aria
/// dopo il rilascio e fornendo log dettagliati per ogni stato di interazione.
/// Da applicare al Root (PannelloInformazioni).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Grabbable))]
public class InfoPanelGrabManager : MonoBehaviour
{
    private Rigidbody _rigidbody;
    private Grabbable _grabbable;

    private void Awake()
    {
        Debug.Log("[InfoPanelGrabManager] Awake: Inizializzazione componenti in corso...");

        _rigidbody = GetComponent<Rigidbody>();
        _grabbable = GetComponent<Grabbable>();

        // Fail-Safe: Forziamo la configurazione fisica corretta all'avvio
        if (!_rigidbody.isKinematic)
        {
            Debug.LogWarning("[InfoPanelGrabManager] Attenzione: Rigidbody non era Kinematico. Forzatura isKinematic = true per evitare cadute.");
            _rigidbody.isKinematic = true;
        }

        if (_rigidbody.useGravity)
        {
            Debug.LogWarning("[InfoPanelGrabManager] Attenzione: Gravità attiva. Forzatura useGravity = false.");
            _rigidbody.useGravity = false;
        }
    }

    private void OnEnable()
    {
        if (_grabbable != null)
        {
            _grabbable.WhenPointerEventRaised += HandlePointerEvent;
            Debug.Log("[InfoPanelGrabManager] OnEnable: Iscritto agli eventi WhenPointerEventRaised del Grabbable.");
        }
    }

    private void OnDisable()
    {
        if (_grabbable != null)
        {
            _grabbable.WhenPointerEventRaised -= HandlePointerEvent;
        }
    }

    private void HandlePointerEvent(PointerEvent evt)
    {
        switch (evt.Type)
        {
            case PointerEventType.Select:
                Debug.Log($"[InfoPanelGrabManager] EVENTO GRAB: Pannello afferrato dall'interactor ID {evt.Identifier}.");
                break;

            case PointerEventType.Unselect:
                Debug.Log($"[InfoPanelGrabManager] EVENTO RILASCIO: Pannello rilasciato. Pos: {transform.position}");
                EnforceKinematicState();
                break;
        }
    }

    private void EnforceKinematicState()
    {
        // Forziamo lo stop totale di ogni vettore di movimento per evitare il "drift" nello spazio
        _rigidbody.linearVelocity = Vector3.zero;
        _rigidbody.angularVelocity = Vector3.zero;
        _rigidbody.isKinematic = true;

        Debug.Log("[InfoPanelGrabManager] CONTROLLO DI SICUREZZA: Velocità azzerate. Il pannello è stabile e fluttuante.");
    }
}