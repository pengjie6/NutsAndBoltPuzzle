using UnityEngine;

public enum AdState
{
    None,
    Undo,
    Slot
}

/// <summary>
/// 抖音广告适配管理器（原第三方聚合广告逻辑已替换为抖音 TTSDK 广告）。
/// 保留 ISManager 类名、脚本文件路径与公开方法签名，确保 Loader 场景里的组件引用、
/// LevelManager 的「撤回 / 加柱子」激励奖励以及场景按钮绑定都能继续正常工作。
/// </summary>
public class ISManager : MonoBehaviour
{
    public static ISManager instance;

    public bool canShowAds = true, isTesting;
    public bool isInterstitialAdsLoaded, isRewardedAdsLoaded;
    public float timeGap;
    public AdState adState;

    private bool isShowingRewarded;

    private void Awake()
    {
        if (instance == null || instance == this)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        if (timeGap > 0f)
        {
            timeGap = Mathf.Max(0f, timeGap - Time.unscaledDeltaTime);
        }
        canShowAds = timeGap <= 0f;
    }

    public void ResetAdsTimeLimit(float val) => timeGap = val;

    /// <summary>
    /// 播放抖音激励视频。看完后才执行 UndoCallBack / NewPoleCallBack 发放奖励。
    /// 游戏暂停与时间恢复由 TikTokPlatform 内部处理。
    /// </summary>
    public void ShowRewardedVideo()
    {
        if (isShowingRewarded)
        {
            Debug.LogWarning("[抖音广告] 激励视频正在播放或加载中，请勿重复点击");
            return;
        }

        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            Debug.LogWarning("[抖音广告] 当前无网络连接，无法播放激励视频");
            return;
        }

        AdManager adManager = AdManager.Instance;
        if (adManager == null)
        {
            Debug.LogError("[抖音广告] 场景里没有 AdManager，请从 Loader 场景启动游戏");
            return;
        }

        AdState rewardType = adState;
        isShowingRewarded = true;
        adManager.ShowRewardedVideoAd(
            () =>
            {
                isShowingRewarded = false;
                GrantReward(rewardType);
            },
            (reason) =>
            {
                isShowingRewarded = false;
                adState = AdState.None;
                Debug.LogWarning($"[抖音广告] 激励视频未获得奖励：{reason}");
            });
    }

    /// <summary>
    /// 播放抖音插屏广告。启动 15 秒冷却与两次展示间隔 30 秒限制由 TikTokPlatform 统一控制。
    /// </summary>
    public void ShowInterstitialAds()
    {
        AdManager adManager = AdManager.Instance;
        if (adManager == null)
        {
            Debug.LogWarning("[抖音广告] AdManager 未就绪，本次跳过插屏广告");
            return;
        }

        adManager.ShowInterstitialAd();
        timeGap = 30f;
    }

    // 第三方 Banner 已移除；保留空实现以兼容可能存在的旧方法绑定，不再调用任何非抖音广告。
    public void ShowBannerAds() { }
    public void LoadBannerAds() { }
    public void HideBannerAds() { }

    // 抖音激励/插屏实例由 TikTokPlatform 内部自动预创建，无需手动 Load。
    public void LoadInterstitialAds() { }

    public void RewardCallBacks()
    {
        GrantReward(adState);
    }

    private void GrantReward(AdState rewardType)
    {
        adState = AdState.None;
        if (LevelManager.instance == null)
        {
            Debug.LogWarning("[抖音广告] 当前关卡 LevelManager 不存在，本次奖励未发放");
            return;
        }

        switch (rewardType)
        {
            case AdState.Slot:
                LevelManager.instance.NewPoleCallBack();
                break;
            case AdState.Undo:
                LevelManager.instance.UndoCallBack();
                break;
        }
    }
}
