using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

[RequireComponent(typeof(VideoPlayer))]
public class CutscenePlayer : MonoBehaviour
{
    [SerializeField] string fileName = "cutscene.mp4";
    [SerializeField] RawImage screen;
    [SerializeField] bool skippable = true;
    [SerializeField] bool playOnStart = true;

    public event Action Finished;

    VideoPlayer player;

    void Awake()
    {
        player = GetComponent<VideoPlayer>();
        player.source = VideoSource.Url;                       // WebGL은 VideoClip 미지원
        player.audioOutputMode = VideoAudioOutputMode.Direct;  // WebGL은 AudioSource 모드 미지원
        player.playOnAwake = false;
        player.isLooping = false;
        player.waitForFirstFrame = true;
        player.loopPointReached += OnReachedEnd;
        screen.enabled = false;
    }

    void Start()
    {
        if (playOnStart) Play();
    }

    void OnDestroy()
    {
        player.loopPointReached -= OnReachedEnd;
    }

    public void Play()
    {
        screen.enabled = true;
        player.url = Application.streamingAssetsPath + "/" + fileName;
        player.Play();
    }

    void Update()
    {
        if (skippable && player.isPlaying && SkipPressed()) Stop();
    }

    static bool SkipPressed()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        return (kb != null && kb.anyKey.wasPressedThisFrame)
            || (mouse != null && mouse.leftButton.wasPressedThisFrame);
    }

    void OnReachedEnd(VideoPlayer _) => Stop();

    void Stop()
    {
        player.Stop();
        screen.enabled = false;
        Finished?.Invoke();
    }
}
