using UnityEngine;
using UnityEngine.UI;

public class CoinCounterUI : MonoBehaviour
{
    [SerializeField] CoinCollector collector;
    [SerializeField] float countUpDuration = 0.3f;

    private Text displayText;
    private float displayedCount;
    private float velocity;

    void Start()
    {
        displayText = GetComponent<Text>();
        if (displayText == null)
        {
            Debug.LogError("CoinCounterUI 需要挂载在Text组件上");
        }
    }

    void Update()
    {
        if (collector == null || displayText == null) return;

        // 平滑过渡显示数字，使用SmoothDamp产生缓动效果
        displayedCount = Mathf.SmoothDamp(
            displayedCount,
            collector.CollectedCount,
            ref velocity,
            countUpDuration
        );

        displayText.text = $"金币: {Mathf.RoundToInt(displayedCount)}";
    }
}
