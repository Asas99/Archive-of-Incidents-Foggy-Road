using UnityEngine;

[DisallowMultipleComponent]
public sealed class VenetianBlind : MonoBehaviour
{
    private enum Pose { Raised, View, Privacy }

    [Header("Parçalar")]
    [SerializeField] private Transform slats;
    [SerializeField] private Transform liftCords;
    [SerializeField] private Transform pullCord;
    [SerializeField] private Collider pullTarget;
    [SerializeField] private Transform bottomRail;
    [SerializeField] private Vector3 pullTargetPadding = new Vector3(0.38f, 0.24f, 0.52f);

    [Header("Yerleşim")]
    [SerializeField, Min(0.001f)] private float slatSpacing = 0.16f;
    [SerializeField, Min(0.001f)] private float stackSpacing = 0.027f;
    [SerializeField, Min(0.001f)] private float bottomRailGap = 0.08f;
    [SerializeField, Min(0.001f)] private float cordRestLength = 1f;
    [SerializeField, Min(0f)] private float cordTopGap = 0.12f;
    [SerializeField, Range(-90f, 90f)] private float openSlatAngle = 8f;
    [SerializeField, Range(-90f, 90f)] private float closedSlatAngle = 90f;
    [SerializeField, Min(1f), Tooltip("Dik konumda modelin ince kenarlarının arasından görüşü kesmek için çıtaların örtüşme oranı.")]
    private float privacyOverlapScale = 2.4f;
    [SerializeField, Range(-90f, 90f)] private float raisedTilt = -12f;
    [SerializeField, Range(0f, 1f)] private float startLowered;

    [Header("Hareket")]
    [SerializeField, Min(0.1f)] private float raiseSeconds = 1.65f;
    [SerializeField, Min(0.1f)] private float lowerSeconds = 1.35f;
    [SerializeField, Min(0.01f)] private float slatTiltTravel = 0.15f;
    [SerializeField, Min(0.1f)] private float tiltSeconds = 0.65f;
    [SerializeField, Min(0.1f)] private float cordPullSeconds = 0.73f;
    [SerializeField, Range(0f, 0.25f)] private float cordStretch = 0.065f;
    [SerializeField, Range(0f, 15f)] private float cordSway = 4f;

    private float position;
    private Pose requestedPose;
    private float velocity;
    private float privacy;
    private float tiltVelocity;
    private float pullTime;
    private float pullStrength;
    private float pullAngle;
    private float initialPullStrength;
    private float initialPullAngle;
    private float pullDirection;
    private bool moving;
    private bool pulling;
    private Layout currentLayout;
    private Quaternion pullRestRotation;
    private Vector3 pullRestScale;

    private void Awake()
    {
        position = startLowered;
        requestedPose = startLowered > 0.5f ? Pose.View : Pose.Raised;
        currentLayout = StartingLayout;
        if (pullCord != null)
        {
            pullRestRotation = pullCord.localRotation;
            pullRestScale = pullCord.localScale;
        }
        if (pullTarget is BoxCollider box) FitPullTarget(box);
    }

    public bool IsPullTarget(Collider hit) => hit != null && hit == pullTarget;

    public string NextAction => requestedPose switch
    {
        Pose.Raised => "Jaluziyi indir",
        Pose.View => "Çıtaları kapat",
        _ => "Jaluziyi topla"
    };

    public void Interact()
    {
        requestedPose = requestedPose switch
        {
            Pose.Raised => Pose.View,
            Pose.View => Pose.Privacy,
            _ => Pose.Raised
        };
        moving = true;
        pulling = true;
        pullTime = 0f;
        initialPullStrength = pullStrength;
        initialPullAngle = pullAngle;
        pullDirection = requestedPose == Pose.Raised ? -1f : 1f;
    }

    private void Update() => Advance(Time.deltaTime);

    private void Advance(float deltaTime)
    {
        if (deltaTime <= 0f) return;
        if (moving)
        {
            float targetPrivacy = requestedPose == Pose.Privacy && position == 1f ? 1f : 0f;
            privacy = MoveTowardsPose(privacy, targetPrivacy, ref tiltVelocity, tiltSeconds, deltaTime);

            // Release the closed slats before the stack starts rising.
            float targetHeight = requestedPose == Pose.Raised && privacy == 0f ? 0f : 1f;
            float duration = targetHeight == 0f ? raiseSeconds : lowerSeconds;
            position = MoveTowardsPose(position, targetHeight, ref velocity, duration, deltaTime);
            var nextLayout = new Layout(this, position, privacy);
            ApplyLayoutChange(currentLayout, nextLayout);
            currentLayout = nextLayout;
            moving = position != (requestedPose == Pose.Raised ? 0f : 1f) ||
                privacy != (requestedPose == Pose.Privacy ? 1f : 0f);
        }

        if (!pulling) return;
        pullTime += deltaTime / cordPullSeconds;
        if (pullTime < 0.27f)
        {
            float tension = Mathf.SmoothStep(0f, 1f, pullTime / 0.27f);
            pullStrength = Mathf.Lerp(initialPullStrength, 1f, tension);
            pullAngle = Mathf.Lerp(initialPullAngle, 0f, tension);
        }
        else
        {
            float release = Mathf.InverseLerp(0.27f, 1f, pullTime);
            float fade = 1f - release;
            pullStrength = fade * fade * Mathf.Cos(release * Mathf.PI * 2f);
            pullAngle = pullDirection * cordSway * fade * fade * Mathf.Sin(release * Mathf.PI * 3f);
            pulling = release < 1f;
        }
        ApplyPullPose();
    }

