using UnityEngine;
using Oculus.Interaction;

public class GuidaCassetta : MonoBehaviour
{
    [Header("Riferimenti Guida")]
    public GameObject ghostVisual;
    public MeshRenderer ghostRenderer;
    public SnapZone lettoreSnapZone;

    [Header("Colori Feedback")]
    public Color coloreLibero = new Color(0.1f, 0.8f, 1f, 0.4f);
    public Color coloreOccupato = new Color(1f, 0.1f, 0.1f, 0.6f);

    private CassetteIdentity[] tutteLeCassette;

    private void Start()
    {
        if (ghostVisual == null || ghostRenderer == null || lettoreSnapZone == null)
        {
            Debug.LogError("[GuidaCassetta] Componenti critici mancanti nell'Inspector. Script disabilitato.");
            enabled = false;
            return;
        }

        ghostVisual.SetActive(false);

        // Caching preventivo delle istanze per ottimizzare le performance su 17 cassette
        tutteLeCassette = FindObjectsByType<CassetteIdentity>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Debug.Log($"[GuidaCassetta] Inizializzazione completata. Monitoraggio attivo su {tutteLeCassette.Length} cassette.");
    }

    private void Update()
    {
        if (tutteLeCassette == null) return;

        bool almenoUnaInMano = false;

        // Scansione dello stato nativo privo di lag
        for (int i = 0; i < tutteLeCassette.Length; i++)
        {
            if (tutteLeCassette[i] != null && tutteLeCassette[i].IsCurrentlyHeld())
            {
                almenoUnaInMano = true;
                break;
            }
        }

        if (almenoUnaInMano)
        {
            if (!ghostVisual.activeSelf)
            {
                ghostVisual.SetActive(true);
                Debug.Log("[GuidaCassetta] Rilevato grab attivo. Ghost attivato.");
            }

            bool isOccupato = lettoreSnapZone.HasCassette;
            Color coloreTarget = isOccupato ? coloreOccupato : coloreLibero;

            if (ghostRenderer.material.color != coloreTarget)
            {
                ghostRenderer.material.color = coloreTarget;
                Debug.Log($"[GuidaCassetta] Cambio colore feedback. Stato lettore occupato = {isOccupato}");
            }
        }
        else
        {
            if (ghostVisual.activeSelf)
            {
                ghostVisual.SetActive(false);
                Debug.Log("[GuidaCassetta] Nessuna cassetta impugnata. Ghost disattivato.");
            }
        }
    }
}