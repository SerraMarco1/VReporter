using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using Oculus.Interaction;

public class PulsantieraController : MonoBehaviour
{
    private const string ButtonBack = "Btn_Indietro";
    private const string ButtonForward = "Btn_Avanti";
    private const string ButtonPlayPause = "Btn_Avvio";
    private const string ButtonMute = "Btn_Silenzia";
    private const string ButtonEject = "Btn_Espelli";

    private VideoPanelManager videoPanelManager;
    private CassetteManager cassetteManager;
    private HubStateManager hubStateManager;
    private SnapZone snapZone;
    private float nextLabelRefreshTime;
    private readonly Dictionary<string, List<TMP_Text>> buttonLabels = new Dictionary<string, List<TMP_Text>>();

    private void Start()
    {
        ResolveReferences();
        BindButtons();
        UpdateButtonLabels();
    }

    private void Update()
    {
        if (Time.unscaledTime < nextLabelRefreshTime)
        {
            return;
        }

        nextLabelRefreshTime = Time.unscaledTime + 0.2f;
        UpdateButtonLabels();
    }

    private void ResolveReferences()
    {
        videoPanelManager = FindFirstObjectByType<VideoPanelManager>();
        cassetteManager = FindFirstObjectByType<CassetteManager>();
        hubStateManager = FindFirstObjectByType<HubStateManager>();
        snapZone = FindFirstObjectByType<SnapZone>();
    }

    private void BindButtons()
    {
        Transform pulsantiera = FindTransformByName("Pulsantiera");
        if (pulsantiera != null)
        {
            NeutralizeSampleSceneLoader(pulsantiera.gameObject);
        }

        BindButton(ButtonBack, () => HandleSeek(-10f));
        BindButton(ButtonForward, () => HandleSeek(10f));
        BindButton(ButtonPlayPause, HandleTogglePlayback);
        BindButton(ButtonMute, HandleToggleMute);
        BindButton(ButtonEject, HandleEject);
    }

    private void BindButton(string buttonName, Action action)
    {
        Transform buttonTransform = FindTransformByName(buttonName);
        if (buttonTransform == null)
        {
            Debug.LogWarning($"[PulsantieraController] Bottone non trovato in scena: {buttonName}");
            return;
        }

        PokeInteractable pokeInteractable = buttonTransform.GetComponent<PokeInteractable>();
        if (pokeInteractable == null)
        {
            pokeInteractable = buttonTransform.GetComponentInChildren<PokeInteractable>(true);
        }

        if (pokeInteractable == null)
        {
            Debug.LogWarning($"[PulsantieraController] {buttonName} non ha un PokeInteractable.");
            return;
        }

        PulsantieraButtonBinding binding = buttonTransform.GetComponent<PulsantieraButtonBinding>();
        if (binding == null)
        {
            binding = buttonTransform.gameObject.AddComponent<PulsantieraButtonBinding>();
        }

        binding.Initialize(pokeInteractable, action);
        CacheButtonLabels(buttonName, buttonTransform);
        Debug.Log($"[PulsantieraController] Bottone {buttonName} bindato con successo.");
    }

    private void HandleSeek(float seconds)
    {
        if (!RequireActiveContent()) return;

        if (!videoPanelManager.SeekRelative(seconds))
        {
            ShowStatus("Seleziona una notizia prima di usare avanti e indietro.");
            return;
        }
        UpdateButtonLabels();
    }

    private void HandleTogglePlayback()
    {
        if (!RequireActiveContent()) return;
        videoPanelManager.TogglePlaybackPause();
        UpdateButtonLabels();
    }

    private void HandleToggleMute()
    {
        if (!RequireActiveContent()) return;
        videoPanelManager.ToggleAudioMute();
        UpdateButtonLabels();
    }

    private void HandleEject()
    {
        if (snapZone != null && snapZone.EjectCurrentCassette()) return;

        if (IsCassettePresent())
        {
            ShowStatus("La cassetta non e' raggiungibile per l'espulsione automatica.");
            return;
        }
        ShowStatus("Nessuna cassetta da espellere.");
    }

