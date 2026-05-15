using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;

public class GameManager : MonoBehaviour {
    public static GameManager Instance;

    public GamePhase currentPhase = GamePhase.Start;
    public float timeLeft;
    public Transform maskContainer;
    public MaskConfig[] maskConfigs;

    [Header("UI References")]
    public GameObject startOverlay;
    public GameObject blackoutOverlay;
    public GameObject HeadInfo; // 搭载 TimeText、StatusText 的面板
    public GameObject gameOverOverlay;
    public GameObject pauseMenuOverlay;
    public GameObject guidanceOverlay; // 新增 Guidance 界面引用
    public Text timerText;
    public Text statusText;
    public Text levelText; // 新增当前关卡文本
    public Text winnerText;

    [Header("Level Modes & Lighting")]
    public GameplayMode currentMode = GameplayMode.ModeA_StyleChange;
    public GameObject globalLight; // 场景全局光照组件
    private float defaultLightIntensity = 1f; // 默认光照强度

    [Header("Game Settings")]
    public int currentLevel = 1;
    
    [Header("Difficulty Scaling - Count")]
    public int baseMaskCount = 10;
    public int maskIncrementPerLevel = 2;
    public int maxMaskCount = 40;

    [Header("Difficulty Scaling - Time")]
    public float baseObserveTime = 10f;
    public float baseSearchTime = 30f;
    public float observeTimeIncrementPerLevel = 1f; // 每关增加的观察时间
    public float searchTimeReductionPerLevel = 1f;  // 每关减少的查找时间
    public float maxObserveTime = 30f;              // 最大观察时间上限
    public float minSearchTime = 10f;

    [Header("Spawn Settings")]
    public float minDistanceBetweenMasks = 1.2f;
    public Vector2 spawnAreaMin = new Vector2(-8f, -4.5f);
    public Vector2 spawnAreaMax = new Vector2(8f, 4.5f);

    private List<MaskItem> spawnedMasks = new List<MaskItem>();
    private MaskItem targetMask; // 存储当前关卡被改变的目标面具
    private bool isPlayerLocked = false;
    private bool isPaused = false;

    private void Awake() {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        // 记录初始光照强度（假设光照组件上有强度属性）
        RecordDefaultLightIntensity();
    }

    private void RecordDefaultLightIntensity() {
        if (globalLight == null) return;
        // 尝试获取 Light 组件
        var l = globalLight.GetComponent<Light>();
        if (l != null) defaultLightIntensity = l.intensity;
        // 如果是 2D URP, 这里的逻辑可能需要根据实际组件调整，目前默认 1.0
    }

    private void SetLightIntensity(float intensity) {
        if (globalLight == null) return;
        var l = globalLight.GetComponent<Light>();
        if (l != null) l.intensity = intensity;
        
        // 兼容性方案：如果是 2D 项目且使用了自定义光照，可以根据项目需求在这里扩展
        // 或者简单地通过 SetActive(intensity > 0) 来模拟完全黑暗
        if (intensity <= 0) globalLight.SetActive(false);
        else globalLight.SetActive(true);
    }

    void Start() {
        ShowStartMenu();
    }

    void Update() {
        // 响应 Esc 键暂停
        if (Input.GetKeyDown(KeyCode.Escape) && currentPhase != GamePhase.Start && currentPhase != GamePhase.GameOver) {
            TogglePause();
        }

        if (isPaused) return;

        if (currentPhase != GamePhase.Start && currentPhase != GamePhase.GameOver && !isPlayerLocked) {
            UpdateTimer();
            UpdateStatusText();
        }
        UpdateHeadInfoVisibility();
    }

    void UpdateHeadInfoVisibility() {
        if (HeadInfo == null) return;
        
        // 仅在观察和寻找阶段显示
        bool shouldShow = (currentPhase == GamePhase.Observing || currentPhase == GamePhase.Searching);
        if (HeadInfo.activeSelf != shouldShow) {
            HeadInfo.SetActive(shouldShow);
        }
    }

    public void StartGame() {
        currentLevel = 1;
        StartLevel();
    }

