using UnityEngine;
using UnityEngine.Events;

public class CoinCollector : MonoBehaviour
{
    public int CollectedCount { get; private set; }

    public UnityEvent<int> OnCountChanged;

    [SerializeField] AudioClip collectSound;
    [SerializeField] ParticleSystem collectParticles;

    private AudioSource audioSource;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
    }

    /// <summary>
    /// 由Coin.OnCollected事件调用。
    /// 增加计数、播放反馈、通知UI更新。
    /// </summary>
    public void Collect(Coin coin)
    {
        CollectedCount += coin.coinValue;
        OnCountChanged?.Invoke(CollectedCount);

        // 播放拾取音效
        if (collectSound != null && audioSource != null)
            audioSource.PlayOneShot(collectSound);

        // 播放拾取粒子
        if (collectParticles != null)
        {
            // 如果金币已销毁，在玩家位置播放粒子
            collectParticles.transform.position = transform.position;
            collectParticles.Play();
        }

        Debug.Log($"金币拾取! 当前总数: {CollectedCount}");
    }
}
