using UnityEngine;
using UnityEngine.UI;

public class StaminaBarUI : MonoBehaviour
{
    [SerializeField] PlayerStamina stamina;
    [SerializeField] Image fillImage;
    [SerializeField] float smoothSpeed = 8f;
    [SerializeField] Color fullColor = new(0.3f, 0.8f, 0.3f);
    [SerializeField] Color midColor = new(0.9f, 0.8f, 0.2f);
    [SerializeField] Color lowColor = new(0.9f, 0.2f, 0.2f);

    float displayPercent = 1f;

    void Start()
    {
        if (stamina != null)
            displayPercent = stamina.Percent;
    }

    void Update()
    {
        if (stamina == null || fillImage == null) return;

        displayPercent = Mathf.MoveTowards(displayPercent, stamina.Percent, smoothSpeed * Time.deltaTime);
        fillImage.fillAmount = displayPercent;

        if (displayPercent > 0.5f)
            fillImage.color = Color.Lerp(midColor, fullColor, (displayPercent - 0.5f) * 2f);
        else
            fillImage.color = Color.Lerp(lowColor, midColor, displayPercent * 2f);
    }
}
