using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Networking;

public class VideoPanelManager : MonoBehaviour
{
    [Header("Componenti UI (RawImage e Testi)")]
    public RawImage mediaDisplay;
    public TextMeshProUGUI testoTitolo;
    public TextMeshProUGUI testoNotizia; 
    public TextMeshProUGUI testoLatitudine;
    public TextMeshProUGUI testoLongitudine;
    public TextMeshProUGUI testoIndirizzo;
    public GameObject pannelloGeografia;
    
    [Tooltip("Riferimento al gestore dello scroll del testo per resettarlo al cambio notizia")]
    public NewsTextScrollManager textScrollManager;

    [Header("Componenti Multimediali nativi")]
    public VideoPlayer videoPlayer;
    [Tooltip("L'AudioSource posizionato sullo Schermo Centrale per la voce spazializzata")]
    public AudioSource narrationAudioSource; 

    [Header("Integrazione Sfondo Immersivo")]
    [Tooltip("La RenderTexture usata per proiettare il flusso video sulla sfera globale")]
    public RenderTexture ambienteVideo360RenderTexture;

    [Header("Impostazioni Ottimizzazione VRAM Schermo 2D")]
    public int videoLarghezza = 1920;
    public int videoAltezza = 1080;

    [Header("Impostazioni Throttling Scrubbing")]
    private const float SEEK_THROTTLE_INTERVAL = 0.1f;
    private float lastScrubSeekTime = -999f;
    private RenderTexture videoRenderTexture;
    
    private VideoPlayer ambientVideoPlayer;
    private Coroutine ambientVideo360Coroutine;

    [Header("Impostazioni Playlist")]
    public float tempoMostraImmagine = 3.0f;
    public float durataDissolvenza = 0.5f;

    public event System.Action<float> OnAudioDurationLoaded;

    private float globalNewsTime = 0f;
    private float totalNewsDuration = 0f;
    private bool isNewsPlaying = false;

    public bool HasActivePlayback => currentPlaylist != null && currentPlaylist.Count > 0 || isNewsPlaying;
    public bool HasScrubbableContent => totalNewsDuration > 0f;
    public bool IsPlaybackPaused => !isNewsPlaying;
    public bool IsAudioMuted => narrationAudioSource != null && narrationAudioSource.mute;
    public float CurrentTimelineDuration => totalNewsDuration;
    public float CurrentTimelineTime => globalNewsTime;

    private struct MediaItem
    {
        public string Url;
        public bool IsVideo;
    }

    private List<MediaItem> currentPlaylist = new List<MediaItem>();
    private Coroutine playlistCoroutine;
    private Coroutine ttsCoroutine;
    private bool isVideoPlayingFinished = false;
    private bool isScrubbing = false;

    private void Awake()
    {
        Debug.Log("[VideoPanelManager] Awake: Inizializzazione componenti in corso...");
        if (videoPlayer == null) videoPlayer = GetComponent<VideoPlayer>();
        if (narrationAudioSource == null) narrationAudioSource = GetComponent<AudioSource>();
        
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached += OnVideoFinished;
        }

        GameObject ambientVPObj = new GameObject("AmbientVideoPlayer_Independent");
        ambientVPObj.transform.SetParent(this.transform);
        ambientVideoPlayer = ambientVPObj.AddComponent<VideoPlayer>();
        ambientVideoPlayer.playOnAwake = false;
        ambientVideoPlayer.renderMode = VideoRenderMode.RenderTexture;

