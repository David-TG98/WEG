using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ComponentHolder_Trail : MonoBehaviour, IIconDraw
{
    [SerializeField] private bool isVertical;

    public string IconName => "Icon_Loc";
    public bool HasIcon { get; set; } = true;

    private Transform[] leftToRightOrder;
    private List<Transform> linkedComponents = new List<Transform>();
    //[SerializeField] private List<Transform> canaletas = new List<Transform>();

    private void Awake()
    {
        GetLinkedComponentsOrder();
    }

    private void GetLinkedComponentsOrder()
    {
        List<Transform> children = new List<Transform>();

        for (int i = 0; i < transform.childCount; i++)
        {
            children.Add(transform.GetChild(i));
        }

        if (isVertical)
        {
            leftToRightOrder = children.OrderBy(child => child.position.y).ToArray();
        }
        else
        {
            leftToRightOrder = children.OrderBy(child => child.position.x).ToArray();
        }
    }

    public bool ValidateTransform(Transform t)
    {
        int originalIndex = leftToRightOrder.ToList().IndexOf(t);

        if (originalIndex == -1)
        {
            Debug.Log($"{t.gameObject.name} is not on the original list");
            return false;
        }

        // Check transforms that should be to the left of t
        for (int i = 0; i < originalIndex; i++)
        {
            Transform shouldBeLeft = leftToRightOrder[i];
            if (linkedComponents.Contains(shouldBeLeft))
            {
                if (isVertical)
                {
                    if (shouldBeLeft.position.y >= t.position.y)
                    {
                        return false;
                    }
                }
                else
                {
                    if (shouldBeLeft.position.x >= t.position.x)
                    {
                        return false;
                    }
                }
            }
        }

        // Check transforms that should be to the right of t
        for (int i = originalIndex + 1; i < leftToRightOrder.Length; i++)
        {
            Transform shouldBeRight = leftToRightOrder[i];
            if (linkedComponents.Contains(shouldBeRight))
            {
                if (isVertical)
                {
                    if (shouldBeRight.position.y <= t.position.y)
                    {
                        return false;
                    }
                }
                else
                {
                    if (shouldBeRight.position.x <= t.position.x)
                    {
                        return false;
                    }
                }
            }
        }

        return true;
    }

    public void AddComponentLink(Transform component)
    {
        linkedComponents.Add(component);
    }

    public void RemoveComponentLink(Transform component)
    {
        linkedComponents.Remove(component);
    }
}