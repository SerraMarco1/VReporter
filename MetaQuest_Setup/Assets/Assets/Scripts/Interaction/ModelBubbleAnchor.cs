using UnityEngine;
using Oculus.Interaction;

/// <summary>
/// Gestisce la stabilità del modello 3D: congela l'oggetto al rilascio.
/// </summary>
public class ModelBubbleAnchor : MonoBehaviour
{
    [Header("Impostazioni Bolla")]
    [Tooltip("Distanza entro cui l'oggetto torna al punto di spawn originale")]
    public float distanzaDiSnap = 0.3f; 
    
    private Vector3 puntoDiAncoraggio;
    private Quaternion rotazioneAncoraggio;
    private Vector3 scalaOriginale;
    
    private Grabbable grabbableComponent;
    private Rigidbody rb;

    public void InizializzaBolla(Vector3 anchorPos, Quaternion anchorRot, Vector3 scale)
    {
        puntoDiAncoraggio = anchorPos;
        rotazioneAncoraggio = anchorRot;
        scalaOriginale = scale;
        
        rb = GetComponent<Rigidbody>();
        grabbableComponent = GetComponent<Grabbable>();
        
        if (grabbableComponent != null)
        {
            grabbableComponent.WhenPointerEventRaised += GestisciEventiGrab;
            Debug.Log($"[ModelBubbleAnchor] Inizializzato per {gameObject.name}");
        }
    }

    private void GestisciEventiGrab(PointerEvent evt)
    {
        if (evt.Type == PointerEventType.Select)
        {
            // Quando lo prendiamo, lo rendiamo dinamico per permettere la manipolazione
            if (rb != null)
            {
                rb.isKinematic = false;
                Debug.Log($"[ModelBubbleAnchor] Grab: {gameObject.name} reso dinamico.");
            }
        }
        else if (evt.Type == PointerEventType.Unselect)
        {
            // 1. Logica di Snap (se molto vicino all'origine)
            float distanza = Vector3.Distance(transform.position, puntoDiAncoraggio);
            if (distanza <= distanzaDiSnap)
            {
                transform.position = puntoDiAncoraggio;
                transform.rotation = rotazioneAncoraggio;
                transform.localScale = scalaOriginale;
                Debug.Log($"[ModelBubbleAnchor] Snap: {gameObject.name} tornato all'origine.");
            }

            // 2. LOGICA DI CONGELAMENTO (Freeze)
            // Indipendentemente dalla distanza, lo blocchiamo dove si trova
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true; // Congela l'oggetto nello spazio
            }
            
            Debug.Log($"[ModelBubbleAnchor] Rilascio: {gameObject.name} congelato a {transform.position}");
        }
    }

    private void OnDestroy()
    {
        if (grabbableComponent != null)
        {
            grabbableComponent.WhenPointerEventRaised -= GestisciEventiGrab;
        }
    }
}