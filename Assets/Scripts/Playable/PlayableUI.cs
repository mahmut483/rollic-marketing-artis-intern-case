using System;
using DG.Tweening;
using ScrewJam.Marketing;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The playable's screen layer: the Play Now button, the hint hand and the end card. The button and the
/// card reuse the arc-drop win popup (Resources/UI), the hand is the creative's hand cursor.
/// </summary>
internal sealed class PlayableUI
{
    private const string ButtonPath = "InsideRect/Bottom/Bottom_Continue/Continue_Button";
    private const float CtaScale = 0.8f;
    private const float HandHeldScale = 0.8f;
    private const float HandHeldAngle = 8f;
    private const float EndCardScale = 1.2f;
    private const float TitleDrop = 60f;      // from the ribbon down into the panel
    private const float SubtitleDrop = 70f;

    // The end card in warm orange, the complement of the purple backdrop: a plain panel, no ribbon.
    private static readonly (string path, Color color)[] EndCardColors =
    {
        ("InsideRect/Popup_Border/Popup_In_Dark", new Color(0.85f, 0.38f, 0.04f)),
        ("InsideRect/Popup_Border/Popup_In", new Color(1f, 0.6f, 0.1f)),
        ("InsideRect/Popup_Border/Popup_In_Line", new Color(1f, 0.8f, 0.35f)),
        (ButtonPath + "/Border/Border_Dark", new Color(0.72f, 0.3f, 0.03f)),
        (ButtonPath + "/Border/Border_Ground", new Color(0.42f, 0.16f, 0.02f)),
        (ButtonPath + "/Border/Border_Line", new Color(1f, 0.78f, 0.32f)),
    };

    private readonly GameObject root;
    private readonly RectTransform cta;
    private readonly bool showCta;
    private readonly GameObject endCard;
    private readonly Transform endCardWindow;
    private readonly Graphic endCardDimmer;
    private readonly float endCardDimmerAlpha;
    private readonly TMP_Text endCardTitle;
    private readonly TMP_Text endCardSubtitle;
    private readonly RawImage blur;
    private RenderTexture blurTexture;
    private static Material blurMaterial;
    private readonly GameObject handRoot;
    private readonly Canvas handCanvas;
    private readonly RectTransform hand;
    private readonly RectTransform counter;
    private readonly TMP_Text counterText;
    private Tween counterPunch;
    private Sequence handTap;
    private Sequence cardMotion;

    public bool EndCardShown => endCard.activeSelf;
    public bool HintShown => handCanvas != null && handCanvas.enabled;

