using UnityEngine;

public class PlayerStamina : MonoBehaviour
{
    [SerializeField] float maxStamina = 100f;
    [SerializeField] float sprintDrainRate = 25f;
    [SerializeField] float jumpCost = 30f;
    [SerializeField] float regenRate = 20f;
    [SerializeField] float regenDelay = 0.5f;
    [SerializeField] float minSprintThreshold = 15f;
    [SerializeField, Range(0f, 1f)] float exhaustedRecoveryRatio = 0.5f;

    public float CurrentStamina { get; private set; }
    public float MaxStamina => maxStamina;
    public float Percent => CurrentStamina / maxStamina;
    public bool IsExhausted { get; private set; }
    public bool CanSprint => !IsExhausted && CurrentStamina > 0f;
    public bool CanStartSprint => !IsExhausted && CurrentStamina >= minSprintThreshold;
    public bool CanJump => !IsExhausted && CurrentStamina >= jumpCost;

    public bool IsSprinting { get; set; }

    float regenTimer;

    void Start()
    {
        CurrentStamina = maxStamina;
    }

    void Update()
    {
        if (IsSprinting && CurrentStamina > 0f)
        {
            CurrentStamina -= sprintDrainRate * Time.deltaTime;
            regenTimer = 0f;
            if (CurrentStamina <= 0f)
            {
                CurrentStamina = 0f;
                IsSprinting = false;
            }
        }
        else if (!IsSprinting)
        {
            regenTimer += Time.deltaTime;
            if (regenTimer >= regenDelay)
                CurrentStamina = Mathf.Min(CurrentStamina + regenRate * Time.deltaTime, maxStamina);
        }

        if (CurrentStamina <= 0f)
            IsExhausted = true;
        else if (Percent >= exhaustedRecoveryRatio)
            IsExhausted = false;
    }

    public void ConsumeJump()
    {
        CurrentStamina = Mathf.Max(CurrentStamina - jumpCost, 0f);
        regenTimer = 0f;
    }
}
