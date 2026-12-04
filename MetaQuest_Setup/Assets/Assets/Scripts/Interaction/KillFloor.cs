using UnityEngine;
using Oculus.Interaction;
using System.Collections.Generic;

public class KillFloor : MonoBehaviour
{
    private List<SnapInteractable> librarySlotsCache = new List<SnapInteractable>();
    private CassetteIdentity[] allCassettesInScene;

    private void Start()
    {
        // 1. Trova tutti gli snap presenti nella scena all'avvio
        SnapInteractable[] allSnaps = FindObjectsByType<SnapInteractable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        
        foreach (SnapInteractable snap in allSnaps)
        {
            // Esclude categoricamente lo snap del lettore VCR
            if (snap.gameObject.GetComponentInParent<SnapZone>() == null)
            {
                librarySlotsCache.Add(snap);
                Debug.Log($"[KillFloor] Registrato slot libreria sicuro in cache: '{snap.gameObject.name}' a coordinate {snap.transform.position}");
            }
        }

        // 2. Memorizza in cache il riferimento a tutte le cassette della scena per evitare Find pesanti a runtime
        allCassettesInScene = FindObjectsByType<CassetteIdentity>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        
        Debug.Log($"[KillFloor] Inizializzazione completata. Slot in cache: {librarySlotsCache.Count} | Cassette tracciate: {allCassettesInScene.Length}");
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent<CassetteIdentity>(out CassetteIdentity cassettaCaduta))
        {
            Debug.Log($"[KillFloor] COINVOLGIMENTO CASSETTA: '{cassettaCaduta.cassetteID}' è caduta. Arresto dinamiche fisiche.");

            Rigidbody rb = other.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
            }

            // Destinazione di emergenza iniziale (la sua ultima posizione nota)
            Vector3 destinazioneFinale = cassettaCaduta.librarySlotPosition;
            Quaternion rotazioneFinale = cassettaCaduta.librarySlotRotation;
            bool slotVeramenteLiberoTrovato = false;

            // Scansione di ogni slot della libreria in cache
            for (int i = 0; i < librarySlotsCache.Count; i++)
            {
                SnapInteractable slotcorrente = librarySlotsCache[i];
                if (slotcorrente == null) continue;

                Vector3 posizioneSlot = slotcorrente.transform.position;
                bool slotGiaOccupatoDaQualcuno = false;

                // CONTROLLO DI SICUREZZA GEOMETRICO: Controlliamo se UN'ALTRA cassetta possiede già questo slot
                for (int j = 0; j < allCassettesInScene.Length; j++)
                {
                    CassetteIdentity altraCassetta = allCassettesInScene[j];
                    
                    // Saltiamo il controllo se è la cassetta stessa che sta cadendo
                    if (altraCassetta == null || altraCassetta == cassettaCaduta) continue;

                    // Calcolo della distanza tra la posizione dello slot e la destinazione assegnata all'altra cassetta
                    float distanzaAssegnata = Vector3.Distance(altraCassetta.librarySlotPosition, posizioneSlot);
                    
                    // Se un'altra cassetta ha come obiettivo questo slot (distanza minima), lo slot è occupato virtualmente
                    if (distanzaAssegnata < 0.01f)
                    {
                        slotGiaOccupatoDaQualcuno = true;
                        Debug.Log($"[KillFloor] Slot '{slotcorrente.gameObject.name}' RIFIUTATO: Già prenotato o occupato da '{altraCassetta.cassetteID}'");
                        break; // Inutile controllare le altre cassette per questo slot, passiamo al prossimo
                    }
                }

                // Se nessuna cassetta rivendica questo slot, lo prendiamo subito
                if (!slotGiaOccupatoDaQualcuno)
                {
                    destinazioneFinale = posizioneSlot;
                    rotazioneFinale = slotcorrente.transform.rotation;
                    slotVeramenteLiberoTrovato = true;
                    
                    // AGGIORNAMENTO REQUISITO CRITICO: Assegniamo subito la nuova destinazione alla cassetta
                    // in modo che i cicli successivi o altre cadute la vedano occupata istantaneamente
                    cassettaCaduta.librarySlotPosition = destinazioneFinale;
                    cassettaCaduta.librarySlotRotation = rotazioneFinale;

                    Debug.Log($"[KillFloor] RISOLTO: Trovato slot matematicamente vuoto: '{slotcorrente.gameObject.name}'. Coordinate assegnate.");
                    break; 
                }
            }

            if (!slotVeramenteLiberoTrovato)
            {
                Debug.LogWarning($"[KillFloor] Emergenza: Nessuno slot privo di prenotazione trovato. Uso fallback su ultima posizione nota.");
            }

            // Eseguiamo il teletrasporto fisico
            other.transform.position = destinazioneFinale;
            other.transform.rotation = rotazioneFinale;

            // Reset magnetico Meta SDK per forzare il riconoscimento immediato del nuovo snap
            SnapInteractor interactor = cassettaCaduta.GetComponentInChildren<SnapInteractor>(true);
            if (interactor != null)
            {
                interactor.enabled = false;
                interactor.enabled = true;
            }
            
            Debug.Log($"[KillFloor] Teletrasporto completato con successo per '{cassettaCaduta.cassetteID}' a {destinazioneFinale}");
        }
    }
}