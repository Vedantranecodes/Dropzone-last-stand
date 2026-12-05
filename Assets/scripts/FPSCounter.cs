using TMPro;
using UnityEngine;

// DROPZONE: LAST STAND - Displays FPS twice per second in Editor and Development Builds only.
public class FPSCounter : MonoBehaviour
{
    public TMP_Text fpsText;
    public float updateInterval = 0.5f;

    int frameCount;
    float elapsed;

    void Awake()
    {
        if (fpsText == null)
            fpsText = GetComponent<TMP_Text>();

        if (!Application.isEditor && !Debug.isDebugBuild)
            gameObject.SetActive(false);
    }

    void Update()
    {
        frameCount++;
        elapsed += Time.unscaledDeltaTime;

        if (elapsed >= updateInterval)
        {
            float fps = frameCount / elapsed;
            if (fpsText != null)
                fpsText.SetText("FPS: {0}", Mathf.RoundToInt(fps));

            frameCount = 0;
            elapsed = 0f;
        }
    }
}