    private static float MoveTowardsPose(float current, float target, ref float velocity, float duration, float deltaTime)
    {
        float next = Mathf.SmoothDamp(current, target, ref velocity, duration * 0.23f, Mathf.Infinity, deltaTime);
        if (Mathf.Abs(next - target) >= 0.001f) return next;
        velocity = 0f;
        return target;
    }

    public Layout StartingLayout => new Layout(this, startLowered, 0f);

    public readonly struct Layout
    {
        private readonly int lastSlat;
        private readonly float spacing;
        private readonly float packedSpacing;
        private readonly float bottom;
        private readonly float extension;
        private readonly float raisedAngle;
        private readonly float deployedAngle;
        private readonly float tiltTravel;

        internal Layout(VenetianBlind blind, float extension, float closure)
        {
            lastSlat = blind.slats != null ? Mathf.Max(0, blind.slats.childCount - 1) : 0;
            spacing = blind.slatSpacing;
            packedSpacing = Mathf.Min(blind.stackSpacing, spacing);
            bottom = lastSlat * Mathf.Lerp(packedSpacing, spacing, extension);
            this.extension = extension;
            raisedAngle = blind.raisedTilt;
            deployedAngle = Mathf.Lerp(blind.openSlatAngle, blind.closedSlatAngle, closure);
            tiltTravel = Mathf.Max(0.001f, blind.slatTiltTravel);
            RailDrop = bottom + blind.bottomRailGap;
            CordScale = Mathf.Max(0.001f, blind.cordTopGap + RailDrop) / Mathf.Max(0.001f, blind.cordRestLength);
            Overlap = Mathf.Lerp(1f, blind.privacyOverlapScale, closure * closure);
        }

        internal float RailDrop { get; }
        internal float CordScale { get; }
        internal float Overlap { get; }

        private float LiftedDrop(int index) => bottom - (lastSlat - index) * packedSpacing;

        internal float SlatDrop(int index) => Mathf.Min(index * spacing, LiftedDrop(index));

        internal float SlatAngle(int index)
        {
            // A slat turns flatter just before the rising stack picks it up.
            float tilt = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((LiftedDrop(index) - index * spacing) / tiltTravel));
            tilt = Mathf.Max(tilt, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.78f, 1f, extension)));
            return Mathf.Lerp(raisedAngle, deployedAngle, tilt);
        }

        public void PlaceNewSlat(Transform first, Transform copy, int index)
        {
            copy.localPosition = first.localPosition + Vector3.down * (SlatDrop(index) - SlatDrop(0));
            copy.localRotation = Quaternion.AngleAxis(SlatAngle(index) - SlatAngle(0), Vector3.forward) * first.localRotation;
        }
    }

    // The layout describes movement. The scene transforms supply the starting placement and shape.
    public void ApplyLayoutChange(Layout previous, Layout next)
    {
        if (slats == null) return;
        for (int i = 0; i < slats.childCount; i++)
        {
            Transform slat = slats.GetChild(i);
            float shift = next.SlatDrop(i) - previous.SlatDrop(i);
            float turn = next.SlatAngle(i) - previous.SlatAngle(i);
            if (shift != 0f) slat.localPosition += Vector3.down * shift;
            if (turn != 0f) slat.localRotation = Quaternion.AngleAxis(turn, Vector3.forward) * slat.localRotation;
            if (next.Overlap != previous.Overlap)
                slat.localScale = Vector3.Scale(slat.localScale, new Vector3(next.Overlap / previous.Overlap, 1f, 1f));
        }

        if (liftCords != null && previous.CordScale != next.CordScale)
            liftCords.localScale = Vector3.Scale(liftCords.localScale, new Vector3(1f, next.CordScale / previous.CordScale, 1f));
        if (bottomRail != null && previous.RailDrop != next.RailDrop)
        {
            Vector3 movement = slats.TransformVector(Vector3.down * (next.RailDrop - previous.RailDrop));
            Transform parent = bottomRail.parent;
            bottomRail.localPosition += parent != null ? parent.InverseTransformVector(movement) : movement;
        }
    }

    private void FitPullTarget(BoxCollider box)
    {
        if (pullCord != null)
        {
            bool found = false;
            Bounds cordBounds = default;
            Matrix4x4 worldToBox = box.transform.worldToLocalMatrix;
            foreach (Renderer part in pullCord.GetComponentsInChildren<Renderer>())
            {
                if (!part.enabled) continue;
                Bounds mesh = part.localBounds;
                Matrix4x4 toBox = worldToBox * part.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    var sign = new Vector3((corner & 1) == 0 ? -1f : 1f,
                        (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f);
                    Vector3 point = toBox.MultiplyPoint3x4(mesh.center + Vector3.Scale(mesh.extents, sign));
                    if (found) cordBounds.Encapsulate(point);
                    else cordBounds = new Bounds(point, Vector3.zero);
                    found = true;
                }
            }

            if (found)
            {
                // Keep the existing depth reachable from the room when the cord is recessed into the frame.
                cordBounds.Encapsulate(new Vector3(box.center.x, cordBounds.center.y, cordBounds.center.z));
                box.center = cordBounds.center;
                box.size = Vector3.Max(box.size, cordBounds.size);
            }
        }
        box.size += Vector3.Max(Vector3.zero, pullTargetPadding);
        box.isTrigger = true;
    }

    private void ApplyPullPose()
    {
        if (pullCord == null) return;
        pullCord.localScale = Vector3.Scale(pullRestScale, new Vector3(1f, 1f + cordStretch * pullStrength, 1f));
        pullCord.localRotation = pullRestRotation * Quaternion.AngleAxis(pullAngle, Vector3.forward);
    }
}
