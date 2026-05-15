using UnityEngine;

public class FlashlightController : MonoBehaviour {
    [Header("Flashlight Settings")]
    public float followSpeed = 10f;
    
    private Camera cam;
    private SpriteRenderer sr; // 或者如果是灯光组件，可以用 Light2D
    private UnityEngine.Rendering.Universal.Light2D light2D;

    void Start() {
        cam = Camera.main;
        sr = GetComponent<SpriteRenderer>();
        light2D = GetComponent<UnityEngine.Rendering.Universal.Light2D>();
        // 初始位置设为鼠标位置，避免开局瞬移
        UpdatePosition(true);
    }

    void Update() {
        if (Time.timeScale == 0) return;

        bool isSearching = GameManager.Instance.currentPhase == GamePhase.Searching;
        
        // 设置可见性
        if (sr != null) sr.enabled = isSearching;
        if (light2D != null) light2D.enabled = isSearching;

        if (!isSearching) {
            return;
        }

        UpdatePosition(false);

        if (Input.GetMouseButtonDown(0)) {
            DetectMask();
        }
    }

    void UpdatePosition(bool instant) {
        Vector3 mousePos = cam.ScreenToWorldPoint(Input.mousePosition);
        mousePos.z = 0;

        if (instant) {
            transform.position = mousePos;
        } else {
            transform.position = Vector3.Lerp(transform.position, mousePos, Time.deltaTime * followSpeed);
        }
    }

    void DetectMask() {
        Vector3 mousePos = cam.ScreenToWorldPoint(Input.mousePosition);
        Vector2 mousePos2D = new Vector2(mousePos.x, mousePos.y);

        RaycastHit2D hit = Physics2D.Raycast(mousePos2D, Vector2.zero);
        if (hit.collider != null) {
            MaskItem mask = hit.collider.GetComponent<MaskItem>();
            if (mask != null) {
                mask.OnClicked();
            }
        }
    }
}
