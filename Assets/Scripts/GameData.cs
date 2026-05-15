using UnityEngine;

public enum GamePhase { Start, Observing, Blackout, Searching, GameOver }
public enum MaskType { Joy, Anger, Sorrow, Fear, Surprise, Evil, Desire }
public enum GameplayMode { ModeA_StyleChange, ModeB_Darkness, ModeC_ColorChange }

[System.Serializable]
public struct MaskConfig {
    public MaskType type;
    public GameObject prefab;
    public string label;
}