using UnityEngine;
using System.Collections.Generic;
using System.Threading.Tasks;
using GLTFast; 
using Oculus.Interaction;
using Oculus.Interaction.HandGrab; // FIX CS0246: Namespace tassativo per HandGrabInteractable

public class ModelSpawnManager : MonoBehaviour
{
    [Header("Riferimenti Spaziali")]
    public Transform centroTavolino;
    
    [Header("Prefabs")]
    public GameObject prefabSnapZone;
    public GameObject prefabContenitoreModello;
    public GameObject prefabPlaceholderCaricamento;

    [Header("Impostazioni di Layout")]
    public float spaziaturaTraModelli = 0.35f;
    public float dimensioneTargetModello = 0.25f;

    [Header("Fail-Safe e Animazione UX")]
    [Tooltip("Tempo massimo di attesa download GLB prima dell'abort automatico.")]
    public int networkTimeoutSeconds = 15;
    [Tooltip("Durata dell'animazione di comparsa progressiva (Lerp).")]
    public float durataComparsaMorbida = 0.4f;

    private List<GameObject> oggettiCreati = new List<GameObject>();
    private int currentSpawnSession = 0;

    private void Awake()
    {
        if (centroTavolino == null) Debug.LogError("[ModelSpawnManager] ERRORE CRITICO: Assegna il Transform del Tavolino!");
        if (prefabSnapZone == null) Debug.LogError("[ModelSpawnManager] ERRORE CRITICO: Assegna il Prefab Snap Zone!");
        if (prefabContenitoreModello == null) Debug.LogError("[ModelSpawnManager] ERRORE CRITICO: Assegna il Prefab Contenitore!");
    }

    public void GeneraLayoutModelli(List<string> urlModelli3D)
    {
        currentSpawnSession++;
        Debug.Log($"[ModelSpawnManager] Nuova sessione di spawn #{currentSpawnSession}. Richiesti {urlModelli3D?.Count ?? 0} modelli.");
        PulisciTavolino(false);

        if (centroTavolino == null || prefabSnapZone == null || prefabContenitoreModello == null) return;
        if (urlModelli3D == null || urlModelli3D.Count == 0) return;

        float offsetIniziale = -((urlModelli3D.Count - 1) * spaziaturaTraModelli) / 2f;

        for (int i = 0; i < urlModelli3D.Count; i++)
        {
            Vector3 posizioneBase = centroTavolino.position + (centroTavolino.right * (offsetIniziale + (i * spaziaturaTraModelli)));
            posizioneBase.y += (centroTavolino.localScale.y / 2f) + 0.01f;

            GameObject nuovaSnapZone = Instantiate(prefabSnapZone, posizioneBase, prefabSnapZone.transform.rotation, centroTavolino);
            nuovaSnapZone.name = $"SnapZone_Modello_{i}";
            oggettiCreati.Add(nuovaSnapZone);

            _ = ScaricaEdIstanziaModelloAsync(urlModelli3D[i], posizioneBase, nuovaSnapZone.transform, currentSpawnSession, i);
        }
    }

