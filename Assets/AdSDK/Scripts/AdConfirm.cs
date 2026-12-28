using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 激励广告弹窗
/// </summary>
public class AdConfirm : MonoBehaviour
{
    private static AdConfirm instance;

    [SerializeField] private Button btnClose;
    [SerializeField] private Button btnConfirm;
    private Action onCompleted;
    private bool listenersBound;
    private bool isShowingAd;

    public static void Show(Action callBack)
    {
        if (instance == null)
        {
            // 优先复用当前场景 Canvas 下已存在的 AdConfirm（含未激活实例），
            // 避免关卡里已有面板时又重复实例化一个导致重叠或事件丢失。
            instance = FindObjectOfType<AdConfirm>(true);
        }

        if (instance == null)
        {
            // 加载 AdConfirm 预制体
            GameObject prefab = Resources.Load<GameObject>("AdConfirm");
            if (prefab == null)
            {
                Debug.LogError("AdConfirm 预制体未找到，请确保其位于 Resources 文件夹中。");
                return;
            }

            // 实例化 AdConfirm
            GameObject adConfirmInstance = Instantiate(prefab);
            instance = adConfirmInstance.GetComponent<AdConfirm>();

            if (instance == null)
            {
                Debug.LogError("AdConfirm 脚本未附加到预制体上，请检查预制体设置。");
                Destroy(adConfirmInstance);
                return;
            }
        }

        // 场景里的 AdConfirm 默认未激活，Awake 不会执行，这里补绑按钮事件
        instance.EnsureListeners();
        instance.isShowingAd = false;
        // 设置回调并显示弹窗
        instance.onCompleted = callBack;
        instance.gameObject.SetActive(true);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        EnsureListeners();
    }

    private void EnsureListeners()
    {
        if (listenersBound) return;
        listenersBound = true;
        btnClose?.onClick.AddListener(OnClose);
        btnConfirm?.onClick.AddListener(OnConfirm);
    }


    private void OnClose()
    {
        onCompleted = null;
        this.gameObject.SetActive(false);
    }

    void OnConfirm()
    {
        if (isShowingAd) return;
        isShowingAd = true;
#if UNITY_EDITOR
        isShowingAd = false;
        onCompleted?.Invoke();
        this.OnClose();
#else
        if (AdManager.Instance == null)
        {
            isShowingAd = false;
            Debug.LogError("[广告] 场景里没有 AdManager，无法播放广告");
            OnAdError("广告服务未初始化");
            return;
        }
        AdManager.Instance.ShowRewardedVideoAd(OnAdWatched, OnAdError);
#endif
    }

    private void OnAdWatched()
    {
        isShowingAd = false;
        Debug.Log("广告观看完成");
        onCompleted?.Invoke();
        OnClose();
    }

    private void OnAdError(string errorMessage)
    {
        isShowingAd = false;
        Debug.LogError($"广告播放失败: {errorMessage}");
        // 加载 AdError 预制体
        GameObject adErrorPrefab = Resources.Load<GameObject>("AdError");
        if (adErrorPrefab != null)
        {
            // 实例化 AdError
            GameObject adErrorInstance = Instantiate(adErrorPrefab, transform.position, Quaternion.identity);
            // 1 秒后销毁实例
            Destroy(adErrorInstance, 1.5f);
        }
        else
        {
            Debug.LogError("AdError 预制体未找到，请确保其位于 Resources 文件夹中。");
        }
    }
}
