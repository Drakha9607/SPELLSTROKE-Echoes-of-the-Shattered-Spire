using System.Collections;
using UnityEngine;
using UnityEngine.UI;

internal static class TypingBackdrop
{
    // The word, position, font and tint are authored on each scene label.
    public static IEnumerator Animate(Text label, float delay)
    {
        string word = label.text;
        var tint = label.color;
        yield return new WaitForSecondsRealtime(delay);
        while (true)
        {
            label.color = tint;
            for (int i = 0; i <= word.Length; i++)
            {
                label.text = word.Substring(0, i) + "_";
                yield return new WaitForSecondsRealtime(.16f);
            }
            label.text = word;
            yield return new WaitForSecondsRealtime(1.6f);
            float start = Time.unscaledTime;
            while (Time.unscaledTime - start < 1f)
            {
                label.color = new Color(tint.r, tint.g, tint.b, tint.a * (1f - (Time.unscaledTime - start)));
                yield return null;
            }
            label.text = "";
            yield return new WaitForSecondsRealtime(1.2f + delay);
        }
    }
}
