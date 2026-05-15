// Assets/Scripts/Audio/MusicClipSO.cs
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[CreateAssetMenu(fileName = "Music_", menuName = "Audio/MusicClip")]
public class MusicClipSO : ScriptableObject {
    public string id;
    public AudioClip clip;
    public bool loop = true;
    [Range(0f, 1f)] public float volumeOffset = 1.0f; // Volume balance for this music
    public float fadeInDuration = 1.0f;
    public float fadeOutDuration = 1.0f;
    public float startDelay = 0f; // Delay before playing

#if UNITY_EDITOR
    private void OnValidate() {
        // Auto-generate ID from asset file name (uppercase)
        if (string.IsNullOrEmpty(id)) {
            string assetPath = AssetDatabase.GetAssetPath(this);
            if (!string.IsNullOrEmpty(assetPath)) {
                string fileName = System.IO.Path.GetFileNameWithoutExtension(assetPath);
                id = fileName.ToUpper();
            }
        }
    }
#endif
}