    void StartLevel() {
        currentPhase = GamePhase.Observing;
        
        // 更新 UI 关卡信息
        if (levelText != null) levelText.text = "Level: " + currentLevel;

        // 重置目标面具抖动状态
        if (targetMask != null) targetMask.StopShaking();
        targetMask = null;

        // 1. 确定当前关卡模式
        UpdateGameplayMode();

        // 2. 观察阶段始终保持光照开启
        SetLightIntensity(defaultLightIntensity);

        // 3. 计算当前关卡难度
        int targetMaskCount = Mathf.Min(baseMaskCount + (currentLevel - 1) * maskIncrementPerLevel, maxMaskCount);
        timeLeft = Mathf.Min(baseObserveTime + (currentLevel - 1) * observeTimeIncrementPerLevel, maxObserveTime);

        startOverlay.SetActive(false);
        gameOverOverlay.SetActive(false);
        blackoutOverlay.SetActive(false);
        
        SpawnMasks(targetMaskCount);

        if (BGMManager.Instance != null) {
            BGMManager.Instance.SetState(GamePhase.Observing);
        }
    }

    private void UpdateGameplayMode() {
        if (currentLevel <= 2) {
            currentMode = GameplayMode.ModeA_StyleChange;
        } else if (currentLevel <= 4) {
            currentMode = GameplayMode.ModeB_Darkness;
        } else if (currentLevel <= 7) {
            currentMode = GameplayMode.ModeC_ColorChange;
        } else {
            // 第 8 关开始随机模式
            currentMode = (GameplayMode)Random.Range(0, 3);
        }
    }

    void UpdateTimer() {
        timeLeft -= Time.deltaTime;
        timerText.text = "Time Left: " + Mathf.Ceil(timeLeft).ToString() + "s";

        // 玩法进阶：寻找阶段剩余5s时，目标面具发生细微抖动
        if (currentPhase == GamePhase.Searching && timeLeft <= 5f && targetMask != null) {
            targetMask.StartShaking();
        }

        if (timeLeft <= 0) {
            TransitionPhase();
        }
    }

    void UpdateStatusText() {
        switch (currentPhase) {
            case GamePhase.Observing:
                statusText.text = "Observe the masks! Remember their styles.";
                break;
            case GamePhase.Searching:
                statusText.text = "Find the changed mask!";
                break;
            default:
                statusText.text = "";
                break;
        }
    }

    void TransitionPhase() {
        if (currentPhase == GamePhase.Observing) {
            StartCoroutine(PerformBlackout());
        } else if (currentPhase == GamePhase.Searching) {
            EndGame("Time Up! Game Over");
        }
    }

    IEnumerator PerformBlackout() {
        currentPhase = GamePhase.Blackout;
        blackoutOverlay.SetActive(true);
        
        if (BGMManager.Instance != null) {
            BGMManager.Instance.SetState(GamePhase.Blackout);
        }

        yield return new WaitForSeconds(2f); // 黑屏时间

        // 随机改变一个面具
        if (spawnedMasks.Count > 0) {
            int randomIndex = Random.Range(0, spawnedMasks.Count);
            targetMask = spawnedMasks[randomIndex];
            
            if (currentMode == GameplayMode.ModeC_ColorChange) {
                // 模式 C：改变颜色
                Color randomColor = new Color(Random.value, Random.value, Random.value, 1f);
                targetMask.ChangeColor(randomColor);
            } else {
                // 模式 A 或 B：改变样式
                MaskConfig newConfig;
                do {
                    newConfig = maskConfigs[Random.Range(0, maskConfigs.Length)];
                } while (newConfig.type == targetMask.type);

                SpriteRenderer prefabSr = newConfig.prefab.GetComponent<SpriteRenderer>();
                if (prefabSr != null) {
                    targetMask.ChangeType(newConfig.type, prefabSr.sprite);
                }
            }
        }

        blackoutOverlay.SetActive(false);
        currentPhase = GamePhase.Searching;
        
        // 模式 B：在寻找阶段进入完全黑暗
        if (currentMode == GameplayMode.ModeB_Darkness) {
            SetLightIntensity(0f);
        }

        // 计算当前关卡的寻找时间
        timeLeft = Mathf.Max(baseSearchTime - (currentLevel - 1) * searchTimeReductionPerLevel, minSearchTime);

        if (BGMManager.Instance != null) {
            BGMManager.Instance.SetState(GamePhase.Searching);
        }
    }