    public PlayableUI(Scene scene, PlayableConfig config, Action openStore)
    {
        // Above the level menu (500), the result popups (450) and the hand cursor.
        root = OverlayCanvas.Create("Playable UI", scene, 600);
        var popup = Resources.Load<GameObject>("UI/WinPopup");

        // Play Now: always on screen under the board, pulsing.
        var ctaObject = UnityEngine.Object.Instantiate(popup.transform.Find(ButtonPath).gameObject, root.transform, false);
        ctaObject.name = "Play Now";
        cta = (RectTransform)ctaObject.transform;
        cta.anchorMin = cta.anchorMax = new Vector2(0.5f, 0f);
        cta.pivot = new Vector2(0.5f, 0.5f);
        cta.anchoredPosition = new Vector2(0f, 260f);
        cta.localScale = Vector3.one * CtaScale;
        SetLabel(ctaObject, config.ctaLabel);
        var ctaButton = ctaObject.GetComponentInChildren<Button>(true);
        if (ctaButton != null)
            ctaButton.onClick.AddListener(() => openStore());
        cta.DOScale(CtaScale * 1.08f, 0.55f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo)
           .SetUpdate(true).SetLink(ctaObject);
        showCta = config.showCtaButton;
        ctaObject.SetActive(showCta);

        // Counter: the fallen plates in the popups' cartoon font, at the top.
        if (config.showCounter)
        {
            counter = new GameObject("Counter", typeof(RectTransform)).GetComponent<RectTransform>();
            counter.SetParent(root.transform, false);
            counter.anchorMin = counter.anchorMax = new Vector2(0.5f, 1f);
            counter.anchoredPosition = new Vector2(0f, -260f);
            counter.sizeDelta = new Vector2(500f, 160f);

            counterText = UnityEngine.Object.Instantiate(
                popup.transform.Find("InsideRect/Top/Popup_Label_Text").GetComponent<TMP_Text>(), counter, false);
            counterText.name = "Count";
            Stretch(counterText.rectTransform);
            counterText.enableAutoSizing = false;
            counterText.fontSize = 120f;
            counterText.alignment = TextAlignmentOptions.Center;
            counterText.margin = Vector4.zero;
        }

        // Under the end card, the board as it was, blurred; the counter stays sharp on top of it.
        blur = new GameObject("Blur", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        blur.rectTransform.SetParent(root.transform, false);
        blur.rectTransform.SetAsFirstSibling();
        Stretch(blur.rectTransform);
        blur.raycastTarget = false;
        blur.gameObject.SetActive(false);

        // End card: the win popup retitled and recolored. A tap anywhere on it opens the store (see PlayableController).
        endCard = UnityEngine.Object.Instantiate(popup, root.transform, false);
        endCard.name = "End Card";
        endCardWindow = endCard.transform.Find("InsideRect");
        endCardDimmer = endCard.transform.Find("BG")?.GetComponent<Graphic>();
        // A light dim: the blur already sets the board back.
        endCardDimmerAlpha = endCardDimmer != null ? Mathf.Min(endCardDimmer.color.a, 0.35f) : 0f;
        foreach (var (path, color) in EndCardColors)
        {
            var layer = endCard.transform.Find(path)?.GetComponent<Graphic>();
            if (layer != null)
                layer.color = color;
            else
                Debug.LogWarning($"The end card has no layer {path}.");
        }

        endCardTitle = endCard.transform.Find("InsideRect/Top/Popup_Label_Text")?.GetComponent<TMP_Text>();
        endCardSubtitle = FindText(endCard, "Popup_Label_Complete_Text");

        // No ribbon: the title and the line under it sit in the panel, above the button.
        foreach (var ribbon in new[] { "InsideRect/Top/Popup_Label_Shadow", "InsideRect/Top/Popup_Label_Border" })
            endCard.transform.Find(ribbon)?.gameObject.SetActive(false);
        if (endCardTitle != null)
            endCardTitle.rectTransform.anchoredPosition += new Vector2(0f, -TitleDrop);
        if (endCardSubtitle != null)
            endCardSubtitle.rectTransform.anchoredPosition += new Vector2(0f, -SubtitleDrop);
        var cardButton = endCard.transform.Find(ButtonPath);
        if (cardButton != null)
        {
            SetLabel(cardButton.gameObject, config.endCardButton);
            cardButton.DOScale(1.06f, 0.55f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo)
                      .SetUpdate(true).SetLink(cardButton.gameObject);
        }
        endCard.SetActive(false);

        // Hint hand: the cursor's hand, posed by code instead of following the pointer.
        var handPrefab = Resources.Load<GameObject>("Marketing/MarketingHandCanvas");
        if (handPrefab != null)
        {
            handRoot = UnityEngine.Object.Instantiate(handPrefab);
            handRoot.name = "Playable Hint Hand";
            SceneManager.MoveGameObjectToScene(handRoot, scene);
            var view = handRoot.GetComponentInChildren<MarketingHandView>(true);
            if (view != null)
                UnityEngine.Object.DestroyImmediate(view);
            handCanvas = handRoot.GetComponentInChildren<Canvas>(true);
            handCanvas.sortingOrder = 550;
            hand = FindRect(handRoot, "Pointer");
            handCanvas.enabled = false;
        }
    }

    public void ShowPlaying()
    {
        cardMotion?.Kill();
        endCard.SetActive(false);
        blur.gameObject.SetActive(false);
        ReleaseBlur();
        cta.gameObject.SetActive(showCta);
        HideHint();
    }

    /// <summary>Shows dropped/total; bumped, it pops like a cartoon score.</summary>
    public void SetCounter(int dropped, int total, bool bump)
    {
        if (counter == null)
            return;

        counterText.text = $"{dropped}/{total}";
        if (!bump)
            return;

        counterPunch?.Kill(true);
        counter.localScale = Vector3.one;
        counterPunch = counter.DOPunchScale(Vector3.one * 0.3f, 0.4f, 6, 0.6f).SetUpdate(true).SetLink(counter.gameObject);
    }

    public void ShowHint(Vector2 screenPosition)
    {
        if (hand == null)
            return;

        hand.position = screenPosition + new Vector2(0f, 5f);
        if (handCanvas.enabled)
            return;

        handCanvas.enabled = true;
        hand.localScale = Vector3.one;
        hand.localEulerAngles = Vector3.zero;
        handTap = DOTween.Sequence()
            .Append(hand.DOScale(HandHeldScale, 0.12f).SetEase(Ease.OutQuad))
            .Join(hand.DOLocalRotate(new Vector3(0f, 0f, -HandHeldAngle), 0.12f).SetEase(Ease.OutQuad))
            .Append(hand.DOScale(1f, 0.18f).SetEase(Ease.OutBack))
            .Join(hand.DOLocalRotate(Vector3.zero, 0.18f).SetEase(Ease.OutBack))
            .AppendInterval(0.55f)
            .SetLoops(-1)
            .SetUpdate(true)
            .SetLink(handRoot);
    }

    public void HideHint()
    {
        if (!HintShown)
            return;

        handTap?.Kill();
        handCanvas.enabled = false;
    }

    /// <summary>Opens the end card over a blurred copy of what the camera shows now.</summary>
    public void ShowEndCard(string title, string subtitle, Camera boardCamera)
    {
        HideHint();
        CaptureBlur(boardCamera);
        cta.gameObject.SetActive(false);
        if (endCardTitle != null)
            endCardTitle.text = title;
        if (endCardSubtitle != null)
            endCardSubtitle.text = subtitle;

        endCard.SetActive(true);
        cardMotion?.Kill();
        cardMotion = DOTween.Sequence().SetUpdate(true).SetLink(root);
        if (endCardWindow != null)
        {
            endCardWindow.localScale = Vector3.one * 0.6f * EndCardScale;
            cardMotion.Join(endCardWindow.DOScale(EndCardScale, 0.45f).SetEase(Ease.OutBack));
        }
        if (endCardDimmer != null)
        {
            endCardDimmer.color = new Color(endCardDimmer.color.r, endCardDimmer.color.g, endCardDimmer.color.b, 0f);
            cardMotion.Join(endCardDimmer.DOFade(endCardDimmerAlpha, 0.25f));
        }
        if (blur.texture != null)
        {
            blur.gameObject.SetActive(true);
            blur.color = new Color(1f, 1f, 1f, 0f);
            cardMotion.Join(blur.DOFade(1f, 0.3f));
        }
    }

    // A quarter-size copy of the frame, blurred both ways a few times, each pass reaching further.
    private void CaptureBlur(Camera boardCamera)
    {
        ReleaseBlur();
        blur.texture = null;
        if (blurMaterial == null)
            blurMaterial = Resources.Load<Material>("PlayableBlur");
        if (boardCamera == null || blurMaterial == null)
            return;

        var shot = RenderTexture.GetTemporary(Mathf.Max(1, Screen.width / 2), Mathf.Max(1, Screen.height / 2), 24);
        RenderTexture previous = boardCamera.targetTexture;
        boardCamera.targetTexture = shot;
        boardCamera.Render();
        boardCamera.targetTexture = previous;

        int width = Mathf.Max(1, Screen.width / 4), height = Mathf.Max(1, Screen.height / 4);
        blurTexture = new RenderTexture(width, height, 0);
        var pass = RenderTexture.GetTemporary(width, height, 0);
        Graphics.Blit(shot, blurTexture);
        RenderTexture.ReleaseTemporary(shot);
        for (int i = 1; i <= 4; i++)
        {
            blurMaterial.SetVector("_Direction", new Vector4(i, 0f));
            Graphics.Blit(blurTexture, pass, blurMaterial);
            blurMaterial.SetVector("_Direction", new Vector4(0f, i));
            Graphics.Blit(pass, blurTexture, blurMaterial);
        }
        RenderTexture.ReleaseTemporary(pass);
        blur.texture = blurTexture;
    }

    private void ReleaseBlur()
    {
        if (blurTexture == null)
            return;
        blurTexture.Release();
        UnityEngine.Object.Destroy(blurTexture);
        blurTexture = null;
    }

    public void Dispose()
    {
        handTap?.Kill();
        cardMotion?.Kill();
        ReleaseBlur();
        UnityEngine.Object.Destroy(root);
        if (handRoot != null)
            UnityEngine.Object.Destroy(handRoot);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void SetLabel(GameObject button, string label)
    {
        var text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
            text.text = label;
    }

    private static TMP_Text FindText(GameObject root, string name)
    {
        foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.name == name)
                return text;
        }
        return null;
    }

    private static RectTransform FindRect(GameObject root, string name)
    {
        foreach (var rect in root.GetComponentsInChildren<RectTransform>(true))
        {
            if (rect.name == name)
                return rect;
        }
        return null;
    }
}
