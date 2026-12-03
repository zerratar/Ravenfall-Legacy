using System.Collections;
using UnityEngine;

/// <summary>
/// The clock in Lingerwick's square (a patron's piece for 7midnights, 2026-12-03): in the town where it is always
/// midnight, the clock strikes midnight now and then, and has lost count of how many times tonight. It only strikes
/// while the camera is near and the Silly surprises setting is on; the words are the effect words over the clock.
/// Placed by tools/tower/tower-add-tributes.cs and the Lingerwick build script.
/// </summary>
public sealed class MidnightClock : MonoBehaviour
{
    [Tooltip("The least and the most minutes between two strikes.")]
    public float MinMinutes = 4f, MaxMinutes = 8f;
    [Tooltip("How near the camera must be, metres.")]
    public float Hearing = 70f;
    [Tooltip("How high over the clock's foot the words come from.")]
    public float Height = 3.2f;

    private static readonly Color Bell = new Color(0.62f, 0.95f, 0.88f);
    private float next;
    private int struck;
    private Transform mouth;

    private void OnEnable()
    {
        next = Time.time + Random.Range(40f, 90f);
        if (!mouth)
        {
            mouth = new GameObject("Bell").transform;
            mouth.SetParent(transform, false);
            mouth.localPosition = Vector3.up * Height;
        }
    }

    private void Update()
    {
        if (Time.time < next) return;
        next = Time.time + Random.Range(MinMinutes, MaxMinutes) * 60f;
        var cam = Camera.main;
        if (!cam || (cam.transform.position - transform.position).sqrMagnitude > Hearing * Hearing) return;
        StartCoroutine(Strike());
    }

    private IEnumerator Strike()
    {
        for (var i = 0; i < 3; ++i)
        {
            SillySurprises.Say(mouth, Localization.UI_FLOAT_BONG, Bell, 1.2f);
            yield return new WaitForSeconds(1.1f);
        }
        // the seventh midnight tonight, it says; it said so last time too
        struck = struck % 7 + 1;
        SillySurprises.Say(mouth, struck == 7 ? Localization.UI_FLOAT_MIDNIGHT_SEVENTH : Localization.UI_FLOAT_MIDNIGHT_AGAIN, Bell, 1.8f);
    }
}
