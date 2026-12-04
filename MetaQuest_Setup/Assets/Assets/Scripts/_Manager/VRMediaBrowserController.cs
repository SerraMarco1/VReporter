using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using TMPro;
using System.Collections;

public class VRMediaBrowserController : MonoBehaviour
{
    [Header("Riferimenti Pannello UI Layout")]
    public Transform containerScorrevole;

    [Header("Assegnazione Prefabs")]
    public GameObject prefabCategoriaHeader;
    public GameObject prefabBrowserItem;

    [Header("Texture di Placeholder Visivo")]
    public Texture2D placeholderVideoIcon;
    public Texture2D placeholderFallbackImageIcon;

    [Header("Riferimenti Moduli Core Sistema")]
    public TimelineContentManager timelineContentManager;
    public VideoPanelManager videoPanelManager;
    public EnvironmentTransitionManager environmentTransitionManager;

    private void Awake()
    {
        Debug.Log("[VRMediaBrowserController] Awake: Controllo accoppiamenti hardware.");
        ResolveSystemReferences();
    }

    private void OnEnable()
    {
        Debug.Log("[VRMediaBrowserController] OnEnable: Apertura browser dei media.");
        InizializzaBrowserMultimediale();
    }

    private void ResolveSystemReferences()
    {
        if (timelineContentManager == null) timelineContentManager = FindFirstObjectByType<TimelineContentManager>();
        if (videoPanelManager == null) videoPanelManager = FindFirstObjectByType<VideoPanelManager>();
        if (environmentTransitionManager == null) environmentTransitionManager = FindFirstObjectByType<EnvironmentTransitionManager>();

        if (containerScorrevole == null) Debug.LogError("[VRMediaBrowserController] containerScorrevole non assegnato!");
        if (prefabCategoriaHeader == null) Debug.LogError("[VRMediaBrowserController] prefabCategoriaHeader non assegnato!");
        if (prefabBrowserItem == null) Debug.LogError("[VRMediaBrowserController] prefabBrowserItem non assegnato!");
    }

