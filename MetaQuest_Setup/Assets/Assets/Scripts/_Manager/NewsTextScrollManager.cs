using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Gestisce lo scorrimento del testo della notizia, assicurandosi che 
/// torni in cima ogni volta che viene caricato un nuovo contenuto.
/// </summary>
[RequireComponent(typeof(ScrollRect))]
public class NewsTextScrollManager : MonoBehaviour
{
    private ScrollRect _scrollRect;

    private void Awake()
    {
        _scrollRect = GetComponent<ScrollRect>();
        if (_scrollRect == null)
        {
            Debug.LogError("[NewsTextScrollManager] ERRORE: Componente ScrollRect non trovato sul Panel!");
        }
        else
        {
            Debug.Log("[NewsTextScrollManager] Inizializzato correttamente.");
        }
    }

    /// <summary>
    /// Riporta la barra di scorrimento invisibile esattamente all'inizio (Top).
    /// Da richiamare quando il VideoPanelManager inietta il nuovo testo.
    /// </summary>
    public void ResetScrollPositionToTop()
    {
        if (_scrollRect != null)
        {
            // normalizedPosition usa un vettore (X, Y) dove (0,1) significa sinistra-alto.
            _scrollRect.normalizedPosition = new Vector2(0f, 1f);
            Debug.Log("[NewsTextScrollManager] Posizione di scorrimento del testo resettata in cima.");
        }
        else
        {
            Debug.LogWarning("[NewsTextScrollManager] Impossibile resettare lo scroll: _scrollRect e' nullo.");
        }
    }
}