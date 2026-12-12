using DG.Tweening;
using UnityEngine;

namespace ScrewJam.Marketing
{
    public sealed class MarketingHandView : MonoBehaviour
    {
        [Tooltip("Moved to the pointer, scaled and turned; its pivot is the fingertip.")]
        [SerializeField] private RectTransform _rect;
        [Tooltip("Where the fingertip sits from the pointer, in screen pixels.")]
        [SerializeField] private Vector2 _offset = new Vector2(0f, 5f);
        [Tooltip("Scale while the pointer is held down.")]
        [SerializeField, Range(0.5f, 1f)] private float _heldScale = 0.8f;
        [Tooltip("Degrees the hand turns clockwise while the pointer is held down.")]
        [SerializeField, Range(0f, 45f)] private float _heldAngle = 8f;
        [Tooltip("Seconds into the held pose.")]
        [SerializeField, Min(0f)] private float _pressSeconds = 0.08f;
        [Tooltip("Seconds back to rest.")]
        [SerializeField, Min(0f)] private float _releaseSeconds = 0.1f;

        /// <summary>Whether the hand shows; set from the game config, and toggled with H.</summary>
        public static bool Shown { get; set; } = true;

        private Canvas _canvas;
        private Sequence _pose;

        private void Awake()
        {
            _canvas = GetComponentInParent<Canvas>();
        }

        private void OnDestroy()
        {
            _pose?.Kill();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.H))
                Shown = !Shown;

            Vector2 position = Input.mousePosition;
            _canvas.enabled = Shown && position.x >= 0f && position.y >= 0f &&
                position.x < Screen.width && position.y < Screen.height;
            _rect.position = position + _offset;

            if (_canvas.enabled && Input.GetMouseButtonDown(0))
                Press();
            else if (Input.GetMouseButtonUp(0))
                Release();
        }

        private void Press() => TweenTo(_heldScale, -_heldAngle, _pressSeconds, Ease.OutQuad);

        private void Release() => TweenTo(1f, 0f, _releaseSeconds, Ease.OutBack);

        // Unscaled, so the hand still moves when the creative's time scale slows the game.
        private void TweenTo(float scale, float angle, float seconds, Ease ease)
        {
            _pose?.Kill();
            _pose = DOTween.Sequence()
                           .Join(_rect.DOScale(scale, seconds).SetEase(ease))
                           .Join(_rect.DOLocalRotate(new Vector3(0f, 0f, angle), seconds).SetEase(ease))
                           .SetUpdate(true)
                           .SetLink(gameObject);
        }
    }
}
