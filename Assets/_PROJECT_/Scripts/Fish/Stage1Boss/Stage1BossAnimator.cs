
using System.Collections;
using UnityEngine;

public class Stage1BossAnimator : MonoBehaviour
{
    // Fields
    [SerializeField] private GameObject _lowerJaw;
    [SerializeField] private Transform _lowerJawPivot;
    [SerializeField] private GameObject _head;
    [SerializeField] private Transform _headPivot;
    [SerializeField] private GameObject _eyes;
    [SerializeField] private GameObject _leftFrontFlipper;
    [SerializeField] private Transform _leftFrontFlipperPivot;
    [SerializeField] private GameObject _rightFrontFlipper;
    [SerializeField] private Transform _rightFrontFlipperPivot;
    [SerializeField] private GameObject _leftBackFlipper;
    [SerializeField] private Transform _leftBackFlipperPivot;
    [SerializeField] private GameObject _rightBackFlipper;
    [SerializeField] private Transform _rightBackFlipperPivot;

    [SerializeField, Min(0.01f)] public float _jawOpeningDuration = 0.35f;

    private static  Quaternion LowerJawOpening = Quaternion.Euler(20f, 0f, 0f);
    private static Quaternion HeadOpening = Quaternion.Euler(-10f, 0f, 0f);

    [SerializeField, Min(0f)] private float _jawOpenHoldDuration = 0.25f;

    private bool _jawAnimating;

    public void Fire()
    {
        if (_jawAnimating)
            return;

        if (_lowerJaw == null || _head == null || _lowerJawPivot == null || _headPivot == null)
            return;

        _jawAnimating = true;
        StartCoroutine(OpenJaw());
    }

    private IEnumerator OpenJaw()
    {
        Transform lowerJaw = _lowerJaw.transform;
        Transform head = _head.transform;
        Vector3 lowerJawOffset = Quaternion.Inverse(_lowerJawPivot.rotation) * (lowerJaw.position - _lowerJawPivot.position);
        Vector3 headOffset = Quaternion.Inverse(_headPivot.rotation) * (head.position - _headPivot.position);
        Quaternion lowerJawStart = Quaternion.Inverse(_lowerJawPivot.rotation) * lowerJaw.rotation;
        Quaternion headStart = Quaternion.Inverse(_headPivot.rotation) * head.rotation;
        Transform eyes = _eyes != null ? _eyes.transform : null;
        // Child eyes already inherit the head's motion.
        bool animateEyes = eyes != null && !eyes.IsChildOf(head);
        Quaternion inverseHeadPivotRotation = Quaternion.Inverse(_headPivot.rotation);
        Vector3 eyesOffset = animateEyes
            ? inverseHeadPivotRotation * (eyes.position - _headPivot.position)
            : Vector3.zero;
        Quaternion eyesStart = animateEyes ? inverseHeadPivotRotation * eyes.rotation : Quaternion.identity;
        float duration = Mathf.Max(0.01f, _jawOpeningDuration);

        float hold = Mathf.Max(0f, _jawOpenHoldDuration);
        float totalDuration = 2f * duration + hold;
        float elapsed = 0f;
        while (true)
        {
            float opening = Mathf.Min(elapsed, totalDuration - elapsed) / duration;
            float progress = Mathf.SmoothStep(0f, 1f, opening);
            Quaternion headOpening = Quaternion.Slerp(Quaternion.identity, HeadOpening, progress);
            RotateAroundPivot(head, _headPivot, headOffset, headStart, headOpening);
            RotateAroundPivot(lowerJaw, _lowerJawPivot, lowerJawOffset, lowerJawStart, Quaternion.Slerp(Quaternion.identity, LowerJawOpening, progress));

            if (animateEyes)
                RotateAroundPivot(eyes, _headPivot, eyesOffset, eyesStart, headOpening);

            if (elapsed >= totalDuration)
            {
                _jawAnimating = false;
                yield break;
            }

            yield return null;
            elapsed = Mathf.Min(elapsed + Time.deltaTime, totalDuration);
        }
    }

    private static void RotateAroundPivot(Transform part, Transform pivot, Vector3 offset, Quaternion startRotation, Quaternion opening)
    {
        Quaternion rotation = pivot.rotation * opening;
        part.SetPositionAndRotation(pivot.position + rotation * offset, rotation * startRotation);
    }
}
