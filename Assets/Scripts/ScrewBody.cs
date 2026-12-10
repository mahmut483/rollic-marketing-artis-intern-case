using UnityEngine;
using DG.Tweening;
using System.Collections.Generic;
using System.Linq;


public class ScrewBody : MonoBehaviour
{
    public void Unscrew()
    {
        float screwOffsetY = Settings.Instance.screwUnscrewOffsetY;
        float targetY = transform.position.y + screwOffsetY;

        float unscrewDuration = Settings.Instance.screwUnscrewDuration;
        float screwMoveDuration = Settings.Instance.screwMoveDuration;
        // float screwRotateSpeed = 10f;

        Transform body = transform;
        Transform screwTransform = body.parent;

        float elapsedTime = 0f;

        body.DOMoveY(targetY, unscrewDuration)
            .SetEase(Ease.Linear)
            .OnUpdate(() =>
            {
                elapsedTime += Time.deltaTime;
                float step = elapsedTime / unscrewDuration;

                body.eulerAngles = Vector3.LerpUnclamped(Vector3.zero, Vector3.forward * 360, step);

                GetComponent<CircleCollider2D>().enabled = false;
            })
            .OnComplete(() =>
            {
                // screwTransform.gameObject.SetActive(false);

                var sprites = GetComponentsInChildren<SpriteRenderer>().ToList();

                foreach (var sprite in sprites)
                {
                    sprite.DOFade(0f, 0.25f).SetDelay(0.075f)
                    .OnComplete(() =>
                    {
                        transform.parent.gameObject.SetActive(false);
                    });
                }
                // screwTransform.DOMoveY(-20f, screwMoveDuration).SetDelay(0.1f);
            });
    }
}
