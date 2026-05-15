using System.Collections;
using UnityEngine;

public class MaskItem : MonoBehaviour {
    public MaskType type;
    public bool isChanged = false;

    [Header("Audio")]
    public AudioClip jumpScareClip;
    public float audioStartTime = 0f;
    public float audioDuration = 1f;

    private SpriteRenderer sr;
    private AudioSource audioSource;
    private bool isShaking = false;
    private Vector3 basePosition;

    void Awake() {
        sr = GetComponent<SpriteRenderer>();
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }
    }

    void Update() {
        if (isShaking) {
            float shakeAmount = 0.05f;
            transform.position = basePosition + new Vector3(Mathf.Sin(Time.time * 20f) * shakeAmount, Mathf.Cos(Time.time * 25f) * shakeAmount, 0);
        }
    }

    public void Init(MaskType maskType) {
        type = maskType;
        basePosition = transform.position;
        // 这里可以根据类型设置不同的 Sprite 或颜色（Demo 阶段可以用颜色代替）
        UpdateVisual();
    }

    public void StartShaking() {
        if (!isShaking) {
            isShaking = true;
            basePosition = transform.position;
        }
    }

    public void StopShaking() {
        if (isShaking) {
            isShaking = false;
            transform.position = basePosition;
        }
    }

    public void ChangeType(MaskType newType, Sprite newSprite) {
        type = newType;
        isChanged = true;
        if (sr != null) sr.sprite = newSprite;
    }

    public void ChangeColor(Color newColor) {
        isChanged = true;
        if (sr != null) sr.color = newColor;
    }

    private void UpdateVisual() {
        // 预制体已预设 Sprite，初始化时无需额外处理
    }

    public IEnumerator PlayRandomJumpScare() {
        int choice = Random.Range(0, 4);
        switch (choice) {
            case 0: yield return StartCoroutine(JumpScareClassic()); break;
            case 1: yield return StartCoroutine(JumpScareSpin()); break;
            case 2: yield return StartCoroutine(JumpScareGlitch()); break;
            case 3: yield return StartCoroutine(JumpScareTopDown()); break;
        }
    }

    private IEnumerator JumpScareClassic() {
        yield return StartCoroutine(BaseJumpScare(false, false));
    }

    private IEnumerator JumpScareSpin() {
        yield return StartCoroutine(BaseJumpScare(true, false));
    }

    private IEnumerator JumpScareGlitch() {
        yield return StartCoroutine(BaseJumpScare(false, true));
    }

    private IEnumerator JumpScareTopDown() {
        // 播放音效
        if (jumpScareClip != null && audioSource != null) {
            audioSource.clip = jumpScareClip;
            audioSource.Play();
            StartCoroutine(StopAudioAfter(audioDuration));
        }

        Vector3 originalPos = transform.position;
        Vector3 originalScale = transform.localScale;
        Quaternion originalRot = transform.rotation;
        int originalOrder = sr.sortingOrder;

        sr.sortingOrder = 999;

        Vector3 targetPos = Camera.main.transform.position;
        targetPos.z = 0;
        Vector3 startPos = targetPos + Vector3.up * 12f; // 设置到屏幕外更远一点
        Vector3 targetScale = originalScale * 8f;
        Quaternion targetRot = Quaternion.Euler(0, 0, 180f); // 倒过来

        // 初始状态设置
        transform.position = startPos;
        transform.rotation = targetRot;
        transform.localScale = targetScale;

        // 阶段 1：平滑加速下滑并停止
        Vector3 velocity = Vector3.zero;
        float smoothTime = 0.15f; 
        float elapsed = 0f;
        while (elapsed < 0.6f) { // 给足够时间完成平滑移动
            elapsed += Time.deltaTime;
            transform.position = Vector3.SmoothDamp(transform.position, targetPos, ref velocity, smoothTime);
            yield return null;
        }
        transform.position = targetPos;

        // 阶段 2：停顿
        yield return new WaitForSeconds(1.2f);

        // 阶段 3：快速返回原位
        elapsed = 0f;
        float returnDuration = 0.3f;
        while (elapsed < returnDuration) {
            elapsed += Time.deltaTime;
            float t = elapsed / returnDuration;
            transform.position = Vector3.Lerp(targetPos, originalPos, t);
            transform.rotation = Quaternion.Lerp(targetRot, originalRot, t);
            transform.localScale = Vector3.Lerp(targetScale, originalScale, t);
            yield return null;
        }

        // 还原
        transform.position = originalPos;
        transform.rotation = originalRot;
        transform.localScale = originalScale;
        sr.sortingOrder = originalOrder;
    }

    private IEnumerator BaseJumpScare(bool spin, bool glitch) {
        // 播放指定的音效片段
        if (jumpScareClip != null && audioSource != null) {
            audioSource.clip = jumpScareClip;
            audioSource.time = Mathf.Clamp(audioStartTime, 0f, jumpScareClip.length);
            audioSource.Play();
            StartCoroutine(StopAudioAfter(audioDuration));
        }

        Vector3 originalPos = transform.position;
        Vector3 originalScale = transform.localScale;
        Quaternion originalRot = transform.rotation;
        int originalOrder = sr.sortingOrder;

        sr.sortingOrder = 999;

        Vector3 targetPos = Camera.main.transform.position;
        targetPos.z = 0;
        Vector3 targetScale = originalScale * 8f;

        // 第一阶段：冲刺
        float elapsed = 0f;
        float duration = 0.12f;
        while (elapsed < duration) {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            transform.position = Vector3.Lerp(originalPos, targetPos, t);
            transform.localScale = Vector3.Lerp(originalScale, targetScale, t);
            if (spin) transform.Rotate(Vector3.forward, 360f * Time.deltaTime * 10f);
            yield return null;
        }

        // 第二阶段：停顿（如果是抽搐模式，增加抖动）
        elapsed = 0f;
        duration = 1.2f;
        while (elapsed < duration) {
            elapsed += Time.deltaTime;
            if (glitch) {
                transform.position = targetPos + (Vector3)Random.insideUnitCircle * 0.8f;
            }
            yield return null;
        }

        // 第三阶段：缩回
        elapsed = 0f;
        duration = 0.3f;
        while (elapsed < duration) {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            transform.position = Vector3.Lerp(targetPos, originalPos, t);
            transform.localScale = Vector3.Lerp(targetScale, originalScale, t);
            yield return null;
        }

        // 还原
        transform.position = originalPos;
        transform.localScale = originalScale;
        transform.rotation = originalRot;
        sr.sortingOrder = originalOrder;
    }

    private IEnumerator StopAudioAfter(float delay) {
        if (delay <= 0) yield break;
        yield return new WaitForSeconds(delay);
        if (audioSource != null && audioSource.clip == jumpScareClip) {
            audioSource.Stop();
        }
    }

    public void OnClicked() {
        GameManager.Instance.OnMaskClicked(this);
    }
}
