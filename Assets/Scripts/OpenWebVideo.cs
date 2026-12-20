using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Video;

public enum WebVideoKind
{
    MiVampira,
    ShittyGuy
}

public sealed class OpenWebVideo : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private WebVideoKind video;
    [SerializeField] private AudioSource ambientAudioSource;
    [SerializeField] private VideoPlayer backgroundVideoPlayer;
    [SerializeField] private GameObject interactionBlocker;
    private bool isOpen;
    private bool resumeBackground;

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void OpenRoomWebVideo(string receiver, string videoId);
#endif

    public void OnPointerClick(PointerEventData eventData)
    {
        if (isOpen || (interactionBlocker != null && interactionBlocker.activeSelf))
        {
            return;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        if (!RoomMediaSuspension.TryAcquire(this, ambientAudioSource))
        {
            return;
        }

        isOpen = true;
        if (interactionBlocker != null)
        {
            interactionBlocker.SetActive(true);
        }
        resumeBackground = backgroundVideoPlayer != null && backgroundVideoPlayer.isPlaying;
        if (resumeBackground)
        {
            backgroundVideoPlayer.Pause();
        }

        OpenRoomWebVideo(gameObject.name, video == WebVideoKind.ShittyGuy ? "shitty-guy" : "mi-vampira");
#else
        Debug.Log($"{video} opens in the website player in the WebGL build.");
#endif
    }

    public void OnWebVideoClosed()
    {
        if (!isOpen)
        {
            return;
        }

        isOpen = false;
        if (resumeBackground && backgroundVideoPlayer != null && backgroundVideoPlayer.isActiveAndEnabled)
        {
            backgroundVideoPlayer.Play();
        }
        resumeBackground = false;
        RoomMediaSuspension.Release(this);

        if (interactionBlocker != null)
        {
            interactionBlocker.SetActive(false);
        }
    }

    private void OnDisable()
    {
        OnWebVideoClosed();
    }
}
