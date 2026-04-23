using UnityEngine;

public class HorizontalLayoutBehaviour : MonoBehaviour
{
    public float spacing = 1f;
    public enum Alignment { Left, Center, Right }
    public Alignment alignment = Alignment.Left;

    private void OnValidate()
    {
        UpdateLayout();
    }

    void UpdateLayout()
    {
        int childCount = transform.childCount;
        if (childCount == 0) return;

        float totalWidth = 0f;
        for (int i = 0; i < childCount; i++)
        {
            Transform child = transform.GetChild(i);

            if (i < childCount - 1)
                totalWidth += spacing;
        }

        float startX = 0f;
        if (alignment == Alignment.Center) startX = -totalWidth / 2f;
        else if (alignment == Alignment.Right) startX = -totalWidth;

        float currentX = startX;
        for (int i = 0; i < childCount; i++)
        {
            Transform child = transform.GetChild(i);
            child.localPosition = new Vector3(currentX, child.localPosition.y, child.localPosition.z);
            currentX += spacing;
        }
    }
}
