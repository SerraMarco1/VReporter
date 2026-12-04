using System;
using Oculus.Interaction;
using UnityEngine;

public class PulsantieraButtonBinding : MonoBehaviour
{
    [SerializeField]
    private PokeInteractable pokeInteractable;

    [SerializeField]
    private float debounceSeconds = 0.25f;

    private Action onPressed;
    private float lastPressTime = -999f;
    private bool subscribed;

    public void Initialize(PokeInteractable interactable, Action pressedCallback)
    {
        Unsubscribe();
        pokeInteractable = interactable;
        onPressed = pressedCallback;
        Subscribe();
    }

    private void OnEnable()
    {
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void Subscribe()
    {
        if (subscribed || pokeInteractable == null)
        {
            return;
        }

        pokeInteractable.WhenStateChanged += HandleStateChanged;
        subscribed = true;
    }

    private void Unsubscribe()
    {
        if (!subscribed || pokeInteractable == null)
        {
            subscribed = false;
            return;
        }

        pokeInteractable.WhenStateChanged -= HandleStateChanged;
        subscribed = false;
    }

    private void HandleStateChanged(InteractableStateChangeArgs args)
    {
        if (args.NewState != InteractableState.Select)
        {
            return;
        }

        if (Time.unscaledTime - lastPressTime < debounceSeconds)
        {
            return;
        }

        lastPressTime = Time.unscaledTime;
        onPressed?.Invoke();
    }
}