    public void InizializzaBrowserMultimediale()
    {
        SvuotaContainerBrowser();

        if (timelineContentManager == null || timelineContentManager.ActiveNews == null)
        {
            CreaHeaderCategoria("NESSUN MEDIA DISPONIBILE (INSERIRE CASSETTA)");
            return;
        }

        ContenutiModel contenuti = timelineContentManager.ActiveNews.Contenuti;
        if (contenuti == null)
        {
            CreaHeaderCategoria("NESSUN CONTENUTO MULTIMEDIALE TROVATO");
            return;
        }

        // --- GRUPPO 1: AMBIENTI IMMERSIVI FOTO ---
        bool haImmaginiImmersive = !string.IsNullOrEmpty(contenuti.ImmagineAmbiente360) || !string.IsNullOrEmpty(contenuti.ImmaginePanoramica180);
        if (haImmaginiImmersive)
        {
            CreaHeaderCategoria("AMBIENTI IMMERSIVI (FOTO)");
            
            if (!string.IsNullOrEmpty(contenuti.ImmagineAmbiente360))
                IstanziaElementoMedia(contenuti.ImmagineAmbiente360, "FOTO IMMERSIVA 360°", TipoMedia.Immagine360);

            if (!string.IsNullOrEmpty(contenuti.ImmaginePanoramica180))
                IstanziaElementoMedia(contenuti.ImmaginePanoramica180, "PANORAMA PARZIALE 180°", TipoMedia.Immagine180);
        }

        // --- GRUPPO 2: VIDEO IMMERSIVI 360° ---
        if (!string.IsNullOrEmpty(contenuti.Video360))
        {
            CreaHeaderCategoria("AMBIENTI IMMERSIVI (VIDEO)");
            IstanziaElementoMedia(contenuti.Video360, "VIDEO SFERICO 360°", TipoMedia.Video360);
        }

        // Forza il ricalcolo immediato del layout grafico del Canvas UI
        if (containerScorrevole != null)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(containerScorrevole.GetComponent<RectTransform>());
        }
    }

    private void CreaHeaderCategoria(string titoloCategoria)
    {
        if (prefabCategoriaHeader == null || containerScorrevole == null) return;
        GameObject header = Instantiate(prefabCategoriaHeader, containerScorrevole);
        TextMeshProUGUI testo = header.GetComponentInChildren<TextMeshProUGUI>();
        if (testo != null) testo.text = titoloCategoria;
    }

    private void IstanziaElementoMedia(string urlFile, string etichettaTipo, TipoMedia tipo)
    {
        if (prefabBrowserItem == null || containerScorrevole == null) return;

        GameObject item = Instantiate(prefabBrowserItem, containerScorrevole);
        
        // Reset di sicurezza della trasformazione geometrica per evitare clipping tridimensionale
        item.transform.localPosition = Vector3.zero;
        item.transform.localRotation = Quaternion.identity;
        item.transform.localScale = Vector3.one;

        LayoutElement layout = item.GetComponent<LayoutElement>();
        if (layout == null) layout = item.AddComponent<LayoutElement>();
        layout.minHeight = 120f;
        layout.preferredHeight = 120f;

        string nomeFileGrezzo = System.IO.Path.GetFileName(urlFile);
        string nomeFilePulito = System.Uri.UnescapeDataString(nomeFileGrezzo);
        item.name = $"Item_{tipo}_{nomeFilePulito}";

        // Ricerca ricorsiva profonda del testo indipendentemente dalla nidificazione del prefab
        Transform textTr = FindChildRecursive(item.transform, "Text_FileName");
        if (textTr != null)
        {
            TextMeshProUGUI labelTmp = textTr.GetComponent<TextMeshProUGUI>();
            if (labelTmp != null)
            {
                labelTmp.text = $"{etichettaTipo}\n<color=#FFFFFF>{nomeFilePulito}</color>";
            }
            else
            {
                Text labelLegacy = textTr.GetComponent<Text>();
                if (labelLegacy != null) labelLegacy.text = $"{etichettaTipo}\n{nomeFilePulito}";
            }
        }

        // Ricerca ricorsiva profonda del display dell'anteprima
        Transform imgTr = FindChildRecursive(item.transform, "ThumbnailDisplay");
        if (imgTr != null)
        {
            if (tipo == TipoMedia.Video360)
            {
                ApplicaTextureAComponente(imgTr, placeholderVideoIcon);
                Debug.Log($"[VRMediaBrowserController] Applicato placeholder video visibile per: {nomeFilePulito}");
            }
            else
            {
                StartCoroutine(ScaricaAnteprimaTextureRoutine(urlFile, imgTr));
            }
        }

        Button pulsanteFisico = item.GetComponent<Button>();
        if (pulsanteFisico != null)
        {
            pulsanteFisico.onClick.AddListener(() => OnMediaElementSelected(urlFile, tipo));
        }
    }

    private Transform FindChildRecursive(Transform parent, string childName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == childName) return child;
            Transform trovato = FindChildRecursive(child, childName);
            if (trovato != null) return trovato;
        }
        return null;
    }

    private void ApplicaTextureAComponente(Transform target, Texture2D tex)
    {
        if (target == null || tex == null) return;

        RawImage raw = target.GetComponent<RawImage>();
        if (raw != null)
        {
            raw.texture = tex;
            raw.color = Color.white;
            return;
        }

        Image img = target.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            img.color = Color.white;
        }
    }

    private IEnumerator ScaricaAnteprimaTextureRoutine(string url, Transform targetTransform)
    {
        if (string.IsNullOrEmpty(url) || targetTransform == null) yield break;

        using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(url))
        {
            request.timeout = 5;
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Texture2D textureScaricata = DownloadHandlerTexture.GetContent(request);
                textureScaricata.wrapMode = TextureWrapMode.Clamp;
                ApplicaTextureAComponente(targetTransform, textureScaricata);
                Debug.Log($"[VRMediaBrowserController] Anteprima visiva agganciata correttamente per URL: {url}");
            }
            else
            {
                Debug.LogError($"[VRMediaBrowserController] Download fallito anteprima: {request.error}");
                ApplicaTextureAComponente(targetTransform, placeholderFallbackImageIcon);
            }
        }
    }

    private void OnMediaElementSelected(string url, TipoMedia tipo)
    {
        Debug.Log($"=== [VRMediaBrowserController] Input Utente: {url} | Tipo: {tipo} ===");

        switch (tipo)
        {
            case TipoMedia.Immagine360:
                if (environmentTransitionManager != null)
                    environmentTransitionManager.TransitionToEnvironment(url, false, false, null);
                break;

            case TipoMedia.Immagine180:
                if (environmentTransitionManager != null)
                    environmentTransitionManager.TransitionToEnvironment(url, true, false, null);
                break;

            case TipoMedia.Video360:
                if (environmentTransitionManager != null && videoPanelManager != null)
                {
                    environmentTransitionManager.TransitionToEnvironment(null, false, true, () => 
                    {
                        if (environmentTransitionManager.sphereRenderer != null && environmentTransitionManager.materiale360Standard != null)
                        {
                            environmentTransitionManager.sphereRenderer.material = environmentTransitionManager.materiale360Standard;
                            environmentTransitionManager.sphereRenderer.material.mainTexture = videoPanelManager.ambienteVideo360RenderTexture;
                            
                            // Forzatura esplicita su canale grafico _BaseMap di URP per rendere visibile il flusso video
                            if (environmentTransitionManager.sphereRenderer.material.HasProperty("_BaseMap"))
                            {
                                environmentTransitionManager.sphereRenderer.material.SetTexture("_BaseMap", videoPanelManager.ambienteVideo360RenderTexture);
                            }
                            if (environmentTransitionManager.sphereRenderer.material.HasProperty("_StereoMode"))
                            {
                                environmentTransitionManager.sphereRenderer.material.SetFloat("_StereoMode", 1.0f);
                            }
                        }
                        videoPanelManager.SwitchAmbientVideo360(url);
                    });
                }
                break;
        }
    }

    private void SvuotaContainerBrowser()
    {
        if (containerScorrevole == null) return;
        foreach (Transform child in containerScorrevole) Destroy(child.gameObject);
    }

    private enum TipoMedia { Immagine360, Immagine180, Video360 }
}