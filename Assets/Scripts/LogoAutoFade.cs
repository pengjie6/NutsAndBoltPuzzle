using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 局内 logo 自动淡出：关卡开始后短暂展示一段时间，再平滑淡出并隐藏自己，
/// 避免在多排柱子等关卡里一直挡住游戏内容。
/// 每个场景 Canvas 重新创建（切关 / 重开）时会重新展示一次。
/// 全程不接收鼠标或触摸点击，不会阻挡游戏操作。
/// </summary>
public class LogoAutoFade : MonoBehaviour
{
    [Tooltip("完整展示时长（秒）")]
    public float showDuration = 2.2f;

    [Tooltip("淡出过渡时长（秒）")]
    public float fadeDuration = 0.6f;

    private CanvasGroup group;
    private float timer;

    private void Awake()
    {
        EnsureSetup();
    }

    private void OnEnable()
    {
        EnsureSetup();
        timer = 0f;
        if (group != null)
        {
            group.alpha = 1f;
        }
    }

    private void EnsureSetup()
    {
        if (group == null)
        {
            group = GetComponent<CanvasGroup>();
            if (group == null)
            {
                group = gameObject.AddComponent<CanvasGroup>();
            }
        }

        group.interactable = false;
        group.blocksRaycasts = false;

        Image[] images = GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            if (images[i] != null)
            {
                images[i].raycastTarget = false;
            }
        }
    }

    private void Update()
    {
        timer += Time.unscaledDeltaTime;

        if (timer <= showDuration)
        {
            return;
        }

        float t = fadeDuration <= 0.01f ? 1f : Mathf.Clamp01((timer - showDuration) / fadeDuration);
        if (group != null)
        {
            group.alpha = Mathf.Clamp01(1f - t);
        }

        if (t >= 1f)
        {
            gameObject.SetActive(false);
        }
    }
}
