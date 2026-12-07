using UnityEngine;
using UnityEngine.UI;

namespace Week3
{
    /// <summary>
    /// On-screen FPS / frame-time / memory readout for device testing (Week 3: performance targets).
    /// Tap the label or press F1 to show or hide it. Updates twice a second to avoid GC churn.
    /// </summary>
    public class FrameStats : MonoBehaviour
    {
        [SerializeField] Text label;
        [SerializeField] bool visibleOnStart = true;
        [SerializeField] float refreshInterval = 0.5f;

        int frames;
        float elapsed;
        float worstFrame;
        bool visible;

        /// <summary>Called by the level builder.</summary>
        public void Setup(Text target)
        {
            label = target;
        }

        void Start()
        {
            SetVisible(visibleOnStart);
            Button button = label != null ? label.GetComponent<Button>() : null;
            if (button != null) button.onClick.AddListener(Toggle);
        }

        public void Toggle()
        {
            SetVisible(!visible);
        }

        void SetVisible(bool value)
        {
            visible = value;
            if (label != null) label.color = new Color(1f, 1f, 1f, value ? 0.9f : 0.15f);
            if (!value && label != null) label.text = "FPS";
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1)) Toggle();

            float dt = Time.unscaledDeltaTime;
            frames++;
            elapsed += dt;
            if (dt > worstFrame) worstFrame = dt;
            if (elapsed < refreshInterval) return;

            if (visible && label != null)
            {
                float fps = frames / elapsed;
                float averageMs = 1000f * elapsed / frames;
                long heapMb = System.GC.GetTotalMemory(false) / (1024 * 1024);
                label.text = string.Format("{0:0} FPS   {1:0.0} ms (worst {2:0.0})   heap {3} MB",
                    fps, averageMs, worstFrame * 1000f, heapMb);
            }

            frames = 0;
            elapsed = 0f;
            worstFrame = 0f;
        }
    }
}
