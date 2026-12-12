using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>The win and lose popups (art from arc-drop, in Resources/UI).</summary>
internal sealed class LevelResultScreen
{
    private const string LoseTitle = "Out of Moves!";

    private readonly GameObject root;
    private readonly Popup win;
    private readonly Popup lose;
    private readonly TMP_Text winLevel;
    private Sequence motion;

    public bool IsOpen => win.Root.activeSelf || lose.Root.activeSelf;

    public LevelResultScreen(Scene scene, Sprite loseIcon, Action onContinue, Action onRetry)
    {
        // Under the level menu (500), above the hand cursor's default.
        root = OverlayCanvas.Create("Level Result", scene, 450);
        win = new Popup(Spawn("UI/WinPopup"), "InsideRect/Bottom/Bottom_Continue/Continue_Button", onContinue);
        lose = new Popup(Spawn("UI/LosePopup"), "InsideRect/Bottom/TryAgain_Button", onRetry);
        winLevel = Find<TMP_Text>(win.Root, "InsideRect/Top/Popup_Label_Text");
        Find<TMP_Text>(lose.Root, "InsideRect/Top/Popup_Label_Complete_Text").text = LoseTitle;

        var icon = Find<Image>(lose.Root, "InsideRect/Middle/Mid/Icon");
        if (icon != null && loseIcon != null)
        {
            icon.sprite = loseIcon;
            icon.preserveAspect = true;
        }

        Hide();
    }

    public void ShowWin(int levelNumber)
    {
        if (winLevel != null)
            winLevel.text = $"Level {levelNumber}";
        Show(win);
    }

    public void ShowLose() => Show(lose);

    public void Hide()
    {
        motion?.Kill();
        win.Root.SetActive(false);
        lose.Root.SetActive(false);
    }

    public void Dispose()
    {
        motion?.Kill();
        UnityEngine.Object.Destroy(root);
    }

    private void Show(Popup popup)
    {
        Hide();
        popup.Root.SetActive(true);

        // Unscaled, like the hand cursor, so a slowed time scale in the creative does not drag it.
        motion = DOTween.Sequence().SetUpdate(true).SetLink(root);
        if (popup.Window != null)
        {
            popup.Window.localScale = Vector3.one * 0.6f;
            motion.Join(popup.Window.DOScale(1f, 0.45f).SetEase(Ease.OutBack));
        }
        if (popup.Dimmer != null)
        {
            popup.Dimmer.color = WithAlpha(popup.Dimmer.color, 0f);
            motion.Join(popup.Dimmer.DOFade(popup.DimmerAlpha, 0.25f));
        }
    }

    private GameObject Spawn(string path)
    {
        var prefab = Resources.Load<GameObject>(path);
        if (prefab == null)
            throw new InvalidOperationException($"Missing popup prefab Resources/{path}.");
        return UnityEngine.Object.Instantiate(prefab, root.transform, false);
    }

    private static T Find<T>(GameObject popup, string path) where T : Component
    {
        var child = popup.transform.Find(path);
        if (child == null)
        {
            Debug.LogWarning($"Popup {popup.name} has no {path}.", popup);
            return null;
        }
        return child.GetComponent<T>();
    }

    private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

    private sealed class Popup
    {
        public readonly GameObject Root;
        public readonly Transform Window;
        public readonly Graphic Dimmer;
        public readonly float DimmerAlpha;

        public Popup(GameObject root, string buttonPath, Action onClick)
        {
            Root = root;
            Window = root.transform.Find("InsideRect");
            Dimmer = root.transform.Find("BG")?.GetComponent<Graphic>();
            DimmerAlpha = Dimmer != null ? Dimmer.color.a : 0f;

            var button = Find<Button>(root, buttonPath) ?? root.transform.Find(buttonPath)?.GetComponentInChildren<Button>(true);
            if (button != null)
                button.onClick.AddListener(() => onClick());
            else
                Debug.LogWarning($"Popup {root.name} has no button at {buttonPath}.", root);
        }
    }
}