    private async Task ScaricaEdIstanziaModelloAsync(string url, Vector3 posizioneBase, Transform snapZoneTarget, int sessione, int indexModello)
    {
        if (string.IsNullOrWhiteSpace(url)) return;

        Vector3 posizioneBolla = posizioneBase + new Vector3(0, 0.20f, 0);
        GameObject placeholder = null;
        
        if (prefabPlaceholderCaricamento != null)
        {
            placeholder = Instantiate(prefabPlaceholderCaricamento, posizioneBolla, Quaternion.identity, snapZoneTarget);
            oggettiCreati.Add(placeholder);
        }

        var gltf = new GltfImport();
        float tempoInizioDownload = Time.unscaledTime;
        Task<bool> downloadTask = gltf.Load(url);

        while (!downloadTask.IsCompleted)
        {
            if (Time.unscaledTime - tempoInizioDownload > networkTimeoutSeconds)
            {
                Debug.LogError($"[ModelSpawnManager] TIMEOUT di rete per modello [{indexModello}].");
                RimozionePlaceholderDiSicurezza(placeholder);
                return;
            }
            await Task.Yield(); 
        }

        bool success = false;
        try { success = downloadTask.Result; }
        catch (System.Exception e) { Debug.LogError($"[ModelSpawnManager] Eccezione hardware parsing [{indexModello}]: {e.Message}"); }

        if (sessione != currentSpawnSession)
        {
            RimozionePlaceholderDiSicurezza(placeholder);
            return;
        }

        RimozionePlaceholderDiSicurezza(placeholder);
        if (!success) return;

        // PROTEZIONE MATRIX: Il root viene istanziato e mantenuto RIGIDAMENTE a scala (1,1,1) per evitare il collasso dell'SDK
        GameObject contenitore = Instantiate(prefabContenitoreModello, posizioneBolla, Quaternion.identity);
        contenitore.name = $"Contenitore_Modello_{indexModello}";
        contenitore.transform.localScale = Vector3.one; 
        oggettiCreati.Add(contenitore);

        Rigidbody rb = contenitore.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
        
        GameObject meshPivot = new GameObject("MeshPivot");
        meshPivot.transform.SetParent(contenitore.transform, false);
        meshPivot.transform.localPosition = Vector3.zero;
        meshPivot.transform.localRotation = Quaternion.identity;

        try
        {
            await gltf.InstantiateMainSceneAsync(meshPivot.transform);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ModelSpawnManager] Fallimento istanziazione mesh [{indexModello}]: {e.Message}");
            Destroy(contenitore);
            return;
        }

        // Standardizzazione geometrica: ricava il fattore di scala corretto operando solo dentro il pivot
        float scaleFactorCalcolato = StandardizzaModelloEDeterminaScala(contenitore, meshPivot, indexModello);

        // RESET REFRESH HARDWARE INTERACTABLES: Forza la reinizializzazione di Meta SDK sulle reali dimensioni fisiche finali
        GrabInteractable grabInt = contenitore.GetComponent<GrabInteractable>();
        HandGrabInteractable handGrabInt = contenitore.GetComponent<HandGrabInteractable>();
        Grabbable grabComponent = contenitore.GetComponent<Grabbable>();

        if (grabInt != null) grabInt.enabled = false;
        if (handGrabInt != null) handGrabInt.enabled = false;
        if (grabComponent != null) grabComponent.enabled = false;

        Physics.SyncTransforms();

        if (grabComponent != null) grabComponent.enabled = true;
        if (grabInt != null) grabInt.enabled = true;
        if (handGrabInt != null) handGrabInt.enabled = true;

        // Configurazione dell'ancoraggio bolla
        ModelBubbleAnchor bubbleScript = contenitore.GetComponent<ModelBubbleAnchor>();
        if (bubbleScript == null) bubbleScript = contenitore.AddComponent<ModelBubbleAnchor>();
        bubbleScript.InizializzaBolla(posizioneBolla, Quaternion.identity, Vector3.one);

