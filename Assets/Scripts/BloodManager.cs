
using System;
using TMPro;
using UnityEngine;

public class BloodManager : MonoBehaviour
{
    public static BloodManager Instance { get; private set; }

    [Header("Kan Deðerleri")]
    [Min(0)]
    public int startBlood = 0;

    [Min(0.1f)]
    public float bloodMultiplier = 1f;

    [Header("UI Baðlantýsý")]
    public TMP_Text bloodCountText;

    public int CurrentBlood { get; private set; }

    public event Action<int> OnBloodChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        CurrentBlood = Mathf.Max(0, startBlood);
    }

    private void OnEnable()
    {
        RefreshUI();
    }

    private void Start()
    {
        RefreshUI();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void AddBlood(int baseAmount)
    {
        if (baseAmount <= 0)
            return;

        float multiplier = Mathf.Max(0.1f, bloodMultiplier);

        double calculatedAmount = baseAmount * (double)multiplier;

        int gained = (int)Math.Min(
            int.MaxValue,
            Math.Max(1d, Math.Round(calculatedAmount))
        );

        int previousBlood = CurrentBlood;

        CurrentBlood = (int)Math.Min(
            int.MaxValue,
            (long)CurrentBlood + gained
        );

        int actualGained = CurrentBlood - previousBlood;

        if (actualGained <= 0)
            return;

        RefreshUI();

        OnBloodChanged?.Invoke(CurrentBlood);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RegisterGoldEarned(actualGained);
        }
    }

    public bool SpendBlood(int amount)
    {
        if (amount <= 0)
            return true;

        if (CurrentBlood < amount)
            return false;

        CurrentBlood -= amount;

        RefreshUI();

        OnBloodChanged?.Invoke(CurrentBlood);

        return true;
    }

    public void RefreshUI()
    {
        if (bloodCountText != null)
        {
            bloodCountText.text = CurrentBlood.ToString();
        }
    }
}
