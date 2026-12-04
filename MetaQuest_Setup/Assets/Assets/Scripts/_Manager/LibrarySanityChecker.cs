using UnityEngine;
using Oculus.Interaction;
using System.Collections.Generic;

public class LibrarySanityChecker : MonoBehaviour
{
    private void Awake()
    {
        Debug.Log("=== [DIAGNOSTICA AVVIO] SCANSIONE STRUTTURA LIBRERIA ===");
        EseguiControlloCompleto();
    }

    private void EseguiControlloCompleto()
    {
        // 1. Recupero di tutte le cassette disposte nella scena (attive e inattive)
        CassetteIdentity[] cassetteTrovate = FindObjectsByType<CassetteIdentity>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        
        // 2. Recupero di tutti i punti di aggancio magnetici (SnapInteractable)
        SnapInteractable[] tuttiGliSnap = FindObjectsByType<SnapInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        
        List<SnapInteractable> slotLibreria = new List<SnapInteractable>();
        SnapZone lettoreVCR = FindFirstObjectByType<SnapZone>();

        foreach (SnapInteractable snap in tuttiGliSnap)
        {
            if (snap == null) continue;
            // Esclude lo snap interno del VCR per isolare solo i punti della libreria fisica
            if (snap.gameObject.GetComponentInParent<SnapZone>() == null)
            {
                slotLibreria.Add(snap);
            }
        }

        Debug.Log($"[Diagnostica] Rilevati in scena: {cassetteTrovate.Length} cassette e {slotLibreria.Count} slot libreria.");

        // TEST 1: Controllo di corrispondenza quantitativa
        if (cassetteTrovate.Length > slotLibreria.Count)
        {
            Debug.LogError($"[DIAGNOSTICA ERRORE] Sovraffollamento: Ci sono {cassetteTrovate.Length} cassette ma solo {slotLibreria.Count} slot liberi in libreria. Rischio compenetrazione al respawn!");
        }

        // TEST 2: Verifica ID duplicati o vuoti nelle cassette
        HashSet<string> idRegistrati = new HashSet<string>();
        for (int i = 0; i < cassetteTrovate.Length; i++)
        {
            CassetteIdentity cassetta = cassetteTrovate[i];
            if (cassetta == null) continue;

            string id = cassetta.cassetteID;

            if (string.IsNullOrWhiteSpace(id))
            {
                Debug.LogError($"[DIAGNOSTICA ERRORE] Il GameObject '{cassetta.gameObject.name}' ha il campo 'cassetteID' vuoto!", cassetta.gameObject);
            }
            else if (id == "comune_test")
            {
                Debug.LogWarning($"[Diagnostica Avviso] La cassetta '{cassetta.gameObject.name}' sta ancora usando l'ID provvisorio 'comune_test'.");
            }

            if (idRegistrati.Contains(id))
            {
                Debug.LogError($"[DIAGNOSTICA ERRORE] Rilevato ID DUPLICATO: '{id}' è assegnato a più cassette in scena! Il backend andrà in conflitto.", cassetta.gameObject);
            }
            else if (!string.IsNullOrWhiteSpace(id))
            {
                idRegistrati.Add(id);
            }
        }

        // TEST 3: Verifica sovrapposizione geometrica degli slot libreria (Errori di incollatura/duplicazione in scena)
        for (int i = 0; i < slotLibreria.Count; i++)
        {
            for (int j = i + 1; j < slotLibreria.Count; j++)
            {
                float distanza = Vector3.Distance(slotLibreria[i].transform.position, slotLibreria[j].transform.position);
                if (distanza < 0.02f) // Meno di 2 centimetri di distanza significa che sono sovrapposti
                {
                    Debug.LogError($"[DIAGNOSTICA ERRORE] Slot Libreria sovrapposti! '{slotLibreria[i].gameObject.name}' e '{slotLibreria[j].gameObject.name}' occupano la stessa posizione geometrica.", slotLibreria[i].gameObject);
                }
            }
        }

        // TEST 4: Verifica accoppiamento con il lettore VCR
        if (lettoreVCR == null)
        {
            Debug.LogError("[DIAGNOSTICA ERRORE] Manca il componente SnapZone (Lettore VCR) all'interno della scena!");
        }

        Debug.Log("=== [DIAGNOSTICA CONCLUSA] SE NON SONO PRESENTI LOG ROSSI (ERROR), LA LIBRERIA È CONFIGURATA CORRETTAMENTE ===");
    }
}