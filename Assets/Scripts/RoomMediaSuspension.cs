using System.Collections.Generic;
using UnityEngine;

// Preserve the state of room audio and animations while an exclusive video plays.
public static class RoomMediaSuspension
{
    private static Object owner;
    private static readonly List<AudioSource> pausedSources = new List<AudioSource>();
    private static readonly Dictionary<Animator, float> pausedAnimators = new Dictionary<Animator, float>();

    public static bool IsActive => owner != null;

    public static bool TryAcquire(Object requester, AudioSource ambientSource)
    {
        if (IsActive)
        {
            return false;
        }

        owner = requester;
        PauseAudio(ambientSource);

        foreach (var source in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            PauseAudio(source);
        }

        foreach (var animator in Object.FindObjectsByType<Animator>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (animator.isActiveAndEnabled)
            {
                pausedAnimators.Add(animator, animator.speed);
                animator.speed = 0f;
            }
        }

        return true;
    }

    public static void Release(Object requester)
    {
        if (owner != requester)
        {
            return;
        }

        foreach (var source in pausedSources)
        {
            if (source != null && source.isActiveAndEnabled)
            {
                source.UnPause();
            }
        }

        foreach (var entry in pausedAnimators)
        {
            if (entry.Key != null)
            {
                entry.Key.speed = entry.Value;
            }
        }

        pausedSources.Clear();
        pausedAnimators.Clear();
        owner = null;
    }

    private static void PauseAudio(AudioSource source)
    {
        if (source != null && source.isPlaying && !pausedSources.Contains(source))
        {
            source.Pause();
            pausedSources.Add(source);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        owner = null;
        pausedSources.Clear();
        pausedAnimators.Clear();
    }
}