        ResetPanel();
    }

    private void OnDestroy()
    {
        if (videoPlayer != null) videoPlayer.loopPointReached -= OnVideoFinished;
    }

    private void Update()
    {
        if (isNewsPlaying && !isScrubbing)
        {
            globalNewsTime += Time.deltaTime;

            if (globalNewsTime >= totalNewsDuration)
            {
                globalNewsTime = totalNewsDuration;
                isNewsPlaying = false;
                
                Debug.Log($"[VideoPanelManager] Update: Fine riproduzione globale raggiunta ({totalNewsDuration}s).");
                if (videoPlayer != null && videoPlayer.enabled) videoPlayer.Pause();
                if (narrationAudioSource != null) narrationAudioSource.Stop();
            }
        }
    }

    public void ResetPanel()
    {
        Debug.Log("[VideoPanelManager] ResetPanel: Pulizia completa del pannello video e della UI.");
        StopPlaylist();
        StopTTS();
        
        isNewsPlaying = false;
        globalNewsTime = 0f;
        totalNewsDuration = 0f;

        if (mediaDisplay != null)
        {
            mediaDisplay.texture = null;
            mediaDisplay.color = Color.black;
        }

        if (testoTitolo != null) testoTitolo.text = "";
        if (testoNotizia != null) testoNotizia.text = "";
        if (pannelloGeografia != null) pannelloGeografia.SetActive(false);
    }

    public void StopPlaylist()
    {
        Debug.Log("[VideoPanelManager] StopPlaylist: Spegnimento flussi video (2D + 360 Ambientale).");

        if (ambientVideo360Coroutine != null)
        {
            StopCoroutine(ambientVideo360Coroutine);
            ambientVideo360Coroutine = null;
        }

        if (ambientVideoPlayer != null && ambientVideoPlayer.isPlaying)
        {
            ambientVideoPlayer.Stop();
        }

        if (playlistCoroutine != null)
        {
            StopCoroutine(playlistCoroutine);
            playlistCoroutine = null;
        }

        if (videoPlayer != null && videoPlayer.isPlaying)
        {
            videoPlayer.Stop();
        }

        if (videoRenderTexture != null)
        {
            if (videoPlayer != null) videoPlayer.targetTexture = null;
            if (mediaDisplay != null) mediaDisplay.texture = null;
            videoRenderTexture.Release();
            Destroy(videoRenderTexture);
            videoRenderTexture = null;
        }
    }

    public void StopTTS()
    {
        if (ttsCoroutine != null)
        {
            StopCoroutine(ttsCoroutine);
            ttsCoroutine = null;
        }

        if (narrationAudioSource != null && narrationAudioSource.isPlaying)
        {
            narrationAudioSource.Stop();
        }
    }

    public void UpdateTextData(TestualiModel testuali)
    {
        if (testuali == null) return;

        if (testoTitolo != null) testoTitolo.text = testuali.Titolo;
        if (testoNotizia != null) 
        {
            testoNotizia.text = testuali.TestoNotizia;
            if (textScrollManager != null) textScrollManager.ResetScrollPositionToTop();
        }

        if (testuali.Geografia != null && pannelloGeografia != null)
        {
            pannelloGeografia.SetActive(true);
            if (testoLatitudine != null) testoLatitudine.text = $"Lat: {testuali.Geografia.Latitudine}";
            if (testoLongitudine != null) testoLongitudine.text = $"Lon: {testuali.Geografia.Longitudine}";
            if (testoIndirizzo != null) testoIndirizzo.text = testuali.Geografia.Indirizzo;
        }
        else if (pannelloGeografia != null)
        {
            pannelloGeografia.SetActive(false);
        }
    }

    public void StartMediaPlaylist(List<string> videoUrls, List<string> imageUrls, string audioTtsUrl, float durataNotizia = 0f, string video360Url = null, string panorama180Url = null)
    {
        StopPlaylist();
        StopTTS();
        currentPlaylist.Clear();

        totalNewsDuration = durataNotizia > 0f ? durataNotizia : 60f;
        globalNewsTime = 0f;
        isNewsPlaying = true;

        if (!string.IsNullOrEmpty(audioTtsUrl))
        {
            ttsCoroutine = StartCoroutine(PlayTTSRoutine(audioTtsUrl));
        }

        if (!string.IsNullOrEmpty(video360Url))
        {
            ambientVideo360Coroutine = StartCoroutine(PlayIndependentVideo360Routine(video360Url));
        }
        else
        {
            if (videoUrls != null)
            {
                foreach (var url in videoUrls) currentPlaylist.Add(new MediaItem { Url = url, IsVideo = true });
            }
            if (imageUrls != null)
            {
                foreach (var url in imageUrls) currentPlaylist.Add(new MediaItem { Url = url, IsVideo = false });
            }

            if (currentPlaylist.Count > 0)
            {
                playlistCoroutine = StartCoroutine(PlaylistLoopRoutine());
            }
            else
            {
                if (mediaDisplay != null) mediaDisplay.color = Color.black;
            }
        }
    }

    private IEnumerator PlayTTSRoutine(string url)
    {
        using (UnityWebRequest webRequest = UnityWebRequestMultimedia.GetAudioClip(url, AudioType.MPEG))
        {
            yield return webRequest.SendWebRequest();

            if (webRequest.result == UnityWebRequest.Result.Success)
            {
                AudioClip clipTTS = DownloadHandlerAudioClip.GetContent(webRequest);
                if (narrationAudioSource != null && clipTTS != null)
                {
                    totalNewsDuration = clipTTS.length;
                    OnAudioDurationLoaded?.Invoke(totalNewsDuration);

                    narrationAudioSource.clip = clipTTS;
                    if (!isScrubbing && isNewsPlaying) narrationAudioSource.Play();
                }
            }
        }
    }

    public void CalcolaScrubbingCadenzato(float targetTime)
    {
        globalNewsTime = targetTime;
        float tempoTrascorsodallUltimoSeek = Time.unscaledTime - lastScrubSeekTime;

        if (tempoTrascorsodallUltimoSeek >= SEEK_THROTTLE_INTERVAL)
        {
            lastScrubSeekTime = Time.unscaledTime;

            if (videoPlayer != null && videoPlayer.isActiveAndEnabled && videoPlayer.isPrepared)
            {
                float videoDuration = (float)videoPlayer.length;
                float clampedTime = Mathf.Clamp(targetTime % videoDuration, 0f, videoDuration);
                videoPlayer.time = clampedTime;
            }
        }
    }

    public void SbloccaERilasciaScrubbing(float finalTime)
    {
        globalNewsTime = finalTime;
        
        if (narrationAudioSource != null && narrationAudioSource.clip != null)
        {
            narrationAudioSource.time = Mathf.Clamp(finalTime, 0f, narrationAudioSource.clip.length);
        }

        if (videoPlayer != null && videoPlayer.isActiveAndEnabled && videoPlayer.isPrepared)
        {
            float videoDuration = (float)videoPlayer.length;
            float clampedTime = Mathf.Clamp(finalTime % videoDuration, 0f, videoDuration);

            videoPlayer.time = clampedTime;
            lastScrubSeekTime = Time.unscaledTime; 

            if (isNewsPlaying)
            {
                videoPlayer.Play();
                if (narrationAudioSource != null && !IsAudioMuted) narrationAudioSource.Play();
            }
        }
    }

    public void PlayMedia()
    {
        if (!HasScrubbableContent || isNewsPlaying) return;
        isNewsPlaying = true;
        if (videoPlayer != null && videoPlayer.enabled) videoPlayer.Play();
        if (narrationAudioSource != null && narrationAudioSource.clip != null && !IsAudioMuted) narrationAudioSource.Play();
    }

    public void PauseMedia()
    {
        if (!HasScrubbableContent || !isNewsPlaying) return;
        isNewsPlaying = false;
        if (videoPlayer != null && videoPlayer.enabled) videoPlayer.Pause();
        if (narrationAudioSource != null && narrationAudioSource.isPlaying) narrationAudioSource.Pause();
    }

    public void MuteAudio() { if (narrationAudioSource != null) narrationAudioSource.mute = true; }
    public void UnmuteAudio() { if (narrationAudioSource != null) narrationAudioSource.mute = false; }
    public void TogglePlaybackPause() { if (isNewsPlaying) PauseMedia(); else PlayMedia(); }

    public void ToggleAudioMute()
    {
        if (narrationAudioSource != null) narrationAudioSource.mute = !narrationAudioSource.mute;
    }

    public bool SeekRelative(float seconds)
    {
        if (!HasScrubbableContent) return false;
        SeekTimeline(globalNewsTime + seconds);
        return true;
    }

    public void BeginScrub()
    {
        isScrubbing = true;
        if (videoPlayer != null && videoPlayer.enabled) videoPlayer.Pause();
        if (narrationAudioSource != null && narrationAudioSource.isPlaying) narrationAudioSource.Pause();
    }

    public void SeekTimeline(float targetTime)
    {
        if (!HasScrubbableContent) return;

        globalNewsTime = Mathf.Clamp(targetTime, 0f, totalNewsDuration);
        
        if (narrationAudioSource != null && narrationAudioSource.clip != null)
        {
            narrationAudioSource.time = Mathf.Clamp(globalNewsTime, 0f, narrationAudioSource.clip.length);
        }

        if (videoPlayer != null && videoPlayer.enabled && videoPlayer.isPrepared)
        {
            videoPlayer.time = Mathf.Clamp(globalNewsTime % (float)videoPlayer.length, 0f, (float)videoPlayer.length);
        }
    }

    public void EndScrub()
    {
        isScrubbing = false;
        if (narrationAudioSource != null && narrationAudioSource.clip != null)
        {
            narrationAudioSource.time = Mathf.Clamp(globalNewsTime, 0f, narrationAudioSource.clip.length);
        }

        if (isNewsPlaying)
        {
            if (videoPlayer != null && videoPlayer.enabled) videoPlayer.Play();
            if (narrationAudioSource != null && narrationAudioSource.clip != null && !IsAudioMuted) narrationAudioSource.Play();
        }
    }

    public void ShowStatusMessage(string message, float duration = 2.0f)
    {
        Debug.Log($"[STATUS MESSAGE VUI]: {message}");
    }

    private IEnumerator PlaylistLoopRoutine()
    {
        int currentIndex = 0;
        while (true)
        {
            if (currentPlaylist.Count == 0) yield break;

            MediaItem item = currentPlaylist[currentIndex];
            yield return StartCoroutine(FadeScreen(Color.black, durataDissolvenza));
            if (mediaDisplay != null) mediaDisplay.texture = null;

            if (item.IsVideo)
            {
                if (videoPlayer != null) videoPlayer.enabled = true;
                yield return StartCoroutine(PlayVideoRoutine(item.Url));
            }
            else
            {
                if (videoPlayer != null) videoPlayer.enabled = false;
                yield return StartCoroutine(ShowImageRoutine(item.Url));
            }

            currentIndex = (currentIndex + 1) % currentPlaylist.Count;
        }
    }

    private IEnumerator PlayVideoRoutine(string url)
    {
        if (videoPlayer == null || mediaDisplay == null) yield break;

        videoPlayer.enabled = true;
        if (videoRenderTexture == null)
        {
            videoRenderTexture = new RenderTexture(videoLarghezza, videoAltezza, 24);
            videoRenderTexture.Create();
        }

        videoPlayer.targetTexture = videoRenderTexture;
        mediaDisplay.texture = videoRenderTexture;
        if (mediaDisplay != null) mediaDisplay.color = Color.white;
        
        videoPlayer.url = url;
        videoPlayer.Prepare();

        while (!videoPlayer.isPrepared) yield return null;

        videoPlayer.time = Mathf.Clamp(globalNewsTime % (float)videoPlayer.length, 0f, (float)videoPlayer.length);

        if (!isScrubbing && isNewsPlaying) videoPlayer.Play();
        else videoPlayer.Pause();

        yield return StartCoroutine(FadeScreen(Color.white, durataDissolvenza));

        isVideoPlayingFinished = false;
        while (!isVideoPlayingFinished) 
        {
            if (!isScrubbing)
            {
                if (!isNewsPlaying && videoPlayer.isPlaying) videoPlayer.Pause();
                else if (isNewsPlaying && !videoPlayer.isPlaying) videoPlayer.Play();
            }
            yield return null;
        }
    }

    private IEnumerator ShowImageRoutine(string url)
    {
        if (videoPlayer == null || mediaDisplay == null) yield break;

        videoPlayer.Stop();
        videoPlayer.targetTexture = null;
        mediaDisplay.texture = null;
        videoPlayer.enabled = false;
        if (mediaDisplay != null) mediaDisplay.color = Color.white;

        using (UnityWebRequest webRequest = UnityWebRequestTexture.GetTexture(url))
        {
            yield return webRequest.SendWebRequest();

            if (webRequest.result == UnityWebRequest.Result.Success)
            {
                Texture2D texture = DownloadHandlerTexture.GetContent(webRequest);
                mediaDisplay.texture = texture;
                yield return StartCoroutine(FadeScreen(Color.white, durataDissolvenza));
                yield return new WaitForSeconds(tempoMostraImmagine);
            }
            else
            {
                yield return new WaitForSeconds(1.0f);
            }
        }
    }

    private void OnVideoFinished(VideoPlayer vp)
    {
        if (vp == videoPlayer) isVideoPlayingFinished = true;
    }

    private IEnumerator FadeScreen(Color targetColor, float duration)
    {
        if (mediaDisplay == null) yield break;
        Color startColor = mediaDisplay.color;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            mediaDisplay.color = Color.Lerp(startColor, targetColor, elapsed / duration);
            yield return null;
        }
        mediaDisplay.color = targetColor;
    }

    public void SwitchAmbientVideo360(string url)
    {
        Debug.Log($"[VideoPanelManager Hardware Switch] Richiesta attivazione video 360 indipendente. URL: {url}");
        
        if (ambientVideo360Coroutine != null)
        {
            StopCoroutine(ambientVideo360Coroutine);
            ambientVideo360Coroutine = null;
        }

        ambientVideo360Coroutine = StartCoroutine(PlayIndependentVideo360Routine(url));
    }

    private IEnumerator PlayIndependentVideo360Routine(string url)
    {
        if (ambientVideoPlayer == null) yield break;

        Debug.Log($"[VideoPanelManager] Avvio download locale protetto per file AVI/Stream: {url}");
        string localPath = System.IO.Path.Combine(Application.temporaryCachePath, "temp_ambient_360.avi");

        using (UnityWebRequest www = UnityWebRequest.Get(url))
        {
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                System.IO.File.WriteAllBytes(localPath, www.downloadHandler.data);
                Debug.Log($"[VideoPanelManager] Download completato. File memorizzato in cache locale: {localPath}");
                ambientVideoPlayer.url = localPath;
            }
            else
            {
                Debug.LogError($"[VideoPanelManager] Fallimento download video locale: {www.error}. Fallback su URL diretto.");
                ambientVideoPlayer.url = url;
            }
        }

        ambientVideoPlayer.enabled = true;
        ambientVideoPlayer.Stop();
        
        if (ambienteVideo360RenderTexture != null)
        {
            ambientVideoPlayer.targetTexture = ambienteVideo360RenderTexture;
        }

        ambientVideoPlayer.isLooping = true; 
        ambientVideoPlayer.Prepare();

        while (!ambientVideoPlayer.isPrepared) yield return null;

        ambientVideoPlayer.time = 0f;
        ambientVideoPlayer.Play();
        
        Debug.Log("[VideoPanelManager] Video 360 caricato e avviato in isolamento hardware completo.");

        while (true)
        {
            yield return null;
        }
    }
}