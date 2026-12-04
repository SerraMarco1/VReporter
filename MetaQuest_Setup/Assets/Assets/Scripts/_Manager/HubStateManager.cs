using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Collections;

public enum HubState 
{ 
    Default, 
    CassettaInserita, 
    Emergenza 
}

public class HubStateManager : MonoBehaviour
{
    [Header("Stato Corrente")]
    public HubState currentState = HubState.Default;

    [Header("Componenti UI")]
    public CategoryPanelGenerator categoryPanelGenerator;

    [Header("Messaggi Stato Hub")]
    public string defaultStatusMessage = "Inserisci una cassetta per iniziare";
    public string loadingStatusMessage = "Caricamento cassetta...";
    public string categoryReadyStatusMessage = "Seleziona una categoria";
    public string emptyCassetteStatusMessage = "Nessuna categoria disponibile";

    [Header("Transizioni Visive")]
    public EnvironmentTransitionManager environmentTransition;

    [Header("Gestione Stemma Comune")]
    [Tooltip("Il GameObject Padre dello stemma (quello vuoto che contiene l'Image)")]
    public GameObject stemmaParentTarget;
    
    [Tooltip("Il componente Image effettivo che mostrerà lo stemma")]
    public Image stemmaImageComponent;

    private int stemmaRequestVersion = 0;

    private void Start()
    {
        // REQUISITO: All'avvio (Stato di Default), lo stemma deve essere completamente invisibile
        if (stemmaParentTarget != null)
        {
            stemmaParentTarget.SetActive(false);
            Debug.Log("[HubStateManager] Start: Stemma del comune disattivato di default nello Stato di Default.");
        }
        else
        {
            Debug.LogError("[HubStateManager] ERRORE CRITICO: stemmaParentTarget non assegnato nell'Inspector!");
        }

        ShowStatusMessage(defaultStatusMessage);
    }

    public void TransitionToCassettaInserita(CassetteDataModel data)
    {
        if (data == null)
        {
            Debug.LogError("[HubStateManager] Transizione annullata: dati cassetta nulli.");
            TransitionToDefault();
            return;
        }

        currentState = HubState.CassettaInserita;
        Debug.Log($"[HubStateManager] FSM -> Transizione a: {currentState}. Comune rilevato: {data.Comune}");
        
        if (categoryPanelGenerator != null) 
            categoryPanelGenerator.GenerateCategoryButtons(data);

        ShowStatusMessage(CountPopulatedCategories(data) > 0 ? categoryReadyStatusMessage : emptyCassetteStatusMessage);
        
        // NOTA: La transizione dell'ambiente 360 non viene più forzata qui con una texture fissa,
        // ma viene delegata alla selezione della notizia nella timeline.

        // REQUISITO: Attiva il pannello dello stemma e avvia il download asincrono dal server FastAPI
        if (stemmaParentTarget != null && !string.IsNullOrEmpty(data.StemmaComuneUrl))
        {
            stemmaRequestVersion++;
            stemmaParentTarget.SetActive(true);
            StartCoroutine(DownloadStemmaSprite(data.StemmaComuneUrl, stemmaRequestVersion));
        }
        else if (stemmaParentTarget != null)
        {
            stemmaRequestVersion++;
            stemmaParentTarget.SetActive(false);
            if (stemmaImageComponent != null) stemmaImageComponent.sprite = null;
        }
    }

    public void TransitionToDefault(string statusMessage = null)
    {
        currentState = HubState.Default;
        Debug.Log($"[HubStateManager] FSM -> Ripristino Stato: {currentState}");
    
        if (categoryPanelGenerator != null) 
            categoryPanelGenerator.ClearPanel();

        if (categoryPanelGenerator != null && categoryPanelGenerator.timelineContentManager != null)
            categoryPanelGenerator.timelineContentManager.ResetContent();
            
        if (environmentTransition != null) 
            environmentTransition.ResetToDefaultEnvironment();

        // REQUISITO: Quando la cassetta viene rimossa, lo stemma si disattiva e si ripulisce la memoria
        if (stemmaParentTarget != null)
        {
            stemmaRequestVersion++;
            stemmaParentTarget.SetActive(false);
            if (stemmaImageComponent != null) stemmaImageComponent.sprite = null;
            Debug.Log("[HubStateManager] Stemma comunale nascosto e rimosso con successo.");
        }

        ShowStatusMessage(string.IsNullOrWhiteSpace(statusMessage) ? defaultStatusMessage : statusMessage);
    }

    public void ShowStatusMessage(string message)
    {
        TimelineContentManager timelineContentManager = GetTimelineContentManager();
        if (timelineContentManager != null && timelineContentManager.videoPanelManager != null)
        {
            timelineContentManager.videoPanelManager.ShowStatusMessage(message);
        }
    }

    private TimelineContentManager GetTimelineContentManager()
    {
        if (categoryPanelGenerator != null)
        {
            return categoryPanelGenerator.timelineContentManager;
        }

        return null;
    }

    private int CountPopulatedCategories(CassetteDataModel data)
    {
        if (data == null || data.Categorie == null) return 0;

        int count = 0;
        foreach (CategoriaModel categoria in data.Categorie)
        {
            if (categoria != null && categoria.Notizie != null && categoria.Notizie.Count > 0)
            {
                count++;
            }
        }

        return count;
    }

    private IEnumerator DownloadStemmaSprite(string url, int requestVersion)
    {
        Debug.Log($"[HubStateManager] Avvio scaricamento stemma istituzionale: {url}");

        using (UnityWebRequest webRequest = UnityWebRequestTexture.GetTexture(url))
        {
            webRequest.timeout = 10;
            yield return webRequest.SendWebRequest();

            if (webRequest.result == UnityWebRequest.Result.ConnectionError || 
                webRequest.result == UnityWebRequest.Result.ProtocolError)
            {
                Debug.LogError($"[HubStateManager] Errore di rete nel download dello stemma: {webRequest.error}");
            }
            else
            {
                if (requestVersion != stemmaRequestVersion)
                {
                    Debug.Log("[HubStateManager] Download stemma completato ma superato da un reset/stato successivo.");
                    yield break;
                }

                Texture2D texture = DownloadHandlerTexture.GetContent(webRequest);
                // Creazione dello sprite preservando le proporzioni verticali originali
                Sprite stemmaSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                
                if (stemmaImageComponent != null)
                {
                    stemmaImageComponent.sprite = stemmaSprite;
                    Debug.Log("[HubStateManager] SUCCESSO: Texture dello stemma caricata e applicata all'Image UI.");
                }
            }
        }
    }
}
