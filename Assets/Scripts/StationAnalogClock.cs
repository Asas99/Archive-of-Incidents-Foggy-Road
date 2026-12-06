using UnityEngine;

/// <summary>A continuously moving, pause-aware analogue clock. Both hands point up at twelve.</summary>
public sealed class StationAnalogClock : MonoBehaviour
{
    public Transform hourHand, minuteHand;
    [Range(0, 23)] public int startHour = 10;
    [Range(0, 59)] public int startMinute = 10;
    [Min(0)] public float gameSecondsPerRealSecond = 60;
    public Vector3 rotationAxis = Vector3.forward;
    double seconds;
    public double TimeOfDaySeconds => seconds;

    void Awake()
    {
        SetTime(startHour, startMinute);
    }
    void Update() { AdvanceSeconds(Time.deltaTime * gameSecondsPerRealSecond); }
    public void SetTime(int hours, int minutes, double second = 0)
    {
        seconds = ((hours * 3600d + minutes * 60d + second) % 86400 + 86400) % 86400;
        ApplyHands();
    }
    public void AdvanceSeconds(double gameSeconds)
    {
        seconds = ((seconds + gameSeconds) % 86400 + 86400) % 86400;
        ApplyHands();
    }
    void ApplyHands()
    {
        if (hourHand) hourHand.localRotation = Quaternion.AngleAxis(-(float)(seconds % 43200 / 120), rotationAxis);
        if (minuteHand) minuteHand.localRotation = Quaternion.AngleAxis(-(float)(seconds % 3600 / 10), rotationAxis);
    }
}
