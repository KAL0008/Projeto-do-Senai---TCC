using UnityEngine;

// Reuses the existing light and ripple sprites on moving map vehicles.
public sealed class VehicleMotionEffects
{
    // Coordinates are fractions of the visible sprite, measured from its lower left.
    public readonly struct BrakeMount
    {
        public readonly float X, Y, Width, Height, Angle;
        public BrakeMount(float x, float y, float width, float height, float angle = 0f)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Angle = angle;
        }
        public bool IsDefined => Width > 0f;
        public bool IsPair => X < .45f;
    }

    public static readonly BrakeMount BicycleBrakeMount = new BrakeMount(.5f, .16f, .11f, .026f);

    readonly SpriteParts parts;
    float doorOpening, brakeGlow;

    public VehicleMotionEffects(RectTransform vehicle)
    {
        var layer = new GameObject("EfeitosDoVeiculo", typeof(RectTransform));
        layer.layer = vehicle.gameObject.layer;
        var rect = (RectTransform)layer.transform;
        rect.SetParent(vehicle, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        parts = new SpriteParts(rect);
    }

    public void Reset()
    {
        doorOpening = brakeGlow = 0f;
        parts.Begin();
        parts.End();
    }

    public void Render(Rect body, float turn, bool braking, bool wet, float speed, float opacity, bool doorsOpen = false, bool twoWheels = false, BrakeMount brakeMount = default)
    {
        parts.Begin();
        var lens = SpriteArt.Get("line");
        bool reduced = GamePreferences.ReducedEffects;
        float time = Time.time;
        float width = body.width;
        float length = body.height;
        Vector2 center = body.center;

        float rear = center.y - length * .42f;
        float left = center.x - width * .36f;
        float right = center.x + width * .36f;

        void Mark(Sprite sprite, float x, float y, float w, float h, Color tint, float angle = 0f)
        {
            tint.a *= opacity;
            var size = new Vector2(w, h);
            parts.Put(sprite, new Rect(new Vector2(x, y) - size * .5f, size), tint, angle);
        }

        // The vehicle artwork already contains the front lenses. Keep the
        // animated overlays at the rear, so they never flash over the hood.
        if (wet && !reduced && speed > .65f)
        {
            var ripples = UrbanVisualTheme.Current?.waterRippleFrames;
            if (ripples != null && ripples.Length > 0)
            {
                var ripple = ripples[Mathf.FloorToInt(time * 12f) % ripples.Length];
                float trail = Mathf.Repeat(time * 4f, 1f);
                float y = rear - length * (.12f + .26f * trail);
                var spray = new Color(.72f, .87f, 1f, (1f - trail) * .32f);
                if (twoWheels) Mark(ripple, center.x, y, width * .6f, length * .22f, spray);
                else
                {
                    Mark(ripple, left, y, width * .6f, length * .22f, spray);
                    Mark(ripple, right, y, width * .6f, length * .22f, spray);
                }
            }
        }

        brakeGlow = reduced ? (braking ? 1f : 0f)
            : Mathf.MoveTowards(brakeGlow, braking ? 1f : 0f, Time.deltaTime * 8f);
        if (brakeMount.IsDefined)
        {
            var lamp = SpriteArt.Get("vehicle-brake-lens");
            var tint = new Color(1f, 1f, 1f, Mathf.Lerp(.17f, .9f, brakeGlow));
            float y = body.yMin + length * brakeMount.Y;
            float lampWidth = width * brakeMount.Width;
            float lampHeight = length * brakeMount.Height;
            Mark(lamp, body.xMin + width * brakeMount.X, y, lampWidth, lampHeight, tint, brakeMount.Angle);
            if (brakeMount.IsPair)
                Mark(lamp, body.xMax - width * brakeMount.X, y, lampWidth, lampHeight, tint, -brakeMount.Angle);
        }
        else if (brakeGlow > .01f)
        {
            var brake = new Color(1f, .25f, .29f, brakeGlow * .72f);
            if (twoWheels) Mark(lens, center.x, rear, width * .22f, length * .025f, brake);
            else
            {
                Mark(lens, left, rear, width * .17f, length * .025f, brake);
                Mark(lens, right, rear, width * .17f, length * .025f, brake);
            }
        }
        if ((!brakeMount.IsDefined || brakeMount.IsPair) && Mathf.Abs(turn) > .1f)
        {
            float inset = brakeMount.IsDefined ? brakeMount.X : .14f;
            float side = turn < 0 ? body.xMin + width * inset : body.xMax - width * inset;
            float signalY = brakeMount.IsDefined ? body.yMin + length * (brakeMount.Y + .04f) : rear + length * .035f;
            float pulse = reduced ? 1f : .5f + .5f * Mathf.Cos(time * Mathf.PI * 3f);
            var amber = new Color(1f, .67f, .12f, .65f * pulse);
            Mark(lens, side, signalY, width * .09f, length * .016f, amber);
        }
        doorOpening = reduced ? (doorsOpen ? 1f : 0f)
            : Mathf.MoveTowards(doorOpening, doorsOpen ? 1f : 0f, Time.deltaTime * 7f);
        if (doorOpening > .01f)
        {
            float side = center.x + width * .46f;
            float forward = center.y + length * .28f;
            Mark(lens, side, forward, width * .22f, length * .24f * doorOpening, new Color(.05f, .09f, .14f, 1f));
            Mark(lens, side, forward - length * .12f * doorOpening, width * .24f, length * .035f, new Color(.82f, .9f, .93f, 1f));
        }
        parts.End();
    }
}
