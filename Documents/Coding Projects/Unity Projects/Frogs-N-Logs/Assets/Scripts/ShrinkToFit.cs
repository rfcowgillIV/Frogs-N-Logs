using UnityEngine;
using UnityEngine.UI;

// ShrinkToFit (added Nov 2026): keeps a button's label inside the button. With bigger text
// (Settings > Graphics > Text size) a long label like "Graphics" can be wider than its tab;
// this steps the font size down until it fits. It checks again whenever the label, the size
// it wants or the button's width changes, and only while the button is on screen (a hidden
// button doesn't know its final size yet).
[RequireComponent(typeof(Text))]
public class ShrinkToFit : MonoBehaviour
{
    public int wanted = 20;   // the size it would like to be
    public int smallest = 10; // never smaller than this

    private Text text;
    private string lastText;
    private float lastWidth = -1f;
    private int lastWanted = -1;

    void Awake() { text = GetComponent<Text>(); }

    void LateUpdate()
    {
        float width = text.rectTransform.rect.width;
        if (text.text == lastText && Mathf.Approximately(width, lastWidth) && wanted == lastWanted) return;
        lastText = text.text;
        lastWidth = width;
        lastWanted = wanted;
        text.fontSize = wanted;
        float room = width - 8f;
        while (room > 0f && text.fontSize > smallest && text.preferredWidth > room) text.fontSize--;
    }
}
