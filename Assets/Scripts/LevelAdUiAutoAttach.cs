using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 自动给每个关卡的公共 Canvas 补齐第一关的广告 UI：
/// cebianBtn、AdConfirm、cebianPanel。
/// （右上角「看广告领复活」jiliBtn 已按需求移除：不再生成，场景里已有的也会被清理。）
///
/// 不使用 DontDestroyOnLoad：
/// 这些对象本来就跟随各关自己的 Canvas，切关时随旧 Canvas 一起销毁、在新关 Canvas 下重新补齐，
/// 不会跨场景残留、不会重复叠加，也不会出现引用还指着上一关对象的问题。
/// </summary>
public static class LevelAdUiAutoAttach
{
    private const string CanvasName = "Canvas";
    private const string CanvasMarkerChild = "Buttons";

    private const string SideBarBtnName = "cebianBtn";
    private const string RewardBtnName = "jiliBtn";
    private const string AdConfirmName = "AdConfirm";
    private const string SideBarPanelName = "cebianPanel";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneEvent()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AttachToFirstLoadedScene()
    {
        EnsureAdUiInScene(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureAdUiInScene(scene);
    }

    private static void EnsureAdUiInScene(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded)
        {
            return;
        }

        Transform canvas = FindLevelCanvas(scene);
        if (canvas == null)
        {
            // Loader、大地图等非关卡场景没有带 Buttons 的公共 Canvas，会自动跳过。
            return;
        }

        // jiliBtn（看广告领复活）已移除：如果场景里还残留同名子物体（含未激活的），一律清理掉。
        RemoveRewardButtons(canvas);

        // 第一关本身已经有这三个对象，保持原样、不重复生成。
        if (canvas.Find(SideBarBtnName) != null &&
            canvas.Find(AdConfirmName) != null &&
            canvas.Find(SideBarPanelName) != null)
        {
            return;
        }

        // 先创建侧边栏按钮，再创建两个弹窗，最后按顺序排到 Canvas 子物体末尾，和第一关一致。
        bool newSideBarBtn = EnsureChild(canvas, SideBarBtnName, out GameObject sideBarBtn, true);
        bool newAdConfirm = EnsureChild(canvas, AdConfirmName, out GameObject adConfirm, false);
        bool newSideBarPanel = EnsureChild(canvas, SideBarPanelName, out GameObject sideBarPanel, false);

        sideBarBtn.transform.SetAsLastSibling();
        adConfirm.transform.SetAsLastSibling();
        sideBarPanel.transform.SetAsLastSibling();

        if (newSideBarBtn)
        {
            // 与第一关覆盖值完全一致：左侧居中，x = 53。
            ApplyRect(sideBarBtn, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(53f, 0f), new Vector2(100f, 100f));
            BindOpenOnClick(sideBarBtn, sideBarPanel);
        }

        if (newAdConfirm)
        {
            ApplyFullStretch(adConfirm);
            adConfirm.SetActive(false);
        }

        if (newSideBarPanel)
        {
            ApplyFullStretch(sideBarPanel);
            sideBarPanel.SetActive(false);
        }
    }

    private static Transform FindLevelCanvas(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            GameObject root = roots[i];
            if (root == null || root.name != CanvasName)
            {
                continue;
            }

            Canvas canvasComponent = root.GetComponent<Canvas>();
            if (canvasComponent != null && root.transform.Find(CanvasMarkerChild) != null)
            {
                return root.transform;
            }
        }

        return null;
    }

    private static bool EnsureChild(Transform parent, string prefabName, out GameObject instance, bool active)
    {
        Transform existing = parent.Find(prefabName);
        if (existing != null)
        {
            instance = existing.gameObject;
            return false;
        }

        GameObject prefab = Resources.Load<GameObject>(prefabName);
        if (prefab == null)
        {
            Debug.LogError($"[关卡UI补齐] Resources 中找不到预制体：{prefabName}");
            instance = null;
            return false;
        }

        instance = Object.Instantiate(prefab, parent, false);
        instance.name = prefabName;
        instance.SetActive(active);
        return true;
    }

    private static void RemoveRewardButtons(Transform canvas)
    {
        for (int i = canvas.childCount - 1; i >= 0; i--)
        {
            Transform child = canvas.GetChild(i);
            if (child != null && child.name == RewardBtnName)
            {
                Object.Destroy(child.gameObject);
            }
        }
    }

    private static void ApplyFullStretch(GameObject target)
    {
        if (target == null) return;
        ApplyRect(target, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
    }

    private static void ApplyRect(GameObject target, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        RectTransform rect = target.GetComponent<RectTransform>();
        if (rect == null)
        {
            return;
        }

        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.sizeDelta = sizeDelta;
        rect.localPosition = Vector3.zero;
        rect.anchoredPosition = anchoredPosition;
    }

    private static void BindOpenOnClick(GameObject buttonObject, GameObject targetPanel)
    {
        if (buttonObject == null || targetPanel == null)
        {
            return;
        }

        Button button = buttonObject.GetComponent<Button>();
        if (button == null)
        {
            Debug.LogWarning($"[关卡UI补齐] {buttonObject.name} 上没有 Button 组件，无法绑定点击事件。");
            return;
        }

        // 关闭预制体自带的持久化监听（它指向的是预制体资源，而不是当前场景实例），
        // 改成直接打开当前场景 Canvas 下的对应面板，行为与第一关手动重绑一致。
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
        {
            button.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
        }

        button.onClick.AddListener(() =>
        {
            if (targetPanel != null)
            {
                targetPanel.SetActive(true);
            }
        });
    }
}
