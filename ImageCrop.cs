using System.Globalization;

namespace EcranLCD;

// Partie de l'image affichée sur l'écran LCD (fractions 0..1 de l'image source).
internal readonly record struct ImageCrop(double Left, double Top, double Right, double Bottom)
{
    public bool IsValid => Right > Left && Bottom > Top;

    public override string ToString() => string.Join(";",
        Left.ToString("R", CultureInfo.InvariantCulture),
        Top.ToString("R", CultureInfo.InvariantCulture),
        Right.ToString("R", CultureInfo.InvariantCulture),
        Bottom.ToString("R", CultureInfo.InvariantCulture));

    public static bool TryParse(string text, out ImageCrop crop)
    {
        crop = default;
        string[] parts = text.Split(';');
        if (parts.Length != 4
            || !double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double left)
            || !double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double top)
            || !double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out double right)
            || !double.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out double bottom))
            return false;

        // Une valeur abîmée (NaN, infini, hors bornes) ne doit pas produire
        // un rectangle vide ou démesuré au chargement.
        if (!double.IsFinite(left) || !double.IsFinite(top)
            || !double.IsFinite(right) || !double.IsFinite(bottom))
            return false;

        left = Math.Clamp(left, 0, 1);
        top = Math.Clamp(top, 0, 1);
        right = Math.Clamp(right, 0, 1);
        bottom = Math.Clamp(bottom, 0, 1);

        crop = new ImageCrop(left, top, right, bottom);
        return crop.IsValid && right - left >= 0.001 && bottom - top >= 0.001;
    }
}
