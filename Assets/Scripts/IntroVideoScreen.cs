using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

public static class WebGLVideoUrl
{
    public static void Configure(VideoPlayer videoPlayer, string relativePath)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (videoPlayer == null || string.IsNullOrWhiteSpace(relativePath))
        {
            return;
        }

        var url = $"{Application.streamingAssetsPath}/{relativePath}";
        if (videoPlayer.source == VideoSource.Url && videoPlayer.url == url)
        {
            return;
        }

        videoPlayer.source = VideoSource.Url;
        videoPlayer.url = url;
#endif
    }
}

public sealed class IntroVideoState
{
    public bool HasStarted { get; private set; }
    private bool shouldResumeBackgroundAudio;
    private bool backgroundAudioWasMuted;

    public bool TryStart()
    {
        if (HasStarted)
        {
            return false;
        }

        HasStarted = true;
        return true;
    }

    public bool BeginBackgroundAudioPause(bool isBackgroundAudioPlaying)
    {
        shouldResumeBackgroundAudio = isBackgroundAudioPlaying;
        return shouldResumeBackgroundAudio;
    }

    public bool TryResumeBackgroundAudio()
    {
        if (!shouldResumeBackgroundAudio)
        {
            return false;
        }

        shouldResumeBackgroundAudio = false;
        return true;
    }

    public void CaptureBackgroundAudioMute(bool isBackgroundAudioMuted)
    {
        backgroundAudioWasMuted = isBackgroundAudioMuted;
    }

    public bool GetBackgroundAudioMuteToRestore()
    {
        return backgroundAudioWasMuted;
    }
}

public sealed class IntroVideoScreen : MonoBehaviour
{
    [SerializeField] private VideoPlayer introVideoPlayer;
    [SerializeField] private ScreenNavigator screenNavigator;
    [SerializeField] private AudioSource backgroundAudioSource;
    [SerializeField] private string webGlVideoPath = "Videos/intro.mp4";

    private IntroVideoState state;
    private Coroutine roomTransition;
    private Coroutine pauseRoomAudioRoutine;
    private readonly Dictionary<AudioSource, bool> roomAudioMuteStates = new Dictionary<AudioSource, bool>();
    private readonly List<AudioSource> pausedRoomAudio = new List<AudioSource>();

    private void Awake()
    {
        state = new IntroVideoState();

        if (introVideoPlayer != null)
        {
            WebGLVideoUrl.Configure(introVideoPlayer, webGlVideoPath);
            introVideoPlayer.playOnAwake = false;
            introVideoPlayer.isLooping = false;
            introVideoPlayer.waitForFirstFrame = true;
        }
    }

    private void OnEnable()
    {
        if (introVideoPlayer != null)
        {
            introVideoPlayer.prepareCompleted += OnIntroPrepared;
            introVideoPlayer.loopPointReached += OnIntroFinished;
        }

        MuteRoomAudio();
        pauseRoomAudioRoutine = StartCoroutine(PauseMutedAudioNextFrame());
        StartIntro();
    }

    private IEnumerator PauseMutedAudioNextFrame()
    {
        yield return null;
        foreach (var source in roomAudioMuteStates.Keys)
        {
            if (source != null && source.isPlaying)
            {
                source.Pause();
                pausedRoomAudio.Add(source);
            }
        }
        pauseRoomAudioRoutine = null;
    }

    private void OnDisable()
    {
        if (introVideoPlayer != null)
        {
            introVideoPlayer.prepareCompleted -= OnIntroPrepared;
            introVideoPlayer.loopPointReached -= OnIntroFinished;
        }

        roomTransition = null;
        RestoreRoomAudio();
    }

    private void StartIntro()
    {
        if (state == null)
        {
            state = new IntroVideoState();
        }

        if (!state.TryStart())
        {
            return;
        }

        if (introVideoPlayer == null)
        {
            OpenRoom();
            return;
        }

        introVideoPlayer.Stop();
        introVideoPlayer.time = 0d;
        introVideoPlayer.Prepare();
    }

    public void RestartIntroAfterUserGesture()
    {
        if (introVideoPlayer == null)
        {
            OpenRoom();
            return;
        }

        introVideoPlayer.Stop();
        introVideoPlayer.time = 0d;
        introVideoPlayer.Prepare();
    }

    private void OnIntroPrepared(VideoPlayer player)
    {
        if (state != null && state.HasStarted && player == introVideoPlayer)
        {
            player.Play();
        }
    }

    private void OnIntroFinished(VideoPlayer player)
    {
        if (player == introVideoPlayer)
        {
            if (roomTransition == null)
            {
                roomTransition = StartCoroutine(WaitForRoomBackground());
            }
        }
    }

    private IEnumerator WaitForRoomBackground()
    {
        // Keep the intro visible until the background has produced its first frame.
        var deadline = Time.realtimeSinceStartup + 10f;
        while (screenNavigator != null && !screenNavigator.IsRoomBackgroundReady &&
               Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        OpenRoom();
        roomTransition = null;
    }

    private void OpenRoom()
    {
        RestoreRoomAudio();

        if (screenNavigator != null)
        {
            screenNavigator.OpenRoom();
        }
    }

    private void MuteRoomAudio()
    {
        foreach (var source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!IsIntroAudio(source))
            {
                MuteRoomAudioSource(source);
            }
        }
        if (backgroundAudioSource != null && !IsIntroAudio(backgroundAudioSource))
        {
            MuteRoomAudioSource(backgroundAudioSource);
        }
    }

    private bool IsIntroAudio(AudioSource source)
    {
        if (source.transform == transform || source.transform.IsChildOf(transform))
        {
            return true;
        }

        if (introVideoPlayer != null && introVideoPlayer.audioOutputMode == VideoAudioOutputMode.AudioSource)
        {
            for (ushort track = 0; track < introVideoPlayer.controlledAudioTrackCount; track++)
            {
                if (introVideoPlayer.GetTargetAudioSource(track) == source)
                {
                    return true;
                }
            }
        }
        return false;
    }

    private void MuteRoomAudioSource(AudioSource source)
    {
        if (!roomAudioMuteStates.ContainsKey(source))
        {
            roomAudioMuteStates.Add(source, source.mute);
            source.mute = true;
        }
    }

    private void RestoreRoomAudio()
    {
        if (pauseRoomAudioRoutine != null)
        {
            StopCoroutine(pauseRoomAudioRoutine);
            pauseRoomAudioRoutine = null;
        }

        foreach (var entry in roomAudioMuteStates)
        {
            if (entry.Key != null)
            {
                entry.Key.mute = entry.Value;
            }
        }
        foreach (var source in pausedRoomAudio)
        {
            if (source != null && source.isActiveAndEnabled)
            {
                source.UnPause();
            }
        }
        roomAudioMuteStates.Clear();
        pausedRoomAudio.Clear();
    }
}