    void SpawnMasks(int count) {
        foreach (Transform child in maskContainer) Destroy(child.gameObject);
        spawnedMasks.Clear();

        int attempts = 0;
        int maxAttempts = count * 15;

        while (spawnedMasks.Count < count && attempts < maxAttempts) {
            attempts++;
            Vector2 pos = new Vector2(
                Random.Range(spawnAreaMin.x, spawnAreaMax.x),
                Random.Range(spawnAreaMin.y, spawnAreaMax.y)
            );

            bool canSpawn = true;
            foreach (var mask in spawnedMasks) {
                if (Vector2.Distance(pos, mask.transform.position) < minDistanceBetweenMasks) {
                    canSpawn = false;
                    break;
                }
            }

            if (canSpawn) {
                var config = maskConfigs[Random.Range(0, maskConfigs.Length)];
                GameObject go = Instantiate(config.prefab, pos, Quaternion.identity, maskContainer);
                MaskItem item = go.GetComponent<MaskItem>();
                if (item == null) item = go.AddComponent<MaskItem>();
                
                item.Init(config.type);
                spawnedMasks.Add(item);
            }
        }
    }

    public void OnMaskClicked(MaskItem clickedMask) {
        if (currentPhase != GamePhase.Searching || isPlayerLocked) return;

        if (clickedMask.isChanged) {
            // 胜利：进入下一关
            currentLevel++;
            StartLevel();
        } else {
            // 惩罚：剩余查找时间减少 2s
            timeLeft = Mathf.Max(0, timeLeft - 2f);
            
            StartCoroutine(TriggerJumpScare(clickedMask));
        }
    }

    IEnumerator TriggerJumpScare(MaskItem mask) {
        isPlayerLocked = true;
        
        // 调用面具随机选择的一个突脸动画
        yield return StartCoroutine(mask.PlayRandomJumpScare());

        isPlayerLocked = false;
    }

    public void EndGame(string message) {
        currentPhase = GamePhase.GameOver;
        gameOverOverlay.SetActive(true);
        winnerText.text = message;

        if (HeadInfo != null) HeadInfo.SetActive(false);

        if (BGMManager.Instance != null) {
            BGMManager.Instance.SetState(GamePhase.GameOver);
        }
    }

    public void TogglePause() {
        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0f : 1f;
        if (pauseMenuOverlay != null) pauseMenuOverlay.SetActive(isPaused);
    }

    public void OpenGuidance() {
        if (guidanceOverlay != null) guidanceOverlay.SetActive(true);
    }

    public void CloseGuidance() {
        if (guidanceOverlay != null) guidanceOverlay.SetActive(false);
    }

    public void ResumeGame() {
        isPaused = false;
        Time.timeScale = 1f;
        if (pauseMenuOverlay != null) pauseMenuOverlay.SetActive(false);
    }

    public void QuitGame() {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void ShowStartMenu() {
        isPaused = false;
        Time.timeScale = 1f;
        currentPhase = GamePhase.Start;
        startOverlay.SetActive(true);
        blackoutOverlay.SetActive(false);
        gameOverOverlay.SetActive(false);
        if (guidanceOverlay != null) guidanceOverlay.SetActive(false); // 默认关闭
        if (pauseMenuOverlay != null) pauseMenuOverlay.SetActive(false);
        if (HeadInfo != null) HeadInfo.SetActive(false);
        
        if (BGMManager.Instance != null) {
            BGMManager.Instance.SetState(GamePhase.Start, force: true);
        }
    }

    private void OnDrawGizmos() {
        Gizmos.color = Color.cyan;
        Vector3 center = new Vector3((spawnAreaMin.x + spawnAreaMax.x) / 2, (spawnAreaMin.y + spawnAreaMax.y) / 2, 0);
        Vector3 size = new Vector3(spawnAreaMax.x - spawnAreaMin.x, spawnAreaMax.y - spawnAreaMin.y, 0);
        Gizmos.DrawWireCube(center, size);
    }
}
