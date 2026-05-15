// Assets/Scripts/Audio/BGMManager.cs
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class BGMManager : MonoBehaviour {
    public static BGMManager Instance { get; private set; }

    [System.Serializable]
    public class MusicStateConfig {
        public GamePhase state;
        public MusicClipSO music;
    }

    // 直接使用项目中的 GamePhase 枚举,不需要重复定义

    [Header("配置")]
    [SerializeField] private List<MusicStateConfig> stateMusicMap = new();
    [Range(0f, 1f)] public float masterVolume = 1f;
    [Range(0f, 1f)] public float bgmVolume = 1f;

    public GamePhase CurrentState => currentState;
    public bool IsPlaying => audioSource.isPlaying;

    private AudioSource audioSource;
    private GamePhase currentState = GamePhase.Start;
    private Coroutine fadeCoroutine;
    private Dictionary<GamePhase, MusicClipSO> musicLookup = new();
    private HashSet<AudioClip> activeClips = new(); // ������Դ����
    private MusicClipSO currentMusic; // Track current music for volume offset

    // �¼�
    public UnityEvent<GamePhase> OnStateChanged = new();
    public UnityEvent OnMusicFinished = new();

    #region �������ʼ��
    private void Awake() {
        if (Instance != null && Instance != this) {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        Initialize();
    }

    private void Initialize() {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false; // ���߼������ѭ��

        // ����״̬���ұ�
        foreach (var config in stateMusicMap) {
            if (config.music != null)
                musicLookup[config.state] = config.music;
        }
    }
    #endregion

    #region �ⲿAPI
    /// <summary>�л���Ϸ״̬�����Ŷ�ӦBGM</summary>
    public void SetState(GamePhase newState, bool force = false) {
        if (!force && newState == currentState) return;

        currentState = newState;
        PlayMusicForState(newState);
        OnStateChanged?.Invoke(newState);
    }

    /// <summary>ֱ�Ӳ���ָ�����֣��ƹ�״̬����</summary>
    public void PlayMusic(MusicClipSO music, Action onComplete = null) {
        if (music == null || music.clip == null) return;

        StopCurrentFade();
        StartCoroutine(FadeAndPlay(music, onComplete));
    }

    public void Pause() => audioSource.Pause();
    public void Resume() => audioSource.UnPause();
    public void Stop(float fadeOutTime = 0.5f) {
        StopCurrentFade();
        StartCoroutine(FadeOut(fadeOutTime, () => audioSource.Stop()));
    }

    public void SetVolume(float volume) => bgmVolume = Mathf.Clamp01(volume);
    #endregion

    #region �ڲ��߼�
    private void PlayMusicForState(GamePhase state) {
        if (musicLookup.TryGetValue(state, out var music)) {
            PlayMusic(music, () => {
                if (music.loop && currentState == state)
                    PlayMusicForState(state); // ѭ������
                else
                    OnMusicFinished?.Invoke();
            });
        } else {
            Debug.LogWarning($"No music configured for state: {state}");
            audioSource.Stop();
        }
    }

    private IEnumerator FadeAndPlay(MusicClipSO music, Action onComplete = null) {
        // ������ǰ����
        if (audioSource.isPlaying)
            yield return FadeOut(music.fadeOutDuration);

        // ����������
        currentMusic = music; // Store current music
        audioSource.clip = music.clip;
        audioSource.volume = 0f;
        audioSource.loop = false;

        // �ӳٺ���
        yield return new WaitForSeconds(music.startDelay);
        audioSource.Play();

        activeClips.Add(music.clip);
        yield return FadeIn(music.fadeInDuration);

        // 等待音乐播放完成后回调
        if (onComplete != null) {
            yield return new WaitWhile(() => audioSource.isPlaying);
            onComplete();
        }
    }

    private IEnumerator FadeIn(float duration) {
        float elapsed = 0f;
        float startVol = audioSource.volume;
        float targetVol = masterVolume * bgmVolume * (currentMusic != null ? currentMusic.volumeOffset : 1f);

        while (elapsed < duration) {
            elapsed += Time.unscaledDeltaTime;
            audioSource.volume = Mathf.Lerp(startVol, targetVol, elapsed / duration);
            yield return null;
        }
        audioSource.volume = targetVol;
    }

    private IEnumerator FadeOut(float duration, Action onComplete = null) {
        if (!audioSource.isPlaying) yield break;

        float elapsed = 0f;
        float startVol = audioSource.volume;

        while (elapsed < duration) {
            elapsed += Time.unscaledDeltaTime;
            audioSource.volume = Mathf.Lerp(startVol, 0f, elapsed / duration);
            yield return null;
        }
        audioSource.volume = 0f;
        audioSource.Stop();

        if (onComplete != null) onComplete();
    }

    private void StopCurrentFade() {
        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);
    }
    #endregion

    #region ��Դ��������ѡ��չ��
    /// <summary>ж�س�ʱ��δʹ�õ�AudioClip����������ü�����</summary>
    public void UnloadUnusedClips(float maxAgeSeconds = 300f) {
        // ʵ����Ŀ�пɽ�� Addressables / Resource.UnloadUnusedAssets
        // �˴���Ϊʾ��
        Resources.UnloadUnusedAssets();
    }
    #endregion
}