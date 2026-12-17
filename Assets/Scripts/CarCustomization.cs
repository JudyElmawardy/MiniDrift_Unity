using UnityEngine;

/// <summary>Runtime paint options for the procedural MiniDrift car.</summary>
public static class CarCustomization
{
    static readonly Color[] BodyOptions = {
        new Color(0.95f, 0.1f, 0.55f), new Color(0.05f, 0.45f, 1f),
        new Color(0.95f, 0.18f, 0.08f), new Color(0.12f, 0.8f, 0.35f),
        new Color(0.95f, 0.75f, 0.08f), Color.white, new Color(0.12f, 0.12f, 0.16f)
    };
    static readonly Color[] StripeOptions = { Color.white, Color.black, new Color(1f, 0.75f, 0.05f), new Color(0.1f, 0.95f, 1f), new Color(1f, 0.15f, 0.55f) };
    static readonly Color[] NeonOptions = { new Color(0.1f, 0.95f, 1f), new Color(1f, 0.1f, 0.65f), new Color(0.35f, 1f, 0.15f), new Color(1f, 0.65f, 0.05f), new Color(0.55f, 0.2f, 1f), Color.white };

    public static int BodyIndex { get; private set; }
    public static int StripeIndex { get; private set; }
    public static int NeonIndex { get; private set; }
    public static Color BodyColor { get { return BodyOptions[BodyIndex]; } }
    public static Color StripeColor { get { return StripeOptions[StripeIndex]; } }
    public static Color NeonColor { get { return NeonOptions[NeonIndex]; } }

    public static void ChangeBody(int direction) { BodyIndex = Wrap(BodyIndex + direction, BodyOptions.Length); }
    public static void ChangeStripe(int direction) { StripeIndex = Wrap(StripeIndex + direction, StripeOptions.Length); }
    public static void ChangeNeon(int direction) { NeonIndex = Wrap(NeonIndex + direction, NeonOptions.Length); }
    static int Wrap(int value, int count) { return (value % count + count) % count; }

    public static void Apply(CarController car)
    {
        if (car == null) return;
        if (car.bodyPaint != null) car.bodyPaint.color = BodyColor;
        if (car.stripePaint != null) car.stripePaint.color = StripeColor;
        if (car.neonPaint != null)
        {
            car.neonPaint.color = NeonColor;
            if (car.neonPaint.HasProperty("_EmissionColor")) car.neonPaint.SetColor("_EmissionColor", NeonColor * 2.6f);
        }
        if (car.underglowLight != null) car.underglowLight.color = NeonColor;
        if (car.trails != null)
            foreach (var trail in car.trails)
                if (trail != null)
                {
                    var gradient = new Gradient();
                    gradient.SetKeys(new[] { new GradientColorKey(NeonColor, 0f), new GradientColorKey(NeonColor, 1f) },
                                     new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
                    trail.colorGradient = gradient;
                }
    }
}