        // L'animazione di scala viene applicata in sicurezza unicamente alla mesh interna, preservando i componenti Meta SDK
        meshPivot.transform.localScale = Vector3.zero;
        StartCoroutine(MorbidaComparsaMeshPivotRoutine(meshPivot, scaleFactorCalcolato, indexModello));
    }

    private float StandardizzaModelloEDeterminaScala(GameObject contenitore, GameObject meshPivot, int indexModello)
    {
        Renderer[] renderers = meshPivot.GetComponentsInChildren<Renderer>(false);
        if (renderers.Length == 0) return 1f;

        Bounds bounds = new Bounds();
        bool boundsInizializzati = false;

        foreach (var r in renderers)
        {
            if (r == null || r.bounds.size.sqrMagnitude < 0.0001f) continue; 
            if (!boundsInizializzati) { bounds = r.bounds; boundsInizializzati = true; }
            else bounds.Encapsulate(r.bounds);
        }

        if (!boundsInizializzati) bounds = renderers[0].bounds;

        // Centratura locale
        Vector3 centroMassaMondiale = bounds.center;
        Vector3 offsetLocaleAlPivot = meshPivot.transform.InverseTransformPoint(centroMassaMondiale);

        List<Transform> figliMesh = new List<Transform>();
        for (int i = 0; i < meshPivot.transform.childCount; i++) figliMesh.Add(meshPivot.transform.GetChild(i));
        foreach (Transform t in figliMesh) t.localPosition -= offsetLocaleAlPivot;

        // Ricalcolo post-centratura
        boundsInizializzati = false;
        foreach (var r in renderers)
        {
            if (r == null || r.bounds.size.sqrMagnitude < 0.0001f) continue;
            if (!boundsInizializzati) { bounds = r.bounds; boundsInizializzati = true; }
            else bounds.Encapsulate(r.bounds);
        }

        float scaleFactor = 1f;
        float maxDim = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (maxDim > 0)
        {
            scaleFactor = dimensioneTargetModello / maxDim;
        }

        // Calcolo predittivo della dimensione finale del BoxCollider sul root stabile
        Bounds boundsFinaliMondiali = new Bounds();
        bool initFinale = false;
        foreach (var r in renderers)
        {
            if (r == null || r.bounds.size.sqrMagnitude < 0.0001f) continue;
            
            Bounds bScalato = r.bounds;
            Vector3 centroLocale = meshPivot.transform.InverseTransformPoint(bScalato.center);
            Vector3 centroScalato = meshPivot.transform.TransformPoint(centroLocale * scaleFactor);
            bScalato.center = centroScalato;
            bScalato.size *= scaleFactor;

            if (!initFinale) { boundsFinaliMondiali = bScalato; initFinale = true; }
            else boundsFinaliMondiali.Encapsulate(bScalato);
        }

        BoxCollider col = contenitore.GetComponent<BoxCollider>();
        if (col != null)
        {
            col.center = contenitore.transform.InverseTransformPoint(boundsFinaliMondiali.center);
            col.size = boundsFinaliMondiali.size; 
            Debug.Log($"[ModelSpawnManager] Modello [{indexModello}] - BoxCollider configurato stabilmente. Size: {col.size}");
        }

        return scaleFactor;
    }

    private System.Collections.IEnumerator MorbidaComparsaMeshPivotRoutine(GameObject meshPivot, float targetScaleFactor, int indexModello)
    {
        float elapsed = 0f;
        Vector3 targetScale = new Vector3(targetScaleFactor, targetScaleFactor, targetScaleFactor);

        while (elapsed < durataComparsaMorbida)
        {
            if (meshPivot == null) yield break;
            elapsed += Time.deltaTime;
            float t = elapsed / durataComparsaMorbida;
            t = t * t * (3f - 2f * t); 
            
            meshPivot.transform.localScale = Vector3.Lerp(Vector3.zero, targetScale, t);
            yield return null;
        }

        if (meshPivot != null) meshPivot.transform.localScale = targetScale;
        Debug.Log($"[ModelSpawnManager] Modello [{indexModello}] pronto all'interazione fisica. Root a scala nativa.");
    }

    private void RimozionePlaceholderDiSicurezza(GameObject placeholder)
    {
        if (placeholder != null)
        {
            oggettiCreati.Remove(placeholder);
            Destroy(placeholder);
        }
    }

    public void PulisciTavolino()
    {
        PulisciTavolino(true);
    }

    private void PulisciTavolino(bool invalidatePendingLoads)
    {
        if (invalidatePendingLoads) currentSpawnSession++;

        if (oggettiCreati.Count > 0)
        {
            int puliti = 0;
            foreach (var obj in oggettiCreati)
            {
                if (obj != null)
                {
                    Destroy(obj);
                    puliti++;
                }
            }
            oggettiCreati.Clear();
            Debug.Log($"[ModelSpawnManager] Tavolino svuorato da {puliti} elementi.");
        }
    }
}