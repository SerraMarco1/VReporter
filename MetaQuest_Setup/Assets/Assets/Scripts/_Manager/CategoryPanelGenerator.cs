using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class CategoryPanelGenerator : MonoBehaviour
{
    [Header("Riferimenti UI")]
    [Tooltip("Il pannello Canvas che contiene il Vertical Layout Group")]
    public Transform panelContainer;
    
    [Tooltip("Il Prefab del bottone testuale (TextMeshPro)")]
    public GameObject buttonPrefab;

    [Header("Integrazione Timeline")]
    [Tooltip("Riferimento al manager della timeline per iniettare i dati al click")]
    public TimelineContentManager timelineContentManager;

    private void Start()
    {
        if (panelContainer == null) 
            Debug.LogError("[CategoryPanelGenerator] ERRORE CRITICO: panelContainer non assegnato nell'Inspector!");
        if (buttonPrefab == null) 
            Debug.LogError("[CategoryPanelGenerator] ERRORE CRITICO: buttonPrefab non assegnato nell'Inspector!");
        if (timelineContentManager == null) 
            Debug.LogError("[CategoryPanelGenerator] ERRORE CRITICO: timelineContentManager non assegnato nell'Inspector!");
    }

    /// <summary>
    /// Genera i bottoni leggendo il modello dati della cassetta.
    /// </summary>
    public void GenerateCategoryButtons(CassetteDataModel data)
    {
        if (panelContainer == null || buttonPrefab == null)
        {
            Debug.LogError("[CategoryPanelGenerator] Generazione annullata: riferimenti UI mancanti.");
            return;
        }

        if (data == null || data.Categorie == null)
        {
            Debug.LogWarning("[CategoryPanelGenerator] Dati cassetta assenti o senza categorie. Pulisco il pannello.");
            ClearPanel();
            return;
        }

        Debug.Log("[CategoryPanelGenerator] Inizio generazione dinamica dei bottoni delle Categorie...");
        
        // Pulizia preventiva dei vecchi elementi dell'interfaccia
        ClearPanel();

        int buttonsCreated = 0;

        // Ciclo di analisi delle categorie ricevute dal server FastAPI
        foreach (CategoriaModel categoria in data.Categorie)
        {
            // REQUISITO: La categoria viene mostrata solo se contiene effettivamente delle notizie
            if (categoria.Notizie != null && categoria.Notizie.Count > 0)
            {
                Debug.Log($"[CategoryPanelGenerator] Categoria '{categoria.Nome}' valida ({categoria.Notizie.Count} notizie). Istanzio il componente UI.");

                GameObject newButton = Instantiate(buttonPrefab, panelContainer);
                newButton.name = $"Btn_Categoria_{categoria.Nome}";

                // Configurazione del testo TextMeshPro
                TextMeshProUGUI btnText = newButton.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null)
                {
                    btnText.text = categoria.Nome;
                }
                else
                {
                    Debug.LogWarning($"[CategoryPanelGenerator] Avviso: il prefab '{newButton.name}' non ha un componente TextMeshProUGUI nei figli.");
                }

                // Configurazione del click del pulsante (Interaction SDK / Unity UI)
                Button btnComponent = newButton.GetComponent<Button>();
                if (btnComponent != null)
                {
                    List<NotiziaModel> notizieDellaCategoria = categoria.Notizie;
                    string nomeCategoria = categoria.Nome;

                    btnComponent.onClick.AddListener(() => OnCategoryClicked(nomeCategoria, notizieDellaCategoria));
                }

                buttonsCreated++;
            }
            else
            {
                // REQUISITO: Le categorie vuote vengono automaticamente oscurate per non appesantire l'interfaccia
                Debug.Log($"[CategoryPanelGenerator] Categoria '{categoria.Nome}' vuota. Generazione bottone saltata (Oscurato).");
            }
        }

        Debug.Log($"[CategoryPanelGenerator] Fine elaborazione. Generati correttamente {buttonsCreated} bottoni sul pannello.");
    }

    /// <summary>
    /// Svuota il pannello distruggendo i bottoni figli.
    /// </summary>
    public void ClearPanel()
    {
        if (panelContainer == null)
        {
            return;
        }

        int figliDaDistruggere = panelContainer.childCount;
        foreach (Transform child in panelContainer)
        {
            Destroy(child.gameObject);
        }
        Debug.Log($"[CategoryPanelGenerator] Pulizia pannello completata. Rimossi {figliDaDistruggere} vecchi bottoni.");
    }

    /// <summary>
    /// Funzione di callback attivata al tocco del pulsante categoria.
    /// </summary>
    private void OnCategoryClicked(string categoryName, List<NotiziaModel> notizie)
    {
        int newsCount = notizie != null ? notizie.Count : 0;
        Debug.Log($"[CategoryPanelGenerator] EVENTO UI: Selezionata categoria '{categoryName}'. Iniezione di {newsCount} notizie nella timeline.");
        
        if (timelineContentManager != null)
        {
            // MODIFICATO: adesso passiamo anche categoryName come richiesto dalla nuova firma
            timelineContentManager.SetupCategoryContents(categoryName, notizie);
        }
        else
        {
            Debug.LogError("[CategoryPanelGenerator] Errore di flusso: Riferimento a timelineContentManager nullo al momento del click!");
        }
    }
}
