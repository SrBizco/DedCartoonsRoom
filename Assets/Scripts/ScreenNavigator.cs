using UnityEngine;
using UnityEngine.Video;

public sealed class ScreenNavigationState
{
    public bool IsMixerVisible { get; private set; }
    public bool IsIntroVisible { get; private set; }

    public bool IsRoomVisible => !IsMixerVisible && !IsIntroVisible;

    public ScreenNavigationState(bool startWithMixerOpen, bool startWithIntroOpen = false)
    {
        IsIntroVisible = startWithIntroOpen;
        IsMixerVisible = !startWithIntroOpen && startWithMixerOpen;
    }

    public void OpenIntro()
    {
        IsIntroVisible = true;
        IsMixerVisible = false;
    }

    public void OpenMixer()
    {
        IsIntroVisible = false;
        IsMixerVisible = true;
    }

    public void OpenRoom()
    {
        IsIntroVisible = false;
        IsMixerVisible = false;
    }
}

public sealed class ScreenNavigator : MonoBehaviour
{
    [SerializeField] private GameObject roomScreen;
    [SerializeField] private GameObject roomBackgroundScreen;
    [SerializeField] private GameObject mixerScreen;
    [SerializeField] private GameObject introScreen;
    [SerializeField] private AudioSource roomAmbientAudioSource;
    [SerializeField] private MixerTransportController mixerTransportController;
    [SerializeField] private bool startWithMixerOpen;
    [SerializeField] private bool startWithIntroOpen;

    private ScreenNavigationState state;
    private bool resumeRoomAmbientAfterMixer;
    private CanvasGroup roomGroup;
    private CanvasGroup roomBackgroundGroup;
    private VideoPlayer roomBackgroundPlayer;

    public bool IsRoomBackgroundReady => roomBackgroundPlayer == null ||
        (roomBackgroundPlayer.isPrepared && roomBackgroundPlayer.frame >= 0);

    private void Awake()
    {
        state = new ScreenNavigationState(startWithMixerOpen, startWithIntroOpen);
        roomGroup = GetOrAddCanvasGroup(roomScreen);
        roomBackgroundGroup = GetOrAddCanvasGroup(roomBackgroundScreen);
        roomBackgroundPlayer = roomScreen != null ? roomScreen.GetComponent<VideoPlayer>() : null;
        SetCameraBackgroundToBlack();
        PreloadInteractiveAudio();
        mixerTransportController?.PreloadTrackAudioData();
        ApplyScreenState();

        if (state.IsMixerVisible)
        {
            PauseRoomAmbientForMixer();
        }
    }

    public void OpenIntro()
    {
        PauseMixerBeforeHiding();
        state.OpenIntro();
        ApplyScreenState();
    }

    public void OpenMixer()
    {
        PauseRoomAmbientForMixer();
        state.OpenMixer();
        ApplyScreenState();
    }

    public void OpenRoom()
    {
        PauseMixerBeforeHiding();
        state.OpenRoom();
        ApplyScreenState();
        ResumeRoomAmbientAfterMixer();
    }

    private void ApplyScreenState()
    {
        if (roomScreen != null)
        {
            roomScreen.SetActive(state.IsRoomVisible || state.IsIntroVisible);
            SetRoomGroupVisible(roomGroup, state.IsRoomVisible);
        }

        if (roomBackgroundScreen != null)
        {
            roomBackgroundScreen.SetActive(state.IsRoomVisible || state.IsIntroVisible);
            SetRoomGroupVisible(roomBackgroundGroup, state.IsRoomVisible);
        }

        if (mixerScreen != null)
        {
            mixerScreen.SetActive(state.IsMixerVisible);
        }

        if (introScreen != null)
        {
            introScreen.SetActive(state.IsIntroVisible);
        }
    }

    private static CanvasGroup GetOrAddCanvasGroup(GameObject screen)
    {
        if (screen == null)
        {
            return null;
        }

        var group = screen.GetComponent<CanvasGroup>();
        return group != null ? group : screen.AddComponent<CanvasGroup>();
    }

    private static void SetRoomGroupVisible(CanvasGroup group, bool visible)
    {
        if (group == null)
        {
            return;
        }

        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }

    private void PauseRoomAmbientForMixer()
    {
        if (roomAmbientAudioSource == null || !roomAmbientAudioSource.isPlaying)
        {
            return;
        }

        resumeRoomAmbientAfterMixer = true;
        roomAmbientAudioSource.Pause();
    }

    private void ResumeRoomAmbientAfterMixer()
    {
        if (!resumeRoomAmbientAfterMixer)
        {
            return;
        }

        resumeRoomAmbientAfterMixer = false;

        if (roomAmbientAudioSource != null)
        {
            roomAmbientAudioSource.UnPause();
        }
    }

    private void PauseMixerBeforeHiding()
    {
        if (state != null && state.IsMixerVisible)
        {
            mixerTransportController?.PauseAll();
        }
    }

    private static void SetCameraBackgroundToBlack()
    {
        var mainCamera = Camera.main;
        if (mainCamera != null)
        {
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = Color.black;
        }
    }

    private static void PreloadInteractiveAudio()
    {
        var sources = FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var source in sources)
        {
            if (source.clip != null && source.clip.loadState != AudioDataLoadState.Loaded)
            {
                source.clip.LoadAudioData();
            }
        }

        var interactions = FindObjectsByType<ClickToPlayAnimation>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var interaction in interactions)
        {
            interaction.PreloadAudioData();
        }
    }
}
