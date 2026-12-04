using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class EnvironmentTransitionManager : MonoBehaviour
{
    [Header("Componenti Meta")]
    public OVRScreenFade screenFader;

    [Header("Sfera di Proiezione 360")]
    [Tooltip("Il MeshRenderer della sfera poligonale che avvolge l'utente")]
    public MeshRenderer sphereRenderer;

    [Header("Materiali Personalizzati")]
    [Tooltip("Materiale standard per gli ambienti equirettangolari a 360 gradi")]
    public Material materiale360Standard;
    [Tooltip("Materiale custom dotato dello shader Custom/URPPanorama180Blended")]
    public Material materiale180Blended;

    [Header("Impostazioni Transizione")]
    public float fadeDuration = 0.5f;
    public int textureRequestTimeoutSeconds = 10;

    [Header("Texture di Fallback (Ambiente Neutro)")]
    [Tooltip("La texture 360 di base da usare a inizio gioco (Stato Default) o come fallback se mancano i media")]
    public Texture2D default360Texture;

    private Coroutine activeTransitionCoroutine;
    private Coroutine activeFadeCoroutine; 

    private void Start()
    {
        if (screenFader == null)
        {
            screenFader = FindFirstObjectByType<OVRScreenFade>();
        }

        if (sphereRenderer == null)
        {
            Debug.LogError("[EnvironmentTransitionManager] ERRORE CRITICO: Manca il riferimento al MeshRenderer della Sfera 360!");
        }
    }

    public void TransitionToEnvironment(string textureUrl, Action onScreenBlack = null)
    {
        TransitionToEnvironment(textureUrl, false, false, onScreenBlack);
    }

    public void TransitionToEnvironment(string textureUrl, bool is180, bool isVideo360, Action onScreenBlack = null)
    {
        Debug.Log($"[EnvironmentTransitionManager] Richiesta transizione d'ambiente. URL: {textureUrl} | Is180: {is180} | IsVideo360: {isVideo360}");
        
        if (activeTransitionCoroutine != null) StopCoroutine(activeTransitionCoroutine);
        if (activeFadeCoroutine != null) StopCoroutine(activeFadeCoroutine);

        activeTransitionCoroutine = StartCoroutine(LoadAndApplyEnvironmentRoutine(textureUrl, is180, isVideo360, onScreenBlack));
    }

    public void ResetToDefaultEnvironment()
    {
        Debug.Log("[EnvironmentTransitionManager] Ripristino ambiente neutro globale.");
        if (activeTransitionCoroutine != null) StopCoroutine(activeTransitionCoroutine);
        if (activeFadeCoroutine != null) StopCoroutine(activeFadeCoroutine);
        
        activeTransitionCoroutine = StartCoroutine(ApplyEnvironmentWithFade(default360Texture, false, false, null));
    }

    private IEnumerator LoadAndApplyEnvironmentRoutine(string url, bool is180, bool isVideo360, Action onScreenBlack)
    {
        if (isVideo360)
        {
            activeFadeCoroutine = StartCoroutine(ApplyEnvironmentWithFade(null, false, true, onScreenBlack));
            yield return activeFadeCoroutine;
            yield break;
        }

        if (string.IsNullOrEmpty(url))
        {
            activeFadeCoroutine = StartCoroutine(ApplyEnvironmentWithFade(default360Texture, false, false, onScreenBlack));
            yield return activeFadeCoroutine;
            yield break;
        }

        using (UnityWebRequest webRequest = UnityWebRequestTexture.GetTexture(url))
        {
            webRequest.timeout = textureRequestTimeoutSeconds;
            yield return webRequest.SendWebRequest();

            if (webRequest.result == UnityWebRequest.Result.ConnectionError || 
                webRequest.result == UnityWebRequest.Result.ProtocolError)
            {
                Debug.LogError($"[EnvironmentTransitionManager] Errore HTTP: {webRequest.error}. Fallback su texture neutra.");
                activeFadeCoroutine = StartCoroutine(ApplyEnvironmentWithFade(default360Texture, false, false, onScreenBlack));
            }
            else
            {
                Texture2D downloadedTexture = DownloadHandlerTexture.GetContent(webRequest);
                
                // Configurazione adattiva anti-taglio poligonale
                downloadedTexture.wrapMode = is180 ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; 
                downloadedTexture.filterMode = FilterMode.Bilinear;
                downloadedTexture.Apply(false); 
                
                Debug.Log($"[EnvironmentTransitionManager] Patch Seam Line hardware applicata. WrapMode: {(is180 ? "Clamp" : "Repeat Seamless")}");

                activeFadeCoroutine = StartCoroutine(ApplyEnvironmentWithFade(downloadedTexture, is180, false, onScreenBlack));
            }
            
            yield return activeFadeCoroutine;
        }
    }

    private IEnumerator ApplyEnvironmentWithFade(Texture2D newTexture, bool is180, bool isVideo360, Action onScreenBlack)
    {
        if (screenFader != null)
        {
            screenFader.fadeTime = fadeDuration;
            screenFader.FadeOut();
            yield return new WaitForSeconds(fadeDuration);
        }

        if (sphereRenderer != null)
        {
            if (isVideo360)
            {
                sphereRenderer.material = materiale360Standard;
                if (sphereRenderer.material.HasProperty("_StereoMode"))
                {
                    sphereRenderer.material.SetFloat("_StereoMode", 1.0f); // Attiva la scomposizione SBS 3D per il video
                }
                sphereRenderer.material.mainTexture = Texture2D.blackTexture; 
                Debug.Log("[EnvironmentTransitionManager] Inizializzato materiale standard 360 impostato su SBS Stereo.");
            }
            else if (is180 && materiale180Blended != null)
            {
                sphereRenderer.material = materiale180Blended;
                if (newTexture != null) 
                {
                    sphereRenderer.material.mainTexture = newTexture;

                    if (sphereRenderer.material.HasProperty("_BaseMap"))
                        sphereRenderer.material.SetTexture("_BaseMap", newTexture);

                    if (sphereRenderer.material.HasProperty("_MainTex"))
                    {
                        sphereRenderer.material.SetTextureScale("_MainTex", new Vector2(2.0f, 3.6f));
                        sphereRenderer.material.SetTextureOffset("_MainTex", new Vector2(0.0f, 1.3f));
                    }
                    
                    if (sphereRenderer.material.HasProperty("_HorizontalFOV")) sphereRenderer.material.SetFloat("_HorizontalFOV", 180f);
                    if (sphereRenderer.material.HasProperty("_VFOV")) sphereRenderer.material.SetFloat("_VFOV", 50f);
                }
                Debug.Log("[EnvironmentTransitionManager] Configurato materiale Panoramico 180° Blended (Anti-Stretching applicato).");
            }
            else if (materiale360Standard != null)
            {
                sphereRenderer.material = materiale360Standard;
                if (sphereRenderer.material.HasProperty("_StereoMode"))
                {
                    sphereRenderer.material.SetFloat("_StereoMode", 0.0f); // Forza la modalità Mono completa per rimuovere la linea di giunzione
                }

                if (newTexture != null) 
                {
                    sphereRenderer.material.mainTexture = newTexture;
                    if (sphereRenderer.material.HasProperty("_BaseMap"))
                        sphereRenderer.material.SetTexture("_BaseMap", newTexture);

                    if (sphereRenderer.material.HasProperty("_MainTex"))
                    {
                        sphereRenderer.material.SetTextureScale("_MainTex", Vector2.one);
                        sphereRenderer.material.SetTextureOffset("_MainTex", Vector2.zero);
                    }
                }
                Debug.Log("[EnvironmentTransitionManager] Configurato materiale 360° Standard Equirettangolare forzato su MONO (No Cut Seam).");
            }
        }

        if (onScreenBlack != null)
        {
            onScreenBlack.Invoke();
        }

        yield return new WaitForSeconds(0.15f); 

        if (screenFader != null)
        {
            screenFader.FadeIn();
        }
    }
}