    private bool RequireActiveContent()
    {
        if (videoPanelManager != null && videoPanelManager.HasActivePlayback) return true;

        if (!IsCassettePresent())
        {
            ShowStatus("Inserisci una cassetta prima di usare la pulsantiera.");
        }
        else if (cassetteManager != null && !cassetteManager.isCassetteInserted)
        {
            ShowStatus("Attendi il caricamento della cassetta.");
        }
        else
        {
            ShowStatus("Seleziona una categoria e una notizia prima di usare la pulsantiera.");
        }
        return false;
    }

    private bool IsCassettePresent()
    {
        if (cassetteManager != null && cassetteManager.isCassetteInserted) return true;
        return snapZone != null && snapZone.HasCassette;
    }

    private void ShowStatus(string message)
    {
        if (hubStateManager != null)
            hubStateManager.ShowStatusMessage(message);
        else if (videoPanelManager != null)
            videoPanelManager.ShowStatusMessage(message);
    }

    private void UpdateButtonLabels()
    {
        if (videoPanelManager == null || cassetteManager == null || hubStateManager == null || snapZone == null)
        {
            ResolveReferences();
        }

        bool hasContent = videoPanelManager != null && videoPanelManager.HasActivePlayback;
        bool isPaused = videoPanelManager != null && videoPanelManager.IsPlaybackPaused;
        bool isMuted = videoPanelManager != null && videoPanelManager.IsAudioMuted;

        SetButtonLabel(ButtonBack, "Indietro 10s");
        SetButtonLabel(ButtonForward, "Avanti 10s");
        SetButtonLabel(ButtonPlayPause, hasContent && isPaused ? "Avvio" : "Pausa");
        SetButtonLabel(ButtonMute, isMuted ? "Audio On" : "Audio Off");
        SetButtonLabel(ButtonEject, "Espelli cassetta");
    }

    private void SetButtonLabel(string buttonName, string labelText)
    {
        if (!buttonLabels.TryGetValue(buttonName, out List<TMP_Text> labels) || LabelsNeedRefresh(labels))
        {
            Transform buttonTransform = FindTransformByName(buttonName);
            if (buttonTransform == null) return;
            labels = CacheButtonLabels(buttonName, buttonTransform);
        }

        if (labels == null || labels.Count == 0) return;

        foreach (TMP_Text label in labels)
        {
            if (label == null) continue;
            label.text = labelText;
            label.enableAutoSizing = true;
            label.fontSizeMin = 6f;
            label.fontSizeMax = Mathf.Max(label.fontSize, 12f);
            label.textWrappingMode = TextWrappingModes.Normal;
        }
    }

    private List<TMP_Text> CacheButtonLabels(string buttonName, Transform buttonTransform)
    {
        List<TMP_Text> labels = new List<TMP_Text>(buttonTransform.GetComponentsInChildren<TMP_Text>(true));
        buttonLabels[buttonName] = labels;
        return labels;
    }

    private bool LabelsNeedRefresh(List<TMP_Text> labels)
    {
        if (labels == null || labels.Count == 0) return true;
        foreach (TMP_Text label in labels)
        {
            if (label == null) return true;
        }
        return false;
    }

    private void NeutralizeSampleSceneLoader(GameObject root)
    {
        MonoBehaviour[] behaviours = root.GetComponentsInChildren<MonoBehaviour>(true);
        foreach (MonoBehaviour behaviour in behaviours)
        {
            if (behaviour == null) continue;

            Type type = behaviour.GetType();
            if (type.FullName != "Oculus.Interaction.Samples.SceneLoader") continue;

            FieldInfo loadingField = type.GetField("_loading", BindingFlags.Instance | BindingFlags.NonPublic);
            loadingField?.SetValue(behaviour, true);
        }
    }

    private static Transform FindTransformByName(string objectName)
    {
        Transform[] transforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Transform candidate in transforms)
        {
            if (candidate != null && candidate.name == objectName) return candidate;
        }
        return null;
    }